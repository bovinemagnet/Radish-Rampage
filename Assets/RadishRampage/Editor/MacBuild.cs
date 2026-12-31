using System.Diagnostics;
using UnityEditor;
using UnityEditor.Build;

namespace RadishRampage.EditorTools
{
    /// <summary>The same game for a Mac, from the menu or with <c>-executeMethod</c>. See docs/design/mac.md.</summary>
    public static class MacBuild
    {
        /// <summary>What macOS adds when it asks whether the game may look for friends.</summary>
        public const string Why = "To play in the same garden as a friend on your Wi-Fi.";

        private const string App = "Builds/mac/Radish Rampage.app";
        private const string WhyKey = "NSLocalNetworkUsageDescription";

        [MenuItem("Radish Rampage/Build Run with friends for Mac")]
        public static void Together()
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            PhoneBuild.Build(BuildTarget.StandaloneOSX, BuildTargetGroup.Standalone, SceneBuilder.RunScene, App, "RADISH_FAMILY", "RADISH_TOGETHER");
            SayWhy(App);
        }

        /// <summary>Unity has no setting for this. The app was signed before the change, so it is signed again, for nobody in particular.</summary>
        public static void SayWhy(string app)
        {
            Do("/usr/bin/plutil", $"-replace {WhyKey} -string \"{Why}\" \"{app}/Contents/Info.plist\"");
            Do("/usr/bin/codesign", $"--force --deep --sign - \"{app}\"");
        }

        private static void Do(string tool, string words)
        {
            using Process work = Process.Start(new ProcessStartInfo(tool, words) { UseShellExecute = false, CreateNoWindow = true });
            work.WaitForExit();
            if (work.ExitCode != 0) throw new BuildFailedException($"{tool} {words} ended with {work.ExitCode}");
        }
    }
}
