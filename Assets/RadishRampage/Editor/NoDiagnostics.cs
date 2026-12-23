using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.EngineDiagnostics;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// Unity collects diagnostics from the players of every game that is linked to its cloud, until it is told not to.
    /// It keeps the answer in the Library folder, once for each kind of phone, where git cannot carry it. So the answer
    /// is given again whenever the editor opens or changes to another kind of phone.
    /// </summary>
    public sealed class NoDiagnostics : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        // A moment later, because an editor that is still opening has nowhere to keep the answer.
        [InitializeOnLoadMethod]
        private static void WhenTheEditorOpens() => EditorApplication.delayCall += Refuse;

        public static void Refuse()
        {
            if (EngineDiagnosticsSettings.enabled) EngineDiagnosticsSettings.enabled = false;
        }

        public void OnPreprocessBuild(BuildReport report) => Check(report.summary.platform);

        public static void Check(BuildTarget phone)
        {
            if (phone != EditorUserBuildSettings.activeBuildTarget)
                throw new BuildFailedException($"Switch to {phone} in the Build Profiles window first, or use -buildTarget. Unity only shows whether it would collect diagnostics for the phone that is chosen.");
            if (EngineDiagnosticsSettings.enabled)
                throw new BuildFailedException("This build would send diagnostics from children's phones to Unity. Turn off Diagnostics in the Build Profiles window.");
        }
    }
}
