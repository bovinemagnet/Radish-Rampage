using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage.Tests
{
    public class MacBuildTests
    {
        /// <summary>The look was made with the phones' graphics settings, so a computer needs the same ones.</summary>
        [Test]
        public void AComputerDrawsTheGameAsAPhoneDoes()
        {
            List<RenderPipelineAsset> phone = new List<RenderPipelineAsset>(), computer = new List<RenderPipelineAsset>();
            QualitySettings.GetAllRenderPipelineAssetsForPlatform("Android", ref phone);
            QualitySettings.GetAllRenderPipelineAssetsForPlatform("Standalone", ref computer);
            Assert.IsNotEmpty(phone);
            CollectionAssert.AreEquivalent(phone.Select(asset => asset.name), computer.Select(asset => asset.name));
        }

        [Test]
        public void TheWindowCanBePulledAndFilled()
        {
            Assert.AreEqual(FullScreenMode.Windowed, PlayerSettings.fullScreenMode);
            Assert.IsTrue(PlayerSettings.resizableWindow);
            Assert.GreaterOrEqual(PlayerSettings.defaultScreenWidth, 2048, "in dots, and a sharp screen shows it half as wide");
            Assert.IsTrue(PlayerSettings.allowFullscreenSwitch);
        }

        /// <summary>Without these words macOS asks its question with no reason, or says no by itself.</summary>
        [Test]
        [Platform("MacOsX")]
        public void AMacIsToldWhyTheGameLooksForFriends()
        {
            string app = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".app"), file = app + "/Contents/Info.plist";
            Directory.CreateDirectory(app + "/Contents/MacOS");
            try
            {
                File.WriteAllText(file, "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n"
                    + "<plist version=\"1.0\"><dict><key>CFBundleExecutable</key><string>game</string><key>CFBundleIdentifier</key><string>com.example.game</string></dict></plist>");
                File.Copy("/usr/bin/true", app + "/Contents/MacOS/game");
                MacBuild.SayWhy(app);
                // The second time it is there already.
                MacBuild.SayWhy(app);
                StringAssert.Contains($"<key>NSLocalNetworkUsageDescription</key>\n\t<string>{MacBuild.Why}</string>", File.ReadAllText(file));
                using Process check = Process.Start(new ProcessStartInfo("/usr/bin/codesign", $"--verify --deep --strict \"{app}\"") { UseShellExecute = false });
                check.WaitForExit();
                Assert.AreEqual(0, check.ExitCode, "signed again, because a Mac opens nothing that was changed after it was signed");
            }
            finally
            {
                Directory.Delete(app, true);
            }
        }
    }
}
