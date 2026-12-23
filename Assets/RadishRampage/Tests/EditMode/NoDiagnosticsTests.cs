using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.EngineDiagnostics;

namespace RadishRampage.Tests
{
    public class NoDiagnosticsTests
    {
        private bool _onWhenTheEditorOpened;

        // Before any other test here has turned it on or off.
        [OneTimeSetUp]
        public void Look() => _onWhenTheEditorOpened = EngineDiagnosticsSettings.enabled;

        [Test]
        public void UnityIsToldToCollectNothingAsSoonAsTheEditorOpens() => Assert.IsFalse(_onWhenTheEditorOpened);

        [Test]
        public void ABuildThatWouldCollectDiagnosticsIsRefused()
        {
            EngineDiagnosticsSettings.enabled = true;
            try
            {
                Assert.Throws<BuildFailedException>(() => NoDiagnostics.Check(EditorUserBuildSettings.activeBuildTarget));
            }
            finally
            {
                NoDiagnostics.Refuse();
            }
            Assert.IsFalse(EngineDiagnosticsSettings.enabled);
            Assert.DoesNotThrow(() => NoDiagnostics.Check(EditorUserBuildSettings.activeBuildTarget));
        }

        /// <summary>Unity keeps one answer for each kind of phone, and only shows the one for the kind that is chosen.</summary>
        [Test]
        public void ABuildForAPhoneThatIsNotChosenIsRefused()
        {
            NoDiagnostics.Refuse();
            BuildTarget other = EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS ? BuildTarget.Android : BuildTarget.iOS;
            Assert.Throws<BuildFailedException>(() => NoDiagnostics.Check(other));
        }
    }
}
