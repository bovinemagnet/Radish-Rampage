using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace RadishRampage.Tests
{
    public class CreditsTests
    {
        [Test]
        public void ABlankLineStartsANewGroup() =>
            CollectionAssert.AreEqual(new[] { "Ideas\nThe children", "Made with Unity" }, CreditsScreen.Groups("\nIdeas\r\nThe children \r\n \t\r\n\r\nMade with Unity\n"));

        [Test]
        public void WhatATextEditorMakesPrettyIsPlainAgain() =>
            CollectionAssert.AreEqual(new[] { "\"Mo's\" 'bean' - the best - ever..." }, CreditsScreen.Groups("“Mo’s” ‘bean’ – the\u00a0best — ever…"));

        [Test]
        public void EveryWordOnTheCreditsPageCanBeDrawn() => Assert.IsEmpty(ContentCheck.Unwritten());

        [Test]
        public void NoWordsOrAnOddLetterStopsABuild()
        {
            StringAssert.Contains("Credits.txt", ContentCheck.Unwritten(CreditsScreen.Credits, null).Single());
            StringAssert.Contains("Credits.txt", ContentCheck.Unwritten(CreditsScreen.Credits, " \n\n").Single());
            StringAssert.Contains("ő", ContentCheck.Unwritten(CreditsScreen.Credits, "Zoő and Zoő").Single());
            Assert.IsEmpty(ContentCheck.Unwritten(CreditsScreen.Credits, "Zoo's “friends”"));
        }

        /// <summary>Their licences ask for this. If it fails after Unity changes, copy the new notice into the small print.</summary>
        [TestCase("Assets/RadishRampage/UI/Fonts/Lilita One and Nunito - OFL.txt")]
        [TestCase("Packages/com.unity.render-pipelines.core/Third Party Notices.md")]
        [TestCase("Packages/com.unity.render-pipelines.universal/Third Party Notices.md")]
        [TestCase("LICENSE")]
        public void TheSmallPrintHasTheWholeNotice(string file)
        {
            string notice = OnOneLine(File.ReadAllText(Path.GetFullPath(file)));
            Assert.Greater(notice.Length, 1000);
            StringAssert.Contains(notice, OnOneLine(Resources.Load<TextAsset>(CreditsScreen.SmallPrint).text));

        }

        [Test]
        public void TheSmallPrintHasTheNoticeOfDotNet()
        {
            string folder = BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None);
            StringAssert.Contains(OnOneLine(File.ReadAllText(Path.Combine(folder, "il2cpp/unityaot/arm64/LICENSE.txt"))), OnOneLine(Resources.Load<TextAsset>(CreditsScreen.SmallPrint).text));
        }

        /// <summary>If it fails, the game's code uses something new. Look up its licence and add it to About.txt.</summary>
        [Test]
        public void ThePageAboutTheGameNamesEveryLibraryItsCodeUses()
        {
            string about = Resources.Load<TextAsset>(CreditsScreen.About).text;
            string[] libraries = new[] { "Runtime/RadishRampage.Runtime", "Rules/RadishRampage.Rules" }
                .SelectMany(file => JsonUtility.FromJson<References>(File.ReadAllText($"Assets/RadishRampage/{file}.asmdef")).references)
                .Select(name => PackageInfo.FindForAssetPath(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(name)))
                .Where(package => package != null).Select(package => package.displayName).ToArray();
            CollectionAssert.Contains(libraries, "Burst");
            Assert.IsEmpty(libraries.Where(library => !about.Contains(library)));
            foreach (string font in new[] { "LilitaOne", "Nunito-Black", "Nunito-SemiBold" })
                StringAssert.Contains(AssetDatabase.LoadAssetAtPath<Font>($"Assets/RadishRampage/UI/Fonts/{font}.ttf").fontNames[0].Split(new[] { " Black", " SemiBold" }, System.StringSplitOptions.None)[0], about);
        }

        private static string OnOneLine(string text) => Regex.Replace(string.Join(" ", CreditsScreen.Groups(text)), @"\s+", " ").Trim();

        [System.Serializable]
        private class References
        {
            public string[] references;
        }
    }
}
