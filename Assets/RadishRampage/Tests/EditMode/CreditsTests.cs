using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RadishRampage.EditorTools;
using UnityEngine;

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
        public void TheSmallPrintHasTheWholeNotice(string file)
        {
            string notice = OnOneLine(File.ReadAllText(Path.GetFullPath(file)));
            Assert.Greater(notice.Length, 1000);
            StringAssert.Contains(notice, OnOneLine(Resources.Load<TextAsset>(CreditsScreen.SmallPrint).text));

            static string OnOneLine(string text) => Regex.Replace(string.Join(" ", CreditsScreen.Groups(text)), @"\s+", " ").Trim();
        }
    }
}
