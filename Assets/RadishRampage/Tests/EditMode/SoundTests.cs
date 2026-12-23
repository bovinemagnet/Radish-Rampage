using System.IO;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class SoundTests
    {
        private RunContent _content;

        [SetUp]
        public void SetUp() => _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        [TestCase("Pea", "Pea")]
        [TestCase("Pea 2", "Pea")]
        [TestCase("Pea2", "Pea")]
        [TestCase("Pea (3)", "Pea")]
        [TestCase("Pea_4", "Pea")]
        [TestCase("Level up 12", "Level up")]
        [TestCase("The Marrow’s Big Brother", "The Marrow's Big Brother")]
        public void ANumberAtTheEndOnlyMeansAnotherOfTheSame(string file, string noise) => Assert.AreEqual(noise, SoundBank.NoiseOf(file));

        [Test]
        public void OurOwnSoundsReplaceTheStandIn()
        {
            var bank = new SoundBank(new[] { Clip("Pea"), Clip("Leek") }, new[] { Clip("pea 1"), Clip("PEA 2") });
            CollectionAssert.AreEquivalent(new[] { "pea 1", "PEA 2" }, bank.Find("Pea").Select(clip => clip.name));
            CollectionAssert.AreEqual(new[] { "Leek" }, bank.Find("Leek").Select(clip => clip.name));
            CollectionAssert.IsEmpty(bank.Find("Parsnip"));
        }

        [Test]
        public void EverythingHasANoise()
        {
            SoundBank bank = SoundBank.Load();
            foreach (string noise in Noises.All(_content)) CollectionAssert.IsNotEmpty(bank.Find(noise), noise);
        }

        [Test]
        public void AMissingNoiseAndAMisspeltOneBothFailTheBuild()
        {
            AudioClip[] standIns = Noises.All(_content).Where(noise => noise != "Leek").Select(Clip).ToArray();
            string[] problems = ContentCheck.Problems(_content, new SoundBank(standIns, new[] { Clip("Laek 2") })).ToArray();
            Assert.AreEqual(2, problems.Length, string.Join("\n", problems));
            Assert.IsTrue(problems.Any(p => p.StartsWith("Leek")));
            Assert.IsTrue(problems.Any(p => p.StartsWith("Laek 2") && p.Contains("Sprout")), "it says which names would do");
        }

        [Test]
        public void AFileDroppedInTheFolderIsFoundByItsName()
        {
            // A name nobody would use, so a family's own file is never touched.
            string path = $"{GardenSounds.OursFolder}/Pea 97531.wav";
            Assert.IsFalse(File.Exists(path));
            try
            {
                File.Copy($"{GardenSounds.Folder}/Pea.wav", path);
                AssetDatabase.ImportAsset(path);
                CollectionAssert.Contains(SoundBank.Load().Find("Pea").Select(clip => clip.name), "Pea 97531");
            }
            finally
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        [Platform("MacOsX")]
        public void APhoneRecordingIsHeardToo()
        {
            string recording = $"{GardenSounds.OursFolder}/Leek 97531.m4a", copy = VoiceMemos.CopyOf(recording);
            Assert.IsFalse(File.Exists(recording) || File.Exists(copy));
            try
            {
                using (var phone = System.Diagnostics.Process.Start("/usr/bin/afconvert", $"-f m4af -d aac \"{GardenSounds.Folder}/Leek.wav\" \"{recording}\"")) phone.WaitForExit();
                AssetDatabase.ImportAsset(recording);
                CollectionAssert.Contains(SoundBank.Load().Find("Leek").Select(clip => clip.name), "Leek 97531");
                Assert.IsTrue(File.Exists(recording), "the recording is not ours to throw away");
                CollectionAssert.IsEmpty(ContentCheck.Unreadable());
            }
            finally
            {
                AssetDatabase.DeleteAsset(recording);
                AssetDatabase.DeleteAsset(copy);
            }
        }

        [Test]
        public void StandInsAreShortAndNeitherSilentNorTooLoud()
        {
            foreach (string noise in Noises.All(_content))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{GardenSounds.Folder}/{noise}.wav");
                Assert.IsNotNull(clip, noise);
                Assert.Less(clip.length, 2.5f, noise);
                byte[] wav = File.ReadAllBytes($"{GardenSounds.Folder}/{noise}.wav");
                int peak = 0;
                for (int i = 44; i + 1 < wav.Length; i += 2) peak = System.Math.Max(peak, System.Math.Abs((int)System.BitConverter.ToInt16(wav, i)));
                Assert.That(peak / 32767f, Is.InRange(0.3f, 0.95f), noise);
            }
        }

        private static AudioClip Clip(string name)
        {
            AudioClip clip = AudioClip.Create(name, 1, 1, 22050, false);
            clip.name = name;
            return clip;
        }
    }
}
