using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// Turns the files in <c>source/music</c> and <c>source/ambiance</c> into loops that the game can play. The number at
    /// the front of a name says where it belongs, and two files with the same number take turns. Neither folder is in git.
    /// </summary>
    public sealed class GardenMusic : AssetPostprocessor
    {
        private const string Converter = "/usr/bin/afconvert";
        private const string Resources = "Assets/RadishRampage/Resources/";
        // How loud on average, in decibels. The noises are at about -20 when they play, and have to be heard over both.
        private const float MusicLevel = -26f, AmbienceLevel = -34f;
        private const float HighestPeak = 0.95f;

        /// <summary>What each number means.</summary>
        public static readonly string[] Tracks = { RunMusic.Title, "The Allotment", "Compost Canyon", "The Midnight Greenhouse", RunMusic.Boss, RunMusic.Stampede };

        [MenuItem("Radish Rampage/Bring in the music")]
        public static void BringIn()
        {
            BringIn("source/music", Resources + RunMusic.Music, MusicLevel);
            BringIn("source/ambiance", Resources + RunMusic.Ambience, AmbienceLevel);
        }

        public static void BringIn(string from, string to, float level)
        {
            if (!Directory.Exists(from) || !File.Exists(Converter)) return;
            Directory.CreateDirectory(to);
            string[] files = Directory.GetFiles(from).Where(file => Regex.IsMatch(file, @"\.(mp3|wav|m4a|aiff?)$", RegexOptions.IgnoreCase)).ToArray();
            Dictionary<string, string> names = Names(files);
            foreach (string file in files.Where(file => !names.ContainsKey(file)))
                Debug.LogWarning($"{file} will not be heard. Its name has to start with a number: {string.Join(", ", Tracks.Select((track, i) => $"{i} is {track}"))}");

            foreach (KeyValuePair<string, string> name in names)
            {
                // Always made again, but only written when it is different, so nothing is imported twice.
                byte[] wav = Level(Convert(name.Key), level);
                string copy = $"{to}/{name.Value}.wav";
                if (!File.Exists(copy) || !File.ReadAllBytes(copy).SequenceEqual(wav)) File.WriteAllBytes(copy, wav);
            }
            foreach (string old in Directory.GetFiles(to, "*.wav").Where(copy => !names.ContainsValue(Path.GetFileNameWithoutExtension(copy)))) AssetDatabase.DeleteAsset(old);
            AssetDatabase.Refresh();
        }

        /// <summary>What to call each file. One whose number means nothing is left out.</summary>
        public static Dictionary<string, string> Names(IEnumerable<string> files) =>
            files.Select(file => (file, number: Regex.Match(Path.GetFileName(file), @"^(?:audio-)?(\d{1,3})(?!\d)", RegexOptions.IgnoreCase)))
                .Where(f => f.number.Success && int.Parse(f.number.Groups[1].Value) < Tracks.Length)
                .GroupBy(f => Tracks[int.Parse(f.number.Groups[1].Value)], f => f.file)
                .SelectMany(track => track.OrderBy(file => file, StringComparer.Ordinal).Select((file, i) => (file, name: i == 0 ? track.Key : $"{track.Key} {i + 1}")))
                .ToDictionary(f => f.file, f => f.name);

        /// <summary>Unity plays the few silent milliseconds round an MP3 as well, and they would be heard each time it repeats.</summary>
        private static byte[] Convert(string file)
        {
            string copy = FileUtil.GetUniqueTempPathInProject() + ".wav";
            using Process convert = Process.Start(new ProcessStartInfo(Converter, $"-f WAVE -d LEI16 \"{file}\" \"{copy}\"") { UseShellExecute = false, CreateNoWindow = true });
            convert.WaitForExit();
            if (convert.ExitCode != 0) throw new InvalidOperationException($"{file} would not turn into a WAV. Is it a sound recording?");
            byte[] wav = File.ReadAllBytes(copy);
            File.Delete(copy);
            return wav;
        }

        /// <summary>Makes a 16-bit WAV this loud on average, in decibels, or as loud as it can be without crackling.</summary>
        public static byte[] Level(byte[] wav, float decibels)
        {
            int data = 12;
            while (BitConverter.ToUInt32(wav, data) != 0x61746164) data += 8 + BitConverter.ToInt32(wav, data + 4);
            int end = data + 8 + BitConverter.ToInt32(wav, data + 4);

            double sum = 0;
            int peak = 1;
            for (int i = data + 8; i < end; i += 2)
            {
                int sample = BitConverter.ToInt16(wav, i);
                sum += (double)sample * sample;
                peak = Math.Max(peak, Math.Abs(sample));
            }
            double average = Math.Sqrt(sum / ((end - data - 8) / 2)) / short.MaxValue;
            double gain = Math.Min(Math.Pow(10, decibels / 20) / Math.Max(average, 1e-6), HighestPeak * short.MaxValue / peak);
            var levelled = (byte[])wav.Clone();
            for (int i = data + 8; i < end; i += 2) BitConverter.GetBytes((short)Math.Round(BitConverter.ToInt16(wav, i) * gain)).CopyTo(levelled, i);
            return levelled;
        }

        // Six minutes of music would fill 60 MB if it were unpacked.
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith($"{Resources}{RunMusic.Music}/") && !assetPath.StartsWith($"{Resources}{RunMusic.Ambience}/")) return;
            var importer = (AudioImporter)assetImporter;
            importer.loadInBackground = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.5f;
            importer.defaultSampleSettings = settings;
        }
    }
}
