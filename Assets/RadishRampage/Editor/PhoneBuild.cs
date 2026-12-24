using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace RadishRampage.EditorTools
{
    /// <summary>Phone builds, from the menu or with <c>-executeMethod</c>.</summary>
    public static class PhoneBuild
    {
        [MenuItem("Radish Rampage/Build Feel for Android")]
        public static void AndroidFeel() => Android(SceneBuilder.FeelScene, "Builds/radish-feel.apk");

        [MenuItem("Radish Rampage/Build Run for Android")]
        public static void AndroidRun() => Android(SceneBuilder.RunScene, "Builds/radish-run.apk", "RADISH_FAMILY");

        [MenuItem("Radish Rampage/Build Swarm for Android")]
        public static void AndroidSwarm() => Android(SceneBuilder.SwarmScene, "Builds/radish-swarm.apk");

        [MenuItem("Radish Rampage/Build Swarm benchmark for Android")]
        public static void AndroidBenchmark() => Android(SceneBuilder.SwarmScene, "Builds/radish-benchmark.apk", "RADISH_BENCHMARK");

        [MenuItem("Radish Rampage/Build Run benchmark for Android")]
        public static void AndroidRunBenchmark() => Android(SceneBuilder.RunScene, "Builds/radish-run-benchmark.apk", "RADISH_BENCHMARK");

        /// <summary>Writes an Xcode project. Only putting it on a real iPhone needs an Apple developer account.</summary>
        [MenuItem("Radish Rampage/Build Run for iPhone")]
        public static void IPhoneRun()
        {
            // A thumb that swipes near an edge must not close the game. A second swipe still does.
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;
            Build(BuildTarget.iOS, BuildTargetGroup.iOS, SceneBuilder.RunScene, "Builds/radish-run-ios", "RADISH_FAMILY");
        }

        private static void Android(string scene, string output, params string[] defines)
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, BuildTargetGroup.Android, scene, output, defines);
        }

        private static void Build(BuildTarget target, BuildTargetGroup group, string scene, string output, params string[] defines)
        {
            NoDiagnostics.Refuse();
            GardenMusic.BringIn();
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = output,
                target = target,
                targetGroup = group,
                extraScriptingDefines = defines
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{target} build {report.summary.result}: {report.summary.totalErrors} errors");
        }
    }
}
