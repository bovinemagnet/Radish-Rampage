using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TextCore.Text;

namespace RadishRampage.Tests
{
    public class FontTests
    {
        [TestCase("TitleFont")]
        [TestCase("GameFont")]
        [TestCase("BoldFont")]
        public void EveryFontHasEveryLetterAndKeepsThemTogether(string name)
        {
            var font = AssetDatabase.LoadAssetAtPath<FontAsset>($"Assets/RadishRampage/UI/{name}.asset");
            Assert.IsNotNull(font, "choose Radish Rampage > Rebuild fonts");
            Assert.IsEmpty(string.Concat(Enumerable.Range(' ', '~' - ' ' + 1).Select(c => (char)c).Append('·').Where(letter => !font.HasCharacter(letter))));
            Assert.AreEqual(0f, font.boldStyleSpacing, "outlined words would be spread out");
        }

        /// <summary>Or the clock would jump about as it ticks.</summary>
        [Test]
        public void EveryDigitOfTheClockIsAsWideAsTheNext()
        {
            var font = AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/RadishRampage/UI/BoldFont.asset");
            Assert.AreEqual(1, "0123456789".Select(digit => font.characterLookupTable[digit].glyph.metrics.horizontalAdvance).Distinct().Count());
        }
    }
}
