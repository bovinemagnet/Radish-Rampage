using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Mathematics;
using UnityEditor;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    public class WeaponTests
    {
        private const float Tough = 1000f;

        private RunContent _content;

        /// <summary>As shipped, but the enemies are far too slow to arrive.</summary>
        private RunContent _quiet;

        [SetUp]
        public void SetUp()
        {
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            _quiet = Object.Instantiate(_content);
            _quiet.Enemies = System.Array.ConvertAll(_content.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in _quiet.Enemies) enemy.Stats.Speed = 0.01f;
        }

        [Test]
        public void TheFreeGameHasFiveWeaponsAndFiveCharms()
        {
            CollectionAssert.AreEquivalent(new[] { "Carrot Boomerang", "Acorn Sling", "Dandelion Puff", "Watering Can", "Muddy Paws" }, _content.Weapons.Select(w => w.Title));
            CollectionAssert.AreEquivalent(new[] { "Lucky Foot", "Big Ears", "Spring Boots", "Second Breakfast", "Alarm Clock" }, _content.Charms.Select(c => c.Title));
            Assert.AreEqual("Carrot Boomerang", _content.Weapons[0].Title, "the starter comes first");
        }

        [Test]
        public void AnAcornHitsOneThingHardFromFarAway()
        {
            using var run = With("Acorn Sling");
            float2 radish = run.Radish.Position.xz;
            run.Swarm.Add(0, radish + new float2(0f, 15f), Tough);
            run.Swarm.Add(0, radish + new float2(0f, 16.5f), Tough);
            float before = run.Swarm.Health[0];

            for (float t = 0f; t < 1.2f; t += RunBot.Dt) run.Step(default, RunBot.Dt);

            Assert.AreEqual(before - _quiet.Weapons[0].LevelOne.Damage, run.Swarm.Health[0], 0.01f);
            Assert.AreEqual(before, run.Swarm.Health[1], "it stops at the first thing it hits");
            Assert.IsEmpty(run.Projectiles);
        }

        [Test]
        public void ADandelionSeedPopsOnContactAndHurtsWhoeverIsClose()
        {
            using var run = With("Dandelion Puff");
            WeaponStats stats = _quiet.Weapons[0].LevelOne;
            float2 radish = run.Radish.Position.xz;
            run.Swarm.Add(0, radish + new float2(0f, 4f), Tough);
            run.Swarm.Add(0, radish + new float2(stats.Blast, 4f), Tough);
            run.Swarm.Add(0, radish + new float2(stats.Blast + 2f, 4f), Tough);
            float before = run.Swarm.Health[0];

            bool popped = false;
            for (float t = 0f; t < 3f && !popped; t += RunBot.Dt)
            {
                run.Step(default, RunBot.Dt);
                popped = run.Pops.Count > 0;
            }

            Assert.IsTrue(popped);
            Assert.AreEqual(before - 2f * stats.Damage, run.Swarm.Health[0], 0.01f, "touched, then popped on");
            Assert.AreEqual(before - stats.Damage, run.Swarm.Health[1], 0.01f, "caught in the pop");
            Assert.AreEqual(before, run.Swarm.Health[2], "too far away");
        }

        [Test]
        public void APopDoesNotProtectAnyoneFromTheNextSeed()
        {
            // Seeds thrown together arrive at different times, and a pop is newer than all of them.
            using var run = With("Dandelion Puff");
            _quiet.Weapons[0].LevelOne.Cooldown = 100f;
            _quiet.Weapons[0].LevelOne.Count = 3;
            _quiet.Weapons[0].LevelOne.Spread = 6f;
            float2 radish = run.Radish.Position.xz;
            run.Swarm.Add(0, radish + new float2(0f, 3f), Tough);

            int pops = 0;
            for (float t = 0f; t < 3f; t += RunBot.Dt)
            {
                run.Step(default, RunBot.Dt);
                pops += run.Pops.Count;
            }

            Assert.AreEqual(3, pops);
        }

        [Test]
        public void TheBossUsesUpWhatHitsHim()
        {
            var boss = new Boss(_content.Boss.Stats, float2.zero, 100f, 100f);
            using var hits = new NativeArray<HitCircle>(2, Allocator.Temp)
            {
                [0] = new HitCircle { Radius = 0.5f, Damage = 10f, Serial = 1, MaxHits = 1 },
                [1] = new HitCircle { Radius = 0.5f, Damage = 10f, Serial = 2, MaxHits = 1 }
            };
            // The second one has already hit a pea.
            using var counts = new NativeArray<int>(2, Allocator.Temp) { [1] = 1 };

            boss.TakeHits(hits, counts, new float[Swarm.Sources]);

            Assert.AreEqual(90f, boss.Health);
            Assert.AreEqual(1, counts[0]);
        }

        [Test]
        public void BigEarsCollectsCrumbsFromFurtherAway()
        {
            Assert.AreEqual(0, CrumbsEaten(0));
            Assert.Greater(CrumbsEaten(3), 0);
        }

        [Test]
        public void ALuckyFootFindsMoreThingsInCrates()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            Assert.AreEqual(0, run.ChestLuck);
            Hold(run, "Lucky Foot", 5);
            Assert.That(run.ChestLuck, Is.InRange(20, 50));

            Assert.Greater(ItemsFound(run.ChestLuck), ItemsFound(0) + 50);

            int ItemsFound(int luck) =>
                Enumerable.Range(0, 300).Count(chest => Chests.Open(4, chest, luck, new Loadout(), ItemSet.FirstOf(5, 5)).Kind == FindKind.Item);
        }

        private int CrumbsEaten(int bigEars)
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            Hold(run, "Big Ears", bigEars);
            // Carrots reach it from here, but she does not without help.
            run.Swarm.Add(0, run.Radish.Position.xz + new float2(0f, _quiet.Tuning.PickUpRadius + 1.5f), 0.01f);
            for (float t = 0f; t < 2f; t += RunBot.Dt) run.Step(default, RunBot.Dt);
            Assert.AreEqual(1, run.Defeats);
            return run.Experience.Crumbs;
        }

        private static void Hold(Run run, string charm, int level)
        {
            int id = System.Array.FindIndex(AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath).Charms, c => c.Title == charm);
            for (int i = 0; i < level; i++) run.Loadout.Take(ItemKind.Charm, id);
        }

        /// <summary>A run with only this weapon, fired one at a time.</summary>
        private Run With(string weapon)
        {
            _quiet.Weapons = new[] { Object.Instantiate(_content.Weapons.Single(w => w.Title == weapon)) };
            _quiet.Weapons[0].LevelOne.Count = 1;
            return new Run(_quiet, 1, Run.FullLength);
        }
    }
}
