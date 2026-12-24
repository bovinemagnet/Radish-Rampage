using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    public class CharmTests
    {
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

        private Run Wearing(RunContent content, string charm, int level)
        {
            var run = new Run(content, 1, Run.FullLength);
            int id = System.Array.FindIndex(content.Charms, c => c.Title == charm);
            Assert.GreaterOrEqual(id, 0, charm);
            for (int i = 0; i < level; i++) run.Loadout.Take(ItemKind.Charm, id);
            return run;
        }

        [Test]
        public void TheFullGameAddsFiveCharms()
        {
            CollectionAssert.AreEquivalent(new[] { "Giant Seeds", "Extra Helping", "Slippery Soap", "Angry Compost", "Snooze Button" },
                _content.Charms.Where(c => c.FullGame).Select(c => c.Title));
        }

        [Test]
        public void GiantSeedsMakeEveryAttackBigger()
        {
            using var plain = Wearing(_quiet, "Giant Seeds", 0);
            using var big = Wearing(_quiet, "Giant Seeds", 5);
            for (int id = 1; id < 4; id++)
            {
                plain.Loadout.Take(ItemKind.Weapon, id);
                big.Loadout.Take(ItemKind.Weapon, id);
            }
            for (int slot = 0; slot < 4; slot++) Assert.Greater(big.WeaponStats(slot).Radius, plain.WeaponStats(slot).Radius * 1.3f);
        }

        [Test]
        public void EveryLevelOfExtraHelpingThrowsMore()
        {
            _quiet.Weapons = new[] { Object.Instantiate(_content.Weapons.Single(w => w.Title == "Acorn Sling")) };
            var thrown = new List<int>();
            for (int level = 0; level <= Loadout.MaxLevel; level++)
            {
                using var run = Wearing(_quiet, "Extra Helping", level);
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(0f, 15f), 100000f);
                var seen = new HashSet<int>();
                while (run.Clock < _quiet.Weapons[0].LevelOne.Cooldown * 9.5f)
                {
                    run.Step(default, RunBot.Dt);
                    foreach (Projectile acorn in run.Projectiles) seen.Add(acorn.Throw);
                }
                thrown.Add(seen.Count);
            }
            Assert.AreEqual(10, thrown[0]);
            for (int level = 1; level <= Loadout.MaxLevel; level++) Assert.Greater(thrown[level], thrown[level - 1], $"level {level}");
            Assert.LessOrEqual(thrown[Loadout.MaxLevel], 30, "at most two more each time");
        }

        [Test]
        public void SpringBootsBinkyHigher()
        {
            Assert.Greater(Highest(3), Highest(0) * 1.3f);

            float Highest(int level)
            {
                using var run = Wearing(_quiet, "Spring Boots", level);
                float ground = run.Radish.Position.y, highest = 0f;
                for (int i = 0; i < 60; i++)
                {
                    run.Step(new RunInput { ButtonHeld = i < 3 }, RunBot.Dt);
                    highest = math.max(highest, run.Radish.Position.y - ground);
                }
                return highest;
            }
        }

        [Test]
        public void SecondBreakfastAddsAHeartEachTime()
        {
            using var plain = Wearing(_quiet, "Second Breakfast", 0);
            using var full = Wearing(_quiet, "Second Breakfast", 2);
            Assert.AreEqual(plain.MaxHearts + 2, full.MaxHearts);
        }

        [Test]
        public void AnAlarmClockMakesWeaponsFireFaster()
        {
            _quiet.Weapons = new[] { Object.Instantiate(_content.Weapons.Single(w => w.Title == "Acorn Sling")) };
            Assert.Greater(Thrown(5), Thrown(0) * 1.5f);

            int Thrown(int level)
            {
                using var run = Wearing(_quiet, "Alarm Clock", level);
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(0f, 15f), 100000f);
                var seen = new HashSet<int>();
                while (run.Clock < 20f)
                {
                    run.Step(default, RunBot.Dt);
                    foreach (Projectile acorn in run.Projectiles) seen.Add(acorn.Throw);
                }
                return seen.Count;
            }
        }

        [Test]
        public void SlipperySoapSlidesFurtherAndKnocksEnemiesOver()
        {
            (float slid, float shoved) plain = Slide(0), soapy = Slide(3);
            Assert.Greater(soapy.slid, plain.slid + 0.5f);
            Assert.Less(plain.shoved, 0.1f);
            Assert.Greater(soapy.shoved, 1f);

            (float, float) Slide(int level)
            {
                _quiet.Weapons = new[] { Object.Instantiate(_content.Weapons[0]) };
                _quiet.Weapons[0].LevelOne.Range = 0.01f;
                using var run = Wearing(_quiet, "Slippery Soap", level);
                var input = new RunInput { Move = new float2(1f, 0f) };
                for (float t = 0f; t < 0.8f; t += RunBot.Dt) run.Step(input, RunBot.Dt);
                float2 start = run.Radish.Position.xz, bystander = start + new float2(2f, 1.3f);
                int pea = run.Swarm.Count;
                run.Swarm.Add(0, bystander, 1000f);
                input.ButtonHeld = true;
                for (float t = 0f; t < 1.5f; t += RunBot.Dt) run.Step(input, RunBot.Dt);
                return (math.distance(start, run.Radish.Position.xz), math.distance(bystander, run.Swarm.Positions[pea]));
            }
        }

        [Test]
        public void LateInTheStampedeWeaponsStopShovingTheCrowd()
        {
            Assert.Greater(Shoved(1f), 1f);
            Assert.Less(Shoved(250f), 0.1f);

            float Shoved(float seconds)
            {
                _quiet.Weapons = new[] { Object.Instantiate(_content.Weapons[0]) };
                _quiet.Weapons[0].LevelOne.Push = 20f;
                _quiet.Weapons[0].LevelOne.Damage = 0.001f;
                using var run = new Run(_quiet, 1, 1f);
                while (run.Clock < seconds) run.Step(default, RunBot.Dt);
                float2 start = run.Radish.Position.xz + new float2(0f, 4f);
                // Late on the crowd is full, so somebody already in it has to do.
                int pea = run.Swarm.Count == Difficulty.MostEnemies ? 0 : run.Swarm.Count;
                if (pea == 0) run.Swarm.MoveTo(pea, start);
                else run.Swarm.Add(0, start, 100000f);
                float hurt = run.DamageBy(0);
                for (float t = 0f; t < 3f; t += RunBot.Dt) run.Step(default, RunBot.Dt);
                Assert.Greater(run.DamageBy(0), hurt, "the carrot has to hit");
                return math.distance(start, run.Swarm.Positions[pea]);
            }
        }

        [Test]
        public void AngryCompostBringsMoreVegetables()
        {
            int plain = Crowd(0), angry = Crowd(5);
            Assert.Greater(angry, plain * 1.4f);

            int Crowd(int level)
            {
                using var run = Wearing(_quiet, "Angry Compost", level);
                while (run.Clock < 40f) run.Step(default, RunBot.Dt);
                return run.Swarm.Count;
            }
        }

        [Test]
        public void TheSnoozeButtonWorksOnceARunEvenAfterASave()
        {
            _content = Object.Instantiate(_content);
            _content.Tuning.LoafSecondsPerHeart = 1000f;
            _content.Tuning.HeartsPerLevel = 0;
            Run run = Wearing(_content, "Snooze Button", 2);
            try
            {
                while ((run.Events & RunEvents.Snooze) == 0)
                {
                    Assert.AreNotEqual(RunPhase.Over, run.Phase);
                    StandStill(run);
                    Assert.Less(run.Clock, 300f);
                }
                Assert.AreEqual(3, run.Hearts, "one, and one for each level");
                Assert.IsTrue(run.IsSafe);
                Assert.AreNotEqual(RunPhase.Over, run.Phase);

                Run back = Run.Load(_content, run.Save());
                run.Dispose();
                run = back;
                while (run.Phase != RunPhase.Over)
                {
                    StandStill(run);
                    Assert.AreEqual(0, (int)(run.Events & RunEvents.Snooze), "once is enough");
                    Assert.Less(run.Clock, 900f);
                }
            }
            finally
            {
                run.Dispose();
            }
        }

        private static void StandStill(Run run)
        {
            if (run.Phase == RunPhase.Choosing) run.Choose(0);
            run.Step(default, RunBot.Dt);
        }
    }
}
