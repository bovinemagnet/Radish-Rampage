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
            CollectionAssert.AreEquivalent(new[] { "Carrot Boomerang", "Acorn Sling", "Dandelion Puff", "Watering Can", "Muddy Paws" }, _content.Weapons.Where(w => !w.FullGame).Select(w => w.Title));
            CollectionAssert.AreEquivalent(new[] { "Lucky Foot", "Big Ears", "Spring Boots", "Second Breakfast", "Alarm Clock" }, _content.Charms.Where(c => !c.FullGame).Select(c => c.Title));
            Assert.AreEqual("Carrot Boomerang", _content.Weapons[0].Title, "the starter comes first");
        }

        [Test]
        public void TheFullGameAddsFiveWeapons()
        {
            CollectionAssert.AreEquivalent(new[] { "Bee Escort", "Garden Gnome", "Runaway Mower", "Wheelie Bin", "Grumpy Cloud" }, _content.Weapons.Where(w => w.FullGame).Select(w => w.Title));
        }

        [Test]
        public void BeesHurtWhoeverIsInTheirRingAndNobodyElse()
        {
            using var run = With("Bee Escort");
            WeaponStats stats = _quiet.Weapons[0].LevelOne;
            float2 radish = run.Radish.Position.xz;
            run.Swarm.Add(0, radish + new float2(0f, stats.Range), Tough);
            run.Swarm.Add(0, radish + new float2(0f, stats.Range + stats.Radius + 2f), Tough);
            float before = run.Swarm.Health[0];

            float lap = math.PI2 * stats.Range / stats.Speed;
            for (float t = 0f; t < lap * 3f; t += RunBot.Dt) run.Step(default, RunBot.Dt);

            Assert.That((before - run.Swarm.Health[0]) / stats.Damage, Is.InRange(2f, 6f), "about once a lap");
            Assert.AreEqual(before, run.Swarm.Health[1]);
            Assert.AreEqual(1, run.Projectiles.Count, "one bee stays one bee");
        }

        [Test]
        public void AGnomeStaysPutAndTwoOfThemThrowTwiceAsMuch()
        {
            float one = DamageFrom(1), two = DamageFrom(2);
            Assert.Greater(one, 0f);
            Assert.AreEqual(2f, two / one, 0.35f);

            float DamageFrom(int gnomes)
            {
                using var run = With("Garden Gnome");
                WeaponData gnome = _quiet.Weapons[0];
                gnome.LevelOne.Cooldown = 0.01f;
                gnome.LevelOne.Lifetime = 100f;
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(0f, 6f), Tough);
                float before = run.Swarm.Health[0];
                for (int i = 1; i <= gnomes; i++)
                {
                    if (i == gnomes) gnome.LevelOne.Cooldown = 100f;
                    run.Step(default, RunBot.Dt);
                }
                float2[] planted = run.Projectiles.Where(p => !p.IsShot).Select(p => p.Position).ToArray();
                Assert.AreEqual(gnomes, planted.Length);

                // Radish wanders off. They do not.
                for (float t = 0f; t < 6f; t += RunBot.Dt) run.Step(new RunInput { Move = new float2(1f, 0f) }, RunBot.Dt);
                CollectionAssert.AreEqual(planted, run.Projectiles.Where(p => !p.IsShot).Select(p => p.Position));
                Assert.Greater(math.distance(planted[0], run.Radish.Position.xz), 5f);
                return before - run.Swarm.Health[0];
            }
        }

        [Test]
        public void ABinRollsFasterAndHitsHarderDownhill()
        {
            _quiet.Map = Object.Instantiate(_content.Map);
            _quiet.Map.Start = Object.Instantiate(_content.Map.Start);
            _quiet.Map.Start.Drawing = "........\n.555555.\n.444444.\n.333r33.\n.222222.\n.111111.\n........\n........";

            (float fastest, float damage) down = RollTowards(-7f), up = RollTowards(7f);

            WeaponStats stats = _content.Weapons.Single(w => w.Title == "Wheelie Bin").LevelOne;
            Assert.Greater(down.fastest, stats.Speed * 1.3f);
            Assert.LessOrEqual(up.fastest, stats.Speed * 1.01f);
            Assert.Greater(down.damage, stats.Damage * 1.2f);

            (float, float) RollTowards(float north)
            {
                using var run = With("Wheelie Bin");
                _quiet.Weapons[0].LevelOne.Cooldown = 100f;
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(0f, north), Tough);
                float before = run.Swarm.Health[0], fastest = 0f;
                for (float t = 0f; t < 1.5f; t += RunBot.Dt)
                {
                    run.Step(default, RunBot.Dt);
                    foreach (Projectile bin in run.Projectiles) fastest = math.max(fastest, math.length(bin.Velocity));
                }
                return (fastest, before - run.Swarm.Health[0]);
            }
        }

        [Test]
        public void ACarrotHitsOnTheWayOutAndOnTheWayBack()
        {
            using var run = With("Carrot Boomerang");
            _quiet.Weapons[0].LevelOne.Cooldown = 100f;
            run.Swarm.Add(0, run.Radish.Position.xz + new float2(0f, 5f), Tough);
            float before = run.Swarm.Health[0], damage = _quiet.Weapons[0].LevelOne.Damage, atTheTurn = before;
            for (float t = 0f; t < 3f; t += RunBot.Dt)
            {
                run.Step(default, RunBot.Dt);
                if (run.Projectiles.Any(p => !p.Returning)) atTheTurn = run.Swarm.Health[0];
            }
            Assert.AreEqual(before - damage, atTheTurn, 0.01f);
            Assert.AreEqual(before - 2f * damage, run.Swarm.Health[0], 0.01f);
            Assert.IsEmpty(run.Projectiles, "caught");
        }

        [Test]
        public void TheRunawayMowerPloughsAStraightLineAndComesBack()
        {
            using var run = With("Runaway Mower");
            _quiet.Weapons[0].LevelOne.Cooldown = 100f;
            float2 radish = run.Radish.Position.xz;
            foreach (float2 at in new[] { new float2(0f, 4f), new float2(0f, 9f), new float2(5f, 4f) }) run.Swarm.Add(0, radish + at, Tough);
            float before = run.Swarm.Health[0], damage = _quiet.Weapons[0].LevelOne.Damage, furthest = 0f;
            for (float t = 0f; t < 4f; t += RunBot.Dt)
            {
                run.Step(default, RunBot.Dt);
                foreach (Projectile mower in run.Projectiles)
                {
                    Assert.AreEqual(radish.x, mower.Position.x, 0.2f, "straight");
                    furthest = math.max(furthest, mower.Position.y - radish.y);
                }
            }
            Assert.Greater(furthest, 10f);
            Assert.IsEmpty(run.Projectiles, "it came back");
            for (int i = 0; i < 2; i++) Assert.AreEqual(before - 2f * damage, run.Swarm.Health[i], 0.01f, "there and back");
            Assert.AreEqual(before, run.Swarm.Health[2], "not in the way");
        }

        [Test]
        public void TheWateringCanShovesWhoeverIsCloseAndReachesNoFurther()
        {
            using var run = With("Watering Can");
            _quiet.Weapons[0].LevelOne.Cooldown = 100f;
            float2 radish = run.Radish.Position.xz;
            run.Swarm.Add(0, radish + new float2(0f, 3f), Tough);
            run.Swarm.Add(0, radish + new float2(0f, 12f), Tough);
            float before = run.Swarm.Health[0];
            for (float t = 0f; t < 1.5f; t += RunBot.Dt) run.Step(default, RunBot.Dt);
            Assert.Less(run.Swarm.Health[0], before);
            Assert.Greater(math.distance(radish, run.Swarm.Positions[0]), 4f);
            Assert.AreEqual(before, run.Swarm.Health[1]);
        }

        [Test]
        public void MuddyFootprintsHurtWhoeverFollows()
        {
            using var run = With("Muddy Paws");
            var walk = new RunInput { Move = new float2(1f, 0f) };
            float2 trail = default;
            for (float t = 0f; t < 1.5f; t += RunBot.Dt)
            {
                run.Step(walk, RunBot.Dt);
                if (t < 0.7f) trail = run.Radish.Position.xz;
            }
            Assert.Greater(math.distance(trail, run.Radish.Position.xz), 3f);
            int follower = run.Swarm.Count;
            run.Swarm.Add(0, trail, Tough);
            run.Swarm.Add(0, trail + new float2(0f, 4f), Tough);
            float before = run.Swarm.Health[follower];
            for (float t = 0f; t < 1f; t += RunBot.Dt) run.Step(walk, RunBot.Dt);
            Assert.Less(run.Swarm.Health[follower], before);
            Assert.AreEqual(before, run.Swarm.Health[follower + 1], "beside the trail");
        }

        [Test]
        public void TheCloudPicksOnAnyoneInRange()
        {
            using var run = With("Grumpy Cloud");
            WeaponStats stats = _quiet.Weapons[0].LevelOne;
            float2 radish = run.Radish.Position.xz;
            for (int i = 0; i < 4; i++) run.Swarm.Add(0, radish + new float2(i * 5f - 7.5f, 4f), Tough);
            run.Swarm.Add(0, radish + new float2(0f, stats.Range + stats.Radius + 2f), Tough);
            float before = run.Swarm.Health[0];

            for (float t = 0f; t < stats.Cooldown * 25f; t += RunBot.Dt) run.Step(default, RunBot.Dt);

            for (int i = 0; i < 4; i++) Assert.Less(run.Swarm.Health[i], before, $"number {i}, near or not");
            Assert.AreEqual(before, run.Swarm.Health[4], "out of range");
        }

        [Test]
        public void EveryWeaponHurtsACrowd()
        {
            foreach (WeaponData weapon in _content.Weapons)
            {
                using var run = With(weapon.Title);
                for (int i = 0; i < 12; i++)
                {
                    math.sincos(i, out float s, out float c);
                    run.Swarm.Add(0, run.Radish.Position.xz + new float2(s, c) * (0.5f + i * 0.5f), Tough);
                }
                for (float t = 0f; t < 8f; t += RunBot.Dt) run.Step(default, RunBot.Dt);
                Assert.Greater(run.DamageBy(0), 0f, weapon.Title);
            }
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
            var boss = new Boss(_content.Map.Bosses[0].Stats, float2.zero, 100f, 100f);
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
                Enumerable.Range(0, 300).Count(chest => Chests.Open(4, chest, luck, new Loadout(), ItemSet.FirstOf(5, 5), new (int, int)[0]).Kind == FindKind.Item);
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
