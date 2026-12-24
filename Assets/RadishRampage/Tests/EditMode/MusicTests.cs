using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace RadishRampage.Tests
{
    public class MusicTests
    {
        [TestCase(true, false, false, "Title")]
        [TestCase(true, true, true, "Title")]
        [TestCase(false, false, false, "Compost Canyon")]
        [TestCase(false, false, true, "Boss")]
        [TestCase(false, true, false, "Stampede")]
        [TestCase(false, true, true, "Stampede")]
        public void EveryMomentHasItsTrack(bool resting, bool stampede, bool boss, string track) =>
            Assert.AreEqual(track, RunMusic.TrackFor(resting, stampede, boss, "Compost Canyon"));

        [Test]
        public void EveryMapHasANumber()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            CollectionAssert.AreEqual(content.Maps.Select(map => map.Title), GardenMusic.Tracks.Skip(1).Take(3));
        }

        [Test]
        public void TheNumberInAFilesNameSaysWhereItBelongs()
        {
            var names = GardenMusic.Names(new[] { "source/music/audio-1-b.mp3", "source/music/audio-1-a.mp3", "source/music/audio-0-Title.mp3", "source/music/5 chase.wav", "source/music/audio-6-more.mp3", "source/music/audio-12-more.mp3", "source/music/humming.mp3" });
            Assert.AreEqual(4, names.Count);
            Assert.AreEqual("Title", names["source/music/audio-0-Title.mp3"]);
            Assert.AreEqual("The Allotment", names["source/music/audio-1-a.mp3"]);
            Assert.AreEqual("The Allotment 2", names["source/music/audio-1-b.mp3"]);
            Assert.AreEqual("Stampede", names["source/music/5 chase.wav"]);
            Assert.AreEqual("The Allotment", SoundBank.NoiseOf("The Allotment 2"), "so they take turns");
        }

        [Test]
        public void LoudAndQuietFilesEndUpAlikeAndNoneCrackles()
        {
            byte[] wav = File.ReadAllBytes($"{GardenSounds.Folder}/Pea.wav");
            byte[] quiet = GardenMusic.Level(wav, -30f);
            Assert.AreEqual(-30f, Loudness(quiet).average, 0.1f);
            CollectionAssert.AreEqual(quiet, GardenMusic.Level(quiet, -30f), "no change the second time");
            Assert.AreEqual(0.95f, Loudness(GardenMusic.Level(wav, 0f)).peak, 0.001f);

            (float average, float peak) Loudness(byte[] file)
            {
                float[] samples = Enumerable.Range(22, file.Length / 2 - 22).Select(i => BitConverter.ToInt16(file, i * 2) / 32767f).ToArray();
                return (20f * Mathf.Log10(Mathf.Sqrt(samples.Average(s => s * s))), samples.Max(Mathf.Abs));
            }
        }

        [Test]
        [Platform("MacOsX")]
        public void FilesAreBroughtInKeptUpToDateAndTakenOutAgain()
        {
            const string to = "Assets/RadishRampage/Resources/Music for a test";
            string from = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
            Assert.IsFalse(Directory.Exists(to));
            try
            {
                File.Copy($"{GardenSounds.Folder}/Pea.wav", $"{from}/audio-1-a.wav");
                File.Copy($"{GardenSounds.Folder}/Leek.wav", $"{from}/audio-1-b.wav");
                File.Copy($"{GardenSounds.Folder}/Leek.wav", $"{from}/audio-9-c.wav");
                LogAssert.Expect(LogType.Warning, new Regex("audio-9-c.wav will not be heard"));
                GardenMusic.BringIn(from, to, -30f);
                CollectionAssert.AreEquivalent(new[] { "The Allotment", "The Allotment 2" }, Resources.LoadAll<AudioClip>("Music for a test").Select(clip => clip.name));

                File.Delete($"{from}/audio-1-a.wav");
                File.Delete($"{from}/audio-9-c.wav");
                GardenMusic.BringIn(from, to, -30f);
                AudioClip left = Resources.LoadAll<AudioClip>("Music for a test").Single();
                Assert.AreEqual("The Allotment", left.name);
                Assert.AreEqual(AssetDatabase.LoadAssetAtPath<AudioClip>($"{GardenSounds.Folder}/Leek.wav").samples, left.samples, "to the sample, or it would not loop");
            }
            finally
            {
                AssetDatabase.DeleteAsset(to);
                Directory.Delete(from, true);
            }
        }
    }
}
