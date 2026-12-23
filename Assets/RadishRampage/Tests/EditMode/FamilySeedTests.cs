using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using UnityEditor;

namespace RadishRampage.Tests
{
    public class FamilySeedTests
    {
        [Test]
        public void FourWordsLeadToOneSeedAndBack()
        {
            Assert.AreEqual(0UL, FamilySeed.From(0, 0, 0, 0));
            Assert.AreEqual("Acorn Acorn Acorn Biscuit", FamilySeed.Say(1));
            Assert.AreEqual("Moon Duck Teapot Sock", FamilySeed.Say(FamilySeed.From(12, 3, 18, 17)));
            Assert.AreEqual("Umbrella Umbrella Umbrella Umbrella", FamilySeed.Say(FamilySeed.From(19, 19, 19, 19)));
            Assert.AreNotEqual(FamilySeed.From(1, 2, 3, 4), FamilySeed.From(4, 3, 2, 1), "the order counts");

            Assert.IsTrue(FamilySeed.Is(FamilySeed.From(19, 19, 19, 19)));
            Assert.IsFalse(FamilySeed.Is(FamilySeed.From(19, 19, 19, 19) + 1));
            Assert.IsFalse(FamilySeed.Is((ulong)System.DateTime.UtcNow.Ticks), "an ordinary run");
        }

        [Test]
        public void EveryWordStartsWithItsOwnLetterAndNoneHasMoved()
        {
            Assert.AreEqual("ABCDEFGHIJKLMNOPRSTU", string.Concat(FamilySeed.Words.Select(word => word[0])));
        }

        [Test]
        public void G10_TwoPhonesGetTheSameMapAndChoices()
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            ulong seed = FamilySeed.From(12, 3, 18, 17);
            using var one = new Run(content, seed, Run.FullLength, Assists.None, Burrow.FreeItems(content));
            using var two = new Run(content, seed, Run.FullLength, Assists.SlowerEnemies, Burrow.FreeItems(content))
            {
                Tunnels = new TunnelRules { After = TunnelEnd.CavesIn, MostInARun = 3, LengthPercent = 50 }
            };

            Assert.AreEqual(one.Map.Fingerprint, two.Map.Fingerprint);
            for (int level = 2; level < 60; level++)
                CollectionAssert.AreEqual(LevelUps.Roll(one.Seed, level, one.Loadout, one.Open, new (int, int)[0]), LevelUps.Roll(two.Seed, level, two.Loadout, two.Open, new (int, int)[0]));
        }
    }
}
