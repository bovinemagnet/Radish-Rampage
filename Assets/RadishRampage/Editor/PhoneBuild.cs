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
        public static void AndroidRun() => Android(SceneBuilder.RunScene, "Builds/radish-run.apk", "RADISH_SLIDERS");

        [MenuItem("Radish Rampage/Build Swarm for Android")]
        public static void AndroidSwarm() => Android(SceneBuilder.SwarmScene, "Builds/radish-swarm.apk");

        [MenuItem("Radish Rampage/Build Swarm benchmark for Android")]
        public static void AndroidBenchmark() => Android(SceneBuilder.SwarmScene, "Builds/radish-benchmark.apk", "RADISH_BENCHMARK");

        [MenuItem("Radish Rampage/Build Run benchmark for Android")]
        public static void AndroidRunBenchmark() => Android(SceneBuilder.RunScene, "Builds/radish-run-benchmark.apk", "RADISH_BENCHMARK");

        private static void Android(string scene, string output, params string[] defines)
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                extraScriptingDefines = defines
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build {report.summary.result}: {report.summary.totalErrors} errors");
        }
    }
}
