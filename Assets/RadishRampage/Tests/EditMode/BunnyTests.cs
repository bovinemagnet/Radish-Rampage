using System.IO;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage.Tests
{
    public class BunnyTests
    {
        private RunContent _content;

        [SetUp]
        public void SetUp() => _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        [Test]
        public void RadishComesFirstAndEveryNameIsDifferent()
        {
            Assert.AreEqual("Radish", _content.Bunnies[0].Title);
            CollectionAssert.AllItemsAreUnique(_content.Bunnies.Select(b => b.Title));
        }

        [Test]
        public void EveryBunnyHasAPictureInTheirOwnColours()
        {
            CollectionAssert.AllItemsAreUnique(_content.Bunnies.Select(b => b.Icon));
            foreach (BunnyData bunny in _content.Bunnies)
            {
                var picture = new Texture2D(2, 2);
                picture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(bunny.Icon)));
                Color[] seen = picture.GetPixels().Where(pixel => pixel.a > 0.9f).ToArray();
                Object.DestroyImmediate(picture);
                Assert.That(seen.Length, Is.InRange(256 * 256 / 5, 256 * 256 * 4 / 5), $"{bunny.Title} fills the picture and has room round the edge");
                // Every one of them is mostly pale, so a black shape means that the coat was not there yet.
                Assert.Greater(seen.Average(pixel => pixel.grayscale), 0.5f, bunny.Title);
            }
        }

        [Test]
        public void EveryBunnyIsTheRightSizeAndCastsAShadow()
        {
            // Players judge jumps by the shadow, and by where the feet are.
            foreach (BunnyData bunny in _content.Bunnies)
            {
                BunnyBody body = Object.Instantiate(bunny.Body);
                try
                {
                    var bounds = new Bounds(new Vector3(0f, 0.5f, 0f), Vector3.zero);
                    foreach (Renderer part in body.GetComponentsInChildren<Renderer>())
                    {
                        bounds.Encapsulate(part.bounds);
                        Assert.AreEqual(ShadowCastingMode.On, part.shadowCastingMode, bunny.Title);
                        Assert.GreaterOrEqual(part.sharedMaterial.FindPass("ShadowCaster"), 0, bunny.Title);
                        // The dark edge is a shell that is turned inside out. With both its sides in the shadow it would shade the face.
                        Assert.IsTrue(part.sharedMaterial.HasProperty("_Cull"), bunny.Title);
                        Assert.AreEqual((float)CullMode.Back, part.sharedMaterial.GetFloat("_Cull"), bunny.Title);
                    }
                    Assert.AreEqual(0f, bounds.min.y, 0.12f, $"{bunny.Title}'s feet");
                    Assert.That(bounds.max.y, Is.InRange(1f, 2f), $"{bunny.Title}'s height");
                    Assert.Less(bounds.size.x, 1.8f, $"{bunny.Title}'s width");
                    Assert.IsEmpty(body.GetComponentsInChildren<Collider>(), bunny.Title);
                }
                finally
                {
                    Object.DestroyImmediate(body.gameObject);
                }
            }
        }

        [Test]
        public void EarsStreamBackwardsAndComeToRestAgain()
        {
            foreach (BunnyData bunny in _content.Bunnies)
            {
                BunnyBody body = Object.Instantiate(bunny.Body);
                try
                {
                    foreach (BunnyBody.Ear ear in body.Ears)
                    {
                        // Somewhere along the ear, away from where it joins on.
                        Transform along = ear.Pivot.GetChild(0);
                        Vector3 rest = along.position;
                        body.SwingEars(50f);
                        Assert.Less(along.position.z, rest.z - 0.02f, $"{bunny.Title}, {ear.Pivot.name}");
                        body.SwingEars(0f);
                        Assert.Less(Vector3.Distance(along.position, rest), 1e-3f, $"{bunny.Title}, {ear.Pivot.name}");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(body.gameObject);
                }
            }
        }

        [Test]
        public void TheChosenBunnyIsKeptAndOlderSettingsStillLoad()
        {
            SavedRun.Folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
            try
            {
                Assert.AreEqual(0, Settings.Load().Bunny);
                new Settings { Bunny = 2, Assists = Assists.AutoJump }.Save();
                Assert.AreEqual(2, Settings.Load().Bunny);
                Assert.AreEqual(Assists.AutoJump, Settings.Load().Assists);
                new Settings { Map = 1 }.Save();
                Assert.AreEqual(1, Settings.Load().Map);
                new Settings { CameraDistance = 11.3f }.Save();
                Assert.AreEqual(11.3f, Settings.Load().CameraDistance, 1e-3f);
                new Settings { MusicPercent = 35 }.Save();
                Assert.AreEqual((100, 35), (Settings.Load().VolumePercent, Settings.Load().MusicPercent));
                Desk.Is = true;
                new Settings { CameraDistance = CameraOrbit.FurthestOnADesk, MousePercent = 160 }.Save();
                Assert.AreEqual((CameraOrbit.FurthestOnADesk, 160), (Settings.Load().CameraDistance, Settings.Load().MousePercent));
                Desk.Is = false;
                Assert.AreEqual(CameraOrbit.Furthest, Settings.Load().CameraDistance, "as far as a phone goes");
                Assert.IsFalse(Settings.Load().FarFriends, "a grown-up has to switch it on");
                new Settings { FarFriends = true }.Save();
                Assert.IsTrue(Settings.Load().FarFriends);

                // From before there were bunnies to choose from.
                SaveFile.Write(Path.Combine(SavedRun.Folder, "settings.save"), new byte[] { 1, (byte)Assists.ExtraHearts });
                Assert.AreEqual(Assists.ExtraHearts, Settings.Load().Assists);
                Assert.AreEqual(0, Settings.Load().Bunny);
                // And from before there were any other settings.
                SaveFile.Write(Path.Combine(SavedRun.Folder, "settings.save"), new byte[] { 1, 0, 1 });
                Assert.AreEqual((1, 100, 100), (Settings.Load().Bunny, Settings.Load().ButtonPercent, Settings.Load().VolumePercent));
                Assert.AreEqual((CameraOrbit.Usual, 100, false, 100), (Settings.Load().CameraDistance, Settings.Load().MusicPercent, Settings.Load().FarFriends, Settings.Load().MousePercent));
            }
            finally
            {
                Desk.Is = false;
                Directory.Delete(SavedRun.Folder, true);
                SavedRun.Folder = null;
            }
        }
    }
}
