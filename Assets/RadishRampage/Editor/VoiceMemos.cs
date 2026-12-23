using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// Phones record in a format that Unity cannot play. On a Mac, one dropped in "Our sounds" gets a WAV copy
    /// beside it. The recording itself is left alone, and stays out of the game.
    /// </summary>
    public sealed class VoiceMemos : AssetPostprocessor
    {
        private const string Converter = "/usr/bin/afconvert";

        /// <summary>The copy that Unity can play.</summary>
        public static string CopyOf(string recording) => Path.ChangeExtension(recording, ".wav");

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (string path in imported) Convert(path);
            foreach (string path in moved) Convert(path);
        }

        private static void Convert(string path)
        {
            if (!path.StartsWith(GardenSounds.OursFolder + "/") || !path.EndsWith(".m4a", System.StringComparison.OrdinalIgnoreCase)) return;
            string copy = CopyOf(path);
            if (!File.Exists(Converter) || File.Exists(copy) && File.GetLastWriteTimeUtc(copy) >= File.GetLastWriteTimeUtc(path)) return;

            using Process convert = Process.Start(new ProcessStartInfo(Converter, $"-f WAVE -d LEI16 \"{path}\" \"{copy}\"") { UseShellExecute = false, CreateNoWindow = true });
            convert.WaitForExit();
            if (convert.ExitCode == 0) AssetDatabase.ImportAsset(copy);
            else UnityEngine.Debug.LogWarning($"{Path.GetFileName(path)} would not turn into a WAV. Is it a sound recording?");
        }
    }
}
