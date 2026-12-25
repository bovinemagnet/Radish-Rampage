using System.IO;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class BurrowTests
    {
        private RunContent _content;

        [SetUp]
        public void SetUp()
        {
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            SavedRun.Folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(SavedRun.Folder, true);
            SavedRun.Folder = null;
        }

        /// <summary>What a brand-new player has.</summary>
        internal static ItemSet FirstDay(RunContent content) => new Burrow().Open(content);

        /// <summary>How much of the Burrow a player has emptied.</summary>
        public enum Has { FirstDay, FreeGame, FullGame }

        internal static ItemSet Items(RunContent content, Has has) =>
            has == Has.FirstDay ? FirstDay(content) : has == Has.FreeGame ? Burrow.FreeItems(content) : Burrow.EveryItem(content);

        [Test]
        public void ANewPlayerStartsWithThreeWeaponsAndThreeCharms()
        {
            ItemSet open = FirstDay(_content);
            Assert.IsTrue(open.Has(ItemKind.Weapon, 0), "the starter");
            Assert.AreEqual(3, Enumerable.Range(0, _content.Weapons.Length).Count(id => open.Has(ItemKind.Weapon, id)));
            Assert.AreEqual(3, Enumerable.Range(0, _content.Charms.Length).Count(id => open.Has(ItemKind.Charm, id)));
        }

        [Test]
        public void ARunPaysWinOrLoseAndMoreForTheBoss()
        {
            Assert.AreEqual(0, Earnings.Clover(9.9f, false));
            Assert.AreEqual(18, Earnings.Clover(180f, false));
            Assert.AreEqual(43, Earnings.Clover(180f, true));
        }

        [Test]
        public void TheMostSplatsInARunAreKeptOnTheDevice()
        {
            Burrow burrow = Burrow.Load();
            Assert.IsFalse(burrow.KeepBest(0), "nothing to be proud of");
            Assert.IsTrue(burrow.KeepBest(12));
            Assert.IsFalse(burrow.KeepBest(12), "only as good");
            Assert.IsFalse(burrow.KeepBest(5));
            Assert.AreEqual(12, Burrow.Load().Best);
        }

        [Test]
        public void ARunTakesItsPlaceAmongTheBestOnItsMap()
        {
            var burrow = new Burrow();
            MapData home = _content.Map, away = _content.FullGameMaps[0];
            Assert.IsEmpty(burrow.BestRuns(home));
            Assert.AreEqual(0, burrow.KeepRun(home, new BestRun(0, 300, 0)), "nothing to be proud of");
            Assert.IsEmpty(burrow.BestRuns(home));

            Assert.AreEqual(1, burrow.KeepRun(home, new BestRun(50, 300, 0)));
            Assert.AreEqual(1, burrow.KeepRun(home, new BestRun(70, 200, 1)));
            Assert.AreEqual(3, burrow.KeepRun(home, new BestRun(50, 400, 2)), "only as good, so whoever was there first stays ahead");
            CollectionAssert.AreEqual(new[] { new BestRun(70, 200, 1), new BestRun(50, 300, 0), new BestRun(50, 400, 2) }, burrow.BestRuns(home));

            Assert.AreEqual(1, burrow.KeepRun(away, new BestRun(5, 60, 3)), "every map has its own list");
            Assert.AreEqual(1, burrow.BestRuns(away).Count);
            Assert.AreEqual(3, burrow.BestRuns(home).Count);
        }

        [Test]
        public void OnlyTheTenBestRunsStay()
        {
            var burrow = new Burrow();
            MapData map = _content.Map;
            for (int i = 1; i <= Burrow.MostBestRuns; i++) Assert.AreEqual(1, burrow.KeepRun(map, new BestRun(i * 10, 60, 0)));
            Assert.AreEqual(0, burrow.KeepRun(map, new BestRun(9, 60, 0)));
            Assert.AreEqual(0, burrow.KeepRun(map, new BestRun(10, 60, 0)), "only as good as the last one");
            Assert.AreEqual(10, burrow.KeepRun(map, new BestRun(11, 60, 0)));
            Assert.AreEqual(4, burrow.KeepRun(map, new BestRun(75, 60, 0)));
            CollectionAssert.AreEqual(new[] { 100, 90, 80, 75, 70, 60, 50, 40, 30, 20 }, burrow.BestRuns(map).Select(run => run.Splats));
        }

        [Test]
        public void TheBestRunsAreKeptOnTheDevice()
        {
            Burrow burrow = Burrow.Load();
            burrow.Bank(37);
            burrow.KeepBest(70);
            burrow.KeepRun(_content.Map, new BestRun(50, 300, 0));
            burrow.KeepRun(_content.Map, new BestRun(70, 200, 3));
            burrow.KeepRun(_content.FullGameMaps[1], new BestRun(8, 61, 2));

            burrow = Burrow.Load();
            Assert.AreEqual((37, 70), (burrow.Clover, burrow.Best));
            CollectionAssert.AreEqual(new[] { new BestRun(70, 200, 3), new BestRun(50, 300, 0) }, burrow.BestRuns(_content.Map));
            Assert.IsEmpty(burrow.BestRuns(_content.FullGameMaps[0]));
            CollectionAssert.AreEqual(new[] { new BestRun(8, 61, 2) }, burrow.BestRuns(_content.FullGameMaps[1]));
        }

        [Test]
        public void ABurrowFromBeforeTheBestRunsKeepsEverything()
        {
            using var stream = new MemoryStream();
            using var to = new BinaryWriter(stream);
            to.Write((byte)4);
            to.Write(37);
            to.Write(1);
            to.Write("Acorn Sling");
            to.Write(true);
            to.Write(1);
            to.Write(_content.Hats[0].name);
            to.Write(_content.Hats[0].name);
            to.Write(412);
            SaveFile.Write(Path.Combine(SavedRun.Folder, "burrow.save"), stream.ToArray());

            Check(Burrow.Load());
            Burrow.Load().KeepRun(_content.Map, new BestRun(8, 61, 2));
            Burrow burrow = Burrow.Load();
            Check(burrow);
            Assert.AreEqual(1, burrow.BestRuns(_content.Map).Count);

            void Check(Burrow old)
            {
                Assert.AreEqual((37, true, 412), (old.Clover, old.HasFullGame, old.Best));
                Assert.IsTrue(old.Has(old.Shelf(_content).Single(item => item.Key == "Acorn Sling")));
                Assert.AreSame(_content.Hats[0], old.Wearing(_content));
                Assert.IsEmpty(old.BestRuns(_content.FullGameMaps[0]));
            }
        }

        [Test]
        public void ABurrowFromBeforeBestScoresKeepsEverything()
        {
            using var stream = new MemoryStream();
            using var to = new BinaryWriter(stream);
            to.Write((byte)3);
            to.Write(37);
            to.Write(0);
            to.Write(true);
            to.Write(1);
            to.Write(_content.Hats[0].name);
            to.Write(_content.Hats[0].name);
            SaveFile.Write(Path.Combine(SavedRun.Folder, "burrow.save"), stream.ToArray());

            Burrow burrow = Burrow.Load();
            Assert.AreEqual((37, true, 0), (burrow.Clover, burrow.HasFullGame, burrow.Best));
            Assert.AreSame(_content.Hats[0], burrow.Wearing(_content));
        }

        [Test]
        public void CloverAndWhatItBoughtAreKeptOnTheDevice()
        {
            Burrow burrow = Burrow.Load();
            Assert.AreEqual(0, burrow.Clover);
            Assert.IsTrue(burrow.TryFindNext(_content, out ShelfItem first));
            Assert.IsFalse(burrow.TryBuy(first), "it is not free");

            burrow.Bank(first.Price - 1);
            Assert.IsFalse(burrow.TryBuy(first), "one short");
            burrow.Bank(6);
            Assert.IsTrue(burrow.TryBuy(first));
            Assert.IsFalse(burrow.TryBuy(first), "once is enough");

            burrow = Burrow.Load();
            Assert.AreEqual(5, burrow.Clover);
            Assert.IsTrue(burrow.Has(first));
            Assert.IsTrue(burrow.Open(_content).Has(first.Kind, first.Id));
            Assert.IsTrue(burrow.TryFindNext(_content, out ShelfItem second));
            Assert.AreNotEqual(first.Key, second.Key);
            Assert.GreaterOrEqual(second.Price, first.Price);
        }

        [Test]
        public void TheShelfRunsOutWhenEverythingIsBought()
        {
            Burrow burrow = Burrow.Load();
            burrow.Bank(10000);
            while (burrow.TryFindNext(_content, out ShelfItem next)) Assert.IsTrue(burrow.TryBuy(next), next.Key);
            Assert.AreEqual(Burrow.FreeItems(_content), burrow.Open(_content));
        }

        [Test]
        public void TheFullGameIsNeverSeenBeforeItIsBought()
        {
            RunContent content = WithFullGameItems();
            Burrow burrow = Burrow.Load();
            burrow.Bank(10000);
            while (burrow.TryFindNext(content, out ShelfItem next))
            {
                Assert.IsFalse(next.FullGame, $"{next.Key} was mentioned");
                Assert.IsTrue(burrow.TryBuy(next));
            }
            Assert.IsFalse(burrow.Shelf(content).Any(item => item.FullGame));
            Assert.AreEqual(Burrow.FreeItems(_content), burrow.Open(content));
            Assert.AreEqual(Burrow.FreeItems(_content), Burrow.FreeItems(content), "family seeds");
            using (var run = new Run(content, 1, Run.FullLength)) Assert.AreEqual(Burrow.FreeItems(_content), run.Open);

            burrow.HasFullGame = true;
            burrow = Burrow.Load();
            Assert.IsTrue(burrow.HasFullGame);
            Assert.AreEqual(content.Weapons.Length + content.Charms.Length, burrow.Shelf(content).Count());
            Assert.AreEqual(Burrow.FreeItems(_content).WithFullGame(), burrow.Open(content), "it still has to be earned");
            Assert.IsTrue(burrow.TryFindNext(content, out ShelfItem paid) && burrow.TryBuy(paid));
            Assert.IsTrue(burrow.Open(content).Has(paid.Kind, paid.Id));
            Assert.AreEqual(Burrow.FreeItems(_content), Burrow.FreeItems(content), "family seeds still match a phone without it");
        }

        [Test]
        public void ABurrowFromBeforeTheFullGameKeepsEverything()
        {
            using var stream = new MemoryStream();
            using var to = new BinaryWriter(stream);
            to.Write((byte)1);
            to.Write(37);
            to.Write(1);
            to.Write("Acorn Sling");
            SaveFile.Write(Path.Combine(SavedRun.Folder, "burrow.save"), stream.ToArray());

            Burrow burrow = Burrow.Load();
            Assert.AreEqual(37, burrow.Clover);
            Assert.IsTrue(burrow.Has(burrow.Shelf(_content).Single(item => item.Key == "Acorn Sling")));
            Assert.IsFalse(burrow.HasFullGame);
        }

        /// <summary>The real content, with one more weapon and one more charm that come with the full game.</summary>
        private RunContent WithFullGameItems()
        {
            RunContent content = Object.Instantiate(_content);
            WeaponData weapon = Object.Instantiate(_content.Weapons[0]);
            CharmData charm = Object.Instantiate(_content.Charms[0]);
            (weapon.name, weapon.Price, weapon.FullGame) = ("Paid weapon", 5, true);
            (charm.name, charm.Price, charm.FullGame) = ("Paid charm", 5, true);
            content.Weapons = content.Weapons.Append(weapon).ToArray();
            content.Charms = content.Charms.Append(charm).ToArray();
            return content;
        }

        [Test]
        public void G11_TheShelfHintsAtRecipesButKeepsQuietAboutTheFullGame()
        {
            Burrow burrow = Burrow.Load();
            RecipeData free = _content.Recipes.First(r => !r.NeedsFullGame);
            StringAssert.Contains(free.With.Title, burrow.Rumour(_content, new ShelfItem(0, free.From)));
            StringAssert.Contains(free.From.Title, burrow.Rumour(_content, new ShelfItem(0, free.With)));

            // Half of this one is free, and would give the other half away.
            RunContent content = Object.Instantiate(_content);
            RecipeData half = Object.Instantiate(free);
            half.From = _content.Weapons.First(w => w.FullGame);
            half.With = Object.Instantiate(free.With);
            half.With.name = "Free charm";
            content.Recipes = new[] { half };
            var charm = new ShelfItem(0, half.With);
            Assert.IsNull(burrow.Rumour(content, charm));
            burrow.HasFullGame = true;
            StringAssert.Contains(half.From.Title, burrow.Rumour(content, charm));
        }

        [Test]
        public void ARunOffersOnlyWhatItStartedWithEvenAfterASave()
        {
            ItemSet open = FirstDay(_content);
            using var run = new Run(_content, 3, Run.FullLength, Assists.None, open);
            using var bot = new RunBot(run);
            bot.PlayUntil(() => run.Experience.Level >= 12 || run.Phase == RunPhase.Over, 240f);
            AssertOnly(open, run);

            // Something is bought while the run waits on the title screen. It counts from the next run.
            using Run back = Run.Load(_content, run.Save());
            for (int level = 2; level < 60; level++)
                CollectionAssert.AreEqual(LevelUps.Roll(run.Seed, level, run.Loadout, run.Open, new (int, int)[0]), LevelUps.Roll(back.Seed, level, back.Loadout, back.Open, new (int, int)[0]));
            using var later = new RunBot(back);
            later.PlayUntil(() => back.Experience.Level >= 20 || back.Phase == RunPhase.Over, 240f);
            AssertOnly(open, back);
        }

        private static void AssertOnly(ItemSet open, Run run)
        {
            foreach (HeldItem weapon in run.Loadout.Weapons) Assert.IsTrue(open.Has(ItemKind.Weapon, weapon.Id));
            foreach (HeldItem charm in run.Loadout.Charms) Assert.IsTrue(open.Has(ItemKind.Charm, charm.Id));
        }
    }
}
