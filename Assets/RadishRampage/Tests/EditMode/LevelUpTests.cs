using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.Rules;

namespace RadishRampage.Tests
{
    public class LevelUpTests
    {
        private static readonly ItemSet Ten = ItemSet.FirstOf(10, 10);
        private static readonly (int, int)[] NoRecipes = { };

        private static Loadout Full(int level)
        {
            var loadout = new Loadout();
            for (int id = 0; id < Loadout.SlotsPerKind; id++)
                for (int i = 0; i < level; i++)
                {
                    loadout.Take(ItemKind.Weapon, id);
                    loadout.Take(ItemKind.Charm, id);
                }
            return loadout;
        }

        [Test]
        public void AlwaysOffersThreeDifferentChoices()
        {
            var loadout = new Loadout();
            loadout.Take(ItemKind.Weapon, 0);

            for (int level = 2; level < 200; level++)
            {
                Offer[] offers = LevelUps.Roll(5, level, loadout, Ten, NoRecipes);
                Assert.AreEqual(3, offers.Length);
                Assert.AreEqual(3, offers.Select(o => (o.Treat, o.Kind, o.Id)).Distinct().Count());
            }
        }

        [Test]
        public void WithAllSlotsFullOnlyUpgradesAreOffered()
        {
            Loadout loadout = Full(1);

            for (int level = 2; level < 500; level++)
                foreach (Offer offer in LevelUps.Roll(9, level, loadout, Ten, NoRecipes))
                {
                    Assert.AreEqual(Treat.None, offer.Treat);
                    Assert.Greater(loadout.LevelOf(offer.Kind, offer.Id), 0);
                    Assert.AreEqual(loadout.LevelOf(offer.Kind, offer.Id) + 1, offer.NextLevel);
                }
        }

        [Test]
        public void AFullWeaponRackStillOffersNewCharms()
        {
            var loadout = new Loadout();
            for (int id = 0; id < Loadout.SlotsPerKind; id++) loadout.Take(ItemKind.Weapon, id);

            var fresh = new HashSet<ItemKind>();
            for (int level = 2; level < 200; level++)
                foreach (Offer offer in LevelUps.Roll(9, level, loadout, Ten, NoRecipes))
                    if (offer.NextLevel == 1) fresh.Add(offer.Kind);

            CollectionAssert.AreEquivalent(new[] { ItemKind.Charm }, fresh);
        }

        [Test]
        public void WhenEverythingIsMaxedTreatsFillTheCards()
        {
            Offer[] offers = LevelUps.Roll(1, 60, Full(Loadout.MaxLevel), Ten, NoRecipes);

            Assert.IsTrue(offers.All(o => o.Treat != Treat.None));
            Assert.AreEqual(3, offers.Select(o => o.Treat).Distinct().Count());
        }

        [Test]
        public void OnlyWhatIsOpenIsOffered()
        {
            ItemSet open = ItemSet.FirstOf(2, 0).With(ItemKind.Charm, 7);
            var loadout = new Loadout();
            loadout.Take(ItemKind.Weapon, 0);

            var offered = new HashSet<(ItemKind, int)>();
            for (int level = 2; level < 200; level++)
                foreach (Offer offer in LevelUps.Roll(9, level, loadout, open, NoRecipes))
                    if (offer.Treat == Treat.None) offered.Add((offer.Kind, offer.Id));

            CollectionAssert.AreEquivalent(new[] { (ItemKind.Weapon, 0), (ItemKind.Weapon, 1), (ItemKind.Charm, 7) }, offered);
        }

        /// <summary>Buying the full game must not make it harder to build up what Radish has.</summary>
        [Test]
        public void ALongerShelfDoesNotCrowdOutUpgradesOrTheOtherHalfOfARecipe()
        {
            var loadout = new Loadout();
            loadout.Take(ItemKind.Weapon, 0);
            loadout.Take(ItemKind.Weapon, 1);
            loadout.Take(ItemKind.Charm, 0);
            (int, int)[] recipes = { (0, 4), (3, 0) };

            (float upgrades, float halves) few = Shares(ItemSet.FirstOf(5, 5)), many = Shares(ItemSet.FirstOf(10, 10));
            Assert.AreEqual(few.upgrades, many.upgrades, 0.06f);
            Assert.AreEqual(few.halves, many.halves, 0.06f);

            (float, float) Shares(ItemSet open)
            {
                int upgrades = 0, halves = 0, cards = 0;
                for (ulong seed = 1; seed <= 3000; seed++)
                    foreach (Offer offer in LevelUps.Roll(seed, 5, loadout, open, recipes))
                    {
                        cards++;
                        if (offer.NextLevel > 1) upgrades++;
                        if (offer.NextLevel == 1 && (offer.Kind, offer.Id) is (ItemKind.Charm, 4) or (ItemKind.Weapon, 3)) halves++;
                    }
                return ((float)upgrades / cards, (float)halves / cards);
            }
        }

        [Test]
        public void ChoicesDependOnlyOnSeedLevelAndLoadout()
        {
            Loadout loadout = Full(2);

            CollectionAssert.AreEqual(LevelUps.Roll(77, 12, loadout, Ten, NoRecipes), LevelUps.Roll(77, 12, loadout, Ten, NoRecipes));
            bool everDiffers = Enumerable.Range(2, 20).Any(level =>
                !LevelUps.Roll(77, level, loadout, Ten, NoRecipes).SequenceEqual(LevelUps.Roll(78, level, loadout, Ten, NoRecipes)));
            Assert.IsTrue(everDiffers);
        }

        [Test]
        public void CannotTakeAFifthWeaponOrPassTheTopLevel()
        {
            Loadout loadout = Full(Loadout.MaxLevel);

            Assert.IsFalse(loadout.CanTake(ItemKind.Weapon, 5));
            Assert.IsFalse(loadout.CanTake(ItemKind.Weapon, 0));
            Assert.Throws<System.InvalidOperationException>(() => loadout.Take(ItemKind.Weapon, 5));
        }

        [Test]
        public void ExperienceCarriesOverAndCanGainSeveralLevels()
        {
            var experience = new Experience();
            int first = experience.Needed;

            Assert.AreEqual(0, experience.Add(first - 1));
            Assert.AreEqual(1, experience.Add(2));
            Assert.AreEqual(1, experience.Crumbs);
            Assert.AreEqual(2, experience.Level);
            Assert.Greater(experience.Add(1000), 3);
            Assert.Less(experience.Crumbs, experience.Needed);
        }

        [Test]
        public void DifficultyOnlyEverRises()
        {
            for (float t = 0; t < 1200; t += 5)
            {
                Assert.GreaterOrEqual(Difficulty.CrowdWanted(t + 5, 480), Difficulty.CrowdWanted(t, 480));
                Assert.GreaterOrEqual(Difficulty.HealthScale(t + 5, 480), Difficulty.HealthScale(t, 480));
                Assert.GreaterOrEqual(Difficulty.SpeedScale(t + 5, 480), Difficulty.SpeedScale(t, 480));
                Assert.LessOrEqual(Difficulty.CrowdWanted(t, 480), Difficulty.MostEnemies);
            }
            Assert.AreEqual(1f, Difficulty.PushLeft(480f, 480), "nothing changes until the Stampede");
            Assert.AreEqual(0.5f, Difficulty.PushLeft(600f, 480), 0.001f);
            Assert.AreEqual(0f, Difficulty.PushLeft(900f, 480), "and it is gone well before 15:00");
            Assert.IsFalse(Difficulty.IsStampede(479.9f, 480));
            Assert.IsTrue(Difficulty.IsStampede(480f, 480));
        }
    }
}
