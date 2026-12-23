using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    public class HatTests
    {
        private RunContent _content;

        private static IEnumerable<string> Titles() =>
            AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath).Hats.Select(hat => hat.Title);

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

        [Test]
        public void G13_EveryHatIsEarnedByDoingWhatItSays([ValueSource(nameof(Titles))] string title)
        {
            HatData hat = _content.Hats.Single(h => h.Title == title);
            using Run before = Start(Run.FullLength);
            Assert.IsFalse(hat.EarnedIn(before), "for nothing");
            using Run run = Do(hat);
            Assert.IsTrue(hat.EarnedIn(run), hat.Hint);
        }

        [Test]
        public void EveryBunnyHasAPlaceForAHatOnTopOfItsHead()
        {
            foreach (BunnyData bunny in _content.Bunnies)
            {
                Transform hat = bunny.Body.Hat.transform;
                Assert.IsNull(bunny.Body.Hat.sharedMesh, $"{bunny.Title} starts with bare ears");
                Assert.That(hat.position.y, Is.InRange(1f, 1.3f), bunny.Title);
                Assert.That(hat.lossyScale.x, Is.EqualTo(1f).Within(0.01f), $"a hat is the same size on {bunny.Title}");
            }
        }

        [Test]
        public void SettingsNeverPutAHatOutOfReach()
        {
            // The fewest tunnels that Settings allows, apart from none at all.
            const int fewest = 3;
            Assert.LessOrEqual(_content.Hats.Single(hat => hat.Feat == Feat.DigTunnels).Goal, fewest);
        }

        [Test]
        public void FloppingLateIsNotSilly()
        {
            HatData hat = Object.Instantiate(_content.Hats.Single(h => h.Feat == Feat.FlopWithin));
            using Run run = Do(hat);
            hat.Goal = (int)run.Clock;
            Assert.IsFalse(hat.EarnedIn(run));
        }

        [Test]
        public void AHatIsNewOnceAndIsStillThereTomorrow()
        {
            HatData hat = _content.Hats.Single(h => h.Feat == Feat.LeaveDroppings);
            using Run run = Do(hat);
            Burrow burrow = Burrow.Load();
            burrow.HasFullGame = true;
            CollectionAssert.IsEmpty(_content.Hats.Where(burrow.Has));
            Assert.IsNull(burrow.Wearing(_content));

            CollectionAssert.Contains(burrow.Award(_content, run), hat);
            CollectionAssert.IsEmpty(burrow.Award(_content, run));
            burrow.Wear(hat);

            burrow = Burrow.Load();
            Assert.IsTrue(burrow.Has(hat));
            Assert.IsTrue(burrow.HasFullGame);
            Assert.AreSame(hat, burrow.Wearing(_content));
            burrow.Wear(null);
            Assert.IsNull(Burrow.Load().Wearing(_content));
        }

        [Test]
        public void ABurrowFromBeforeHatsKeepsEverything()
        {
            using var stream = new MemoryStream();
            using var to = new BinaryWriter(stream);
            to.Write((byte)2);
            to.Write(37);
            to.Write(0);
            to.Write(true);
            SaveFile.Write(Path.Combine(SavedRun.Folder, "burrow.save"), stream.ToArray());

            Burrow burrow = Burrow.Load();
            Assert.AreEqual((37, true), (burrow.Clover, burrow.HasFullGame));
            Assert.IsNull(burrow.Wearing(_content));
            CollectionAssert.IsEmpty(_content.Hats.Where(burrow.Has));
        }

        private Run Start(float length) => new Run(_content, 3, length);

        /// <summary>Plays until the silly thing has been done.</summary>
        private Run Do(HatData hat)
        {
            _content = Object.Instantiate(_content);
            _content.Tuning.Hearts = hat.Feat == Feat.FlopWithin ? 1 : 200;
            _content.Map = Object.Instantiate(_content.Map);
            _content.Map.Bosses = new[] { Object.Instantiate(_content.Map.Bosses[0]) };
            _content.Map.Bosses[0].Stats.Health = 60f;
            Run run = Start(hat.Feat is Feat.FlopWithin or Feat.ReachTheStampede ? 1f : Run.FullLength);
            if (hat.Feat == Feat.MakeARecipe)
            {
                RecipeData recipe = _content.Recipes.First(r => r.From == _content.Weapons[0]);
                while (run.Weapon(0) == recipe.From && run.Loadout.LevelOf(ItemKind.Weapon, 0) < Loadout.MaxLevel) run.Loadout.Take(ItemKind.Weapon, 0);
                run.Loadout.Take(ItemKind.Charm, Array.IndexOf(_content.Charms, recipe.With));
                return run;
            }

            using var bot = new RunBot(run) { Digs = hat.Feat == Feat.DigTunnels, SeekGateAt = hat.Feat == Feat.BeatABoss ? 0f : float.MaxValue };
            Func<bool> done = hat.Feat switch
            {
                Feat.FlopWithin => () => run.Phase == RunPhase.Over,
                Feat.LeaveDroppings => () => run.DroppingsMade >= hat.Goal,
                Feat.DigTunnels => () => run.TunnelsDug >= hat.Goal,
                Feat.BeatABoss => () => run.BossBeaten,
                _ => () => run.IsStampede
            };
            // Standing still is how she grazes, and how to flop.
            if (hat.Feat is Feat.FlopWithin or Feat.LeaveDroppings) StandStill(run, done);
            else bot.PlayUntil(done, 300f);
            return run;
        }

        private static void StandStill(Run run, Func<bool> done)
        {
            for (float t = 0f; t < 300f && !done(); t += RunBot.Dt)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(default, RunBot.Dt);
            }
        }
    }
}
