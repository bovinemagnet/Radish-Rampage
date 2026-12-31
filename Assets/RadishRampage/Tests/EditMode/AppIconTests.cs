using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class AppIconTests
    {
        private const string Folder = "Assets/RadishRampage/Art/";

        [Test]
        public void EveryIconOnAPhoneIsOurs([Values("Android", "iPhone")] string phone)
        {
            NamedBuildTarget target = phone == "Android" ? NamedBuildTarget.Android : NamedBuildTarget.iOS;
            int icons = 0;
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                foreach (PlatformIcon icon in PlayerSettings.GetPlatformIcons(target, kind))
                {
                    // A wide one is a banner for a television.
                    if (icon.width != icon.height) continue;
                    icons++;
                    Texture2D[] layers = icon.GetTextures();
                    Assert.GreaterOrEqual(layers.Count(layer => layer != null), Mathf.Max(1, icon.minLayerCount), $"{kind}, {icon.width} wide");
                }
            }
            Assert.Greater(icons, 0);
        }

        [Test]
        public void EveryIconOnAComputerIsOurs()
        {
            Texture2D[] icons = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
            Assert.IsNotEmpty(icons);
            Assert.IsTrue(icons.All(icon => icon != null && icon.name == "App Icon Mac"));
        }

        /// <summary>A Mac does not cut out a shape of its own, as a phone does. This is the one that Apple's template has.</summary>
        [Test]
        public void TheIconOnAMacHasRoundCornersAndRoomAroundIt()
        {
            Texture2D mac = Read("App Icon Mac.png");
            Assert.AreEqual((1024, 1024), (mac.width, mac.height));
            Assert.AreEqual(1f, mac.GetPixel(512, 512).a);
            foreach ((int x, int y) in new[] { (50, 512), (512, 50), (512, 974), (974, 512), (112, 112), (911, 911) }) Assert.AreEqual(0f, mac.GetPixel(x, y).a, $"{x}, {y}");
            foreach ((int x, int y) in new[] { (110, 512), (512, 110), (512, 913), (913, 512), (170, 170), (853, 853) }) Assert.AreEqual(1f, mac.GetPixel(x, y).a, $"{x}, {y}");
        }

        [Test]
        public void HerEarsFitOnAPhoneWithRoundIcons()
        {
            Texture2D front = Read("App Icon Front.png");
            // Android shows at least the middle 66 of every 108, whatever shape the phone cuts out. Below the middle she runs off the edge.
            float safe = front.width * 66f / 108f / 2f;
            var middle = new Vector2(front.width / 2f, front.height / 2f);
            Color32[] pixels = front.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var at = new Vector2(i % front.width, i / front.width);
                if (at.y > middle.y && pixels[i].a > 128) Assert.Less(Vector2.Distance(at, middle), safe, $"{at}");
            }
        }

        [Test]
        public void NoPartOfTheShopsIconIsSeeThrough()
        {
            Texture2D whole = Read("App Icon.png");
            Assert.AreEqual(1024, whole.width);
            Assert.AreEqual(1024, whole.height);
            Assert.IsTrue(whole.GetPixels32().All(pixel => pixel.a == 255));
        }

        private static Texture2D Read(string name)
        {
            FileAssert.Exists(Folder + name);
            var picture = new Texture2D(2, 2);
            picture.LoadImage(File.ReadAllBytes(Folder + name));
            return picture;
        }
    }
}
