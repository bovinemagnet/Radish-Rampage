using System;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    public class DialTests
    {
        private RunContent _content;

        [SetUp]
        public void SetUp() => _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        private Run With(Dial dial, int percent)
        {
            var run = new Run(_content, 1, Run.FullLength);
            run.Dials[dial] = percent;
            return run;
        }

        private static void Wait(Run run, float seconds, RunInput input = default)
        {
            for (float t = 0f; t < seconds; t += RunBot.Dt)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(input, RunBot.Dt);
            }
        }

        [Test]
        public void EveryDialStartsAtNormalAndStaysInRange()
        {
            var dials = new Dials();
            foreach (Dial dial in Enum.GetValues(typeof(Dial)))
            {
                Assert.AreEqual(100, dials[dial]);
                dials[dial] = 100000;
                Assert.AreEqual(Dials.Most, dials[dial]);
                dials[dial] = 0;
                Assert.AreEqual(Dials.Least, dials[dial], "nothing can be switched off altogether");
            }
            dials.Reset();
            foreach (Dial dial in Enum.GetValues(typeof(Dial))) Assert.AreEqual(100, dials[dial]);
        }

        [Test]
        public void TheCrowdGrowsAndShrinks()
        {
            using Run few = With(Dial.HowMany, 50), many = With(Dial.HowMany, 200);
            Wait(few, 12f);
            Wait(many, 12f);
            Assert.Greater(many.Swarm.Count, few.Swarm.Count * 2);
        }

        [Test]
        public void ToughVegetablesTakeMoreHits()
        {
            using Run soft = With(Dial.VegetableHealth, 50), tough = With(Dial.VegetableHealth, 300);
            Wait(soft, 25f);
            Wait(tough, 25f);
            Assert.Greater(soft.Defeats, tough.Defeats);
        }

        [Test]
        public void WeaponsHitHarder()
        {
            using Run plain = With(Dial.WeaponDamage, 100), hard = With(Dial.WeaponDamage, 200);
            Assert.AreEqual(plain.WeaponStats(0).Damage * 2f, hard.WeaponStats(0).Damage, 0.001f);
        }

        [Test]
        public void VegetablesHurry()
        {
            Assert.Less(Closest(200), Closest(50) - 2f);

            float Closest(int percent)
            {
                RunContent quiet = Object.Instantiate(_content);
                quiet.Weapons = new[] { Object.Instantiate(_content.Weapons[0]) };
                quiet.Weapons[0].LevelOne.Range = 0.01f;
                using var run = new Run(quiet, 1, Run.FullLength);
                run.Dials[Dial.VegetableSpeed] = percent;
                Wait(run, 4f);
                float closest = float.MaxValue;
                for (int i = 0; i < run.Swarm.Count; i++) closest = math.min(closest, math.distance(run.Swarm.Positions[i], run.Radish.Position.xz));
                return closest;
            }
        }

        [Test]
        public void RadishRunsFasterAndBinkiesHigher()
        {
            using Run plain = With(Dial.RadishSpeed, 100), quick = With(Dial.RadishSpeed, 150), bouncy = With(Dial.BinkyHeight, 200);
            Assert.AreEqual(plain.RabbitTuning.WalkSpeed * 1.5f, quick.RabbitTuning.WalkSpeed, 0.001f);
            // Twice the height takes the square root of twice the speed.
            Assert.AreEqual(plain.RabbitTuning.BinkySpeed * math.sqrt(2f), bouncy.RabbitTuning.BinkySpeed, 0.001f);
        }

        [Test]
        public void CrumbsAreWorthMore()
        {
            using Run plain = With(Dial.Crumbs, 100), rich = With(Dial.Crumbs, 300);
            Wait(plain, 30f);
            Wait(rich, 30f);
            Assert.Greater(rich.Experience.Level, plain.Experience.Level);
        }

        [Test]
        public void TheBossIsTougher()
        {
            Assert.AreEqual(Health(100) * 2f, Health(200), 1f);

            float Health(int percent)
            {
                using Run run = With(Dial.BossHealth, percent);
                using var bot = new RunBot(run) { SeekGateAt = 0f };
                bot.PlayUntil(() => run.Boss != null || run.Phase == RunPhase.Over, 90f);
                Assert.IsNotNull(run.Boss);
                // The clock counts for a little too, and the two runs reach the gate at slightly different times.
                return run.Boss.MaxHealth / math.sqrt(Difficulty.HealthScale(run.Clock, run.Length));
            }
        }
    }
}
