using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    /// <summary>What an ability does. The numbers here are not the shipped ones, so tuning a bunny breaks nothing.</summary>
    public class AbilityTests
    {
        private RunContent _content;

        [SetUp]
        public void SetUp() => _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        private Run With(BunnyAbility ability, RunContent content = null) => new Run(content != null ? content : _content, 1, Run.FullLength) { Ability = ability };

        [Test]
        public void ABunnyWithNoAbilityPlaysByTheUsualNumbers() =>
            Assert.AreEqual(_content.Tuning, default(BunnyAbility).On(_content.Tuning));

        [Test]
        public void NoAbilityCanTuneAWaitBelowNothing()
        {
            RunTuning silly = new BunnyAbility { FewerDefeats = 1000, SoonerLoaf = 1000f, QuickerHearts = 1000f }.On(_content.Tuning);
            Assert.AreEqual(1, silly.ThumpDefeats);
            Assert.AreEqual(0f, silly.LoafDelay);
            Assert.Greater(silly.LoafSecondsPerHeart, 0f);
        }

        [Test]
        public void AFurtherThumpReachesFurther()
        {
            float edge = _content.Tuning.ThumpRadius + 1.5f;
            Assert.AreEqual(0f, HurtByAThump(default));
            Assert.Greater(HurtByAThump(new BunnyAbility { FurtherThump = 2f }), 0f);

            float HurtByAThump(BunnyAbility ability)
            {
                using Run run = With(ability);
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(edge, 0f), 1000f);
                float whole = run.Swarm.Health[0];
                run.Step(new RunInput { Thump = true }, RunBot.Dt);
                Assert.IsTrue((run.Events & RunEvents.Thump) != 0);
                run.Finish();
                return whole - run.Swarm.Health[0];
            }
        }

        [Test]
        public void FewerDefeatsChargeAThump()
        {
            const int fewer = 10;
            int needed = _content.Tuning.ThumpDefeats - fewer;
            Assert.Less(ChargeAfterDefeats(default), 1f);
            Assert.AreEqual(1f, ChargeAfterDefeats(new BunnyAbility { FewerDefeats = fewer }), 1e-3f);

            float ChargeAfterDefeats(BunnyAbility ability)
            {
                using Run run = With(ability);
                run.Step(new RunInput { Thump = true }, RunBot.Dt);
                Assert.AreEqual(0f, run.ThumpCharge);
                using var bot = new RunBot(run) { UsesButtons = false };
                bot.PlayUntil(() => run.Defeats >= needed, 120f);
                Assert.AreEqual(needed, run.Defeats);
                return run.ThumpCharge;
            }
        }

        [Test]
        public void ASoonerLoafStartsSooner()
        {
            Assert.AreEqual(1f, SecondsToLoaf(default) - SecondsToLoaf(new BunnyAbility { SoonerLoaf = 1f }), 0.1f);

            float SecondsToLoaf(BunnyAbility ability)
            {
                using Run run = With(ability);
                float t = 0f;
                for (; !run.IsLoafing; t += RunBot.Dt)
                {
                    Assert.Less(t, 5f);
                    run.Step(default, RunBot.Dt);
                }
                return t;
            }
        }

        [Test]
        public void QuickerHeartsHealFaster()
        {
            Assert.AreEqual(1.5f, SecondsToHeal(default) - SecondsToHeal(new BunnyAbility { QuickerHearts = 1.5f }), 0.2f);

            float SecondsToHeal(BunnyAbility ability)
            {
                RunContent calm = Object.Instantiate(_content);
                calm.Tuning.SafeSeconds = 1000f;
                using Run run = With(ability, calm);
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(0.4f, 0f), 1000f);
                float t = 0f;
                float hurtAt = -1f;
                for (; t < 60f; t += RunBot.Dt)
                {
                    if (run.Phase == RunPhase.Choosing) run.Choose(0);
                    run.Step(default, RunBot.Dt);
                    if (hurtAt < 0f && run.Hearts < run.MaxHearts) hurtAt = t;
                    if (hurtAt >= 0f && run.Hearts == run.MaxHearts) return t - hurtAt;
                }
                Assert.Fail("never healed");
                return 0f;
            }
        }

        [Test]
        public void AHigherBinkyAddsToTheBootsAndTheSlider()
        {
            using Run plain = With(default), keen = With(new BunnyAbility { HigherBinky = 0.1f });
            Assert.AreEqual(1.1f, keen.RabbitTuning.BinkySpeed / plain.RabbitTuning.BinkySpeed, 1e-3f);

            foreach (Run run in new[] { plain, keen })
            {
                Autopilot.FillLoadout(run.Loadout, _content, "Spring Boots");
                run.Dials[Dial.BinkyHeight] = 200;
            }
            Assert.AreEqual(1.1f, keen.RabbitTuning.BinkySpeed / plain.RabbitTuning.BinkySpeed, 1e-3f);
        }

        [Test]
        public void AWiderTwistReachesFurtherAndAHarderOneFlingsFurther()
        {
            float edge = _content.Tuning.TwistRadius + 1.2f;
            Assert.Greater(AwayAfterATwist(edge, new BunnyAbility { WiderTwist = 2f }), AwayAfterATwist(edge, default) + 0.5f);
            Assert.Greater(AwayAfterATwist(2f, new BunnyAbility { HarderFling = 0.5f }), AwayAfterATwist(2f, default) + 0.5f);

            float AwayAfterATwist(float from, BunnyAbility ability)
            {
                using Run run = With(ability);
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(from, 0f), 1000f);
                for (int i = 0; i < 24; i++) run.Step(new RunInput { ButtonHeld = i < 3 || i >= 9 && i < 12 }, RunBot.Dt);
                run.Finish();
                return math.distance(run.Swarm.Positions[0], run.Radish.Position.xz);
            }
        }

        [Test]
        public void EnemiesSlowDownToGazeOnlyWhenTheyAreNear()
        {
            Assert.AreEqual(0.75f, WalkedFrom(5f, 6f, 0.25f) / WalkedFrom(5f, 0f, 0f), 0.03f);
            Assert.AreEqual(WalkedFrom(20f, 0f, 0f), WalkedFrom(20f, 6f, 0.25f), 1e-4f);

            static float WalkedFrom(float away, float within, float slows)
            {
                using HeightField ground = TestGround.Plane(float2.zero);
                using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { EnemyStats.Plain }, 8);
                swarm.Aim(float2.zero);
                swarm.Add(0, new float2(away, 0f), 1f);
                for (int i = 0; i < 15; i++) swarm.Schedule(ground, float3.zero, 0f, 1f, RunBot.Dt, null, within, slows).Complete();
                float2 before = swarm.Positions[0];
                for (int i = 0; i < 15; i++) swarm.Schedule(ground, float3.zero, 0f, 1f, RunBot.Dt, null, within, slows).Complete();
                return math.distance(before, swarm.Positions[0]);
            }
        }

        [Test]
        public void AChargerDoesNotStopToGaze()
        {
            Assert.AreEqual(FastestCharge(0f), FastestCharge(0.5f), 1e-3f);

            static float FastestCharge(float slows)
            {
                var leek = new EnemyStats
                {
                    Trick = EnemyTrick.Charge, Speed = 3f, Health = 30f, Size = 1f, ChargeRange = 10f,
                    WindUpSeconds = 0.8f, ChargeSpeed = 14f, ChargeSeconds = 0.7f, RestSeconds = 1f
                };
                using HeightField ground = TestGround.Plane(float2.zero);
                using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { leek }, 8);
                swarm.Aim(float2.zero);
                swarm.Add(0, new float2(8f, 0f), 1f);
                float fastest = 0f;
                for (int i = 0; i < 60; i++)
                {
                    float2 before = swarm.Positions[0];
                    swarm.Schedule(ground, float3.zero, 0f, 1f, RunBot.Dt, null, 30f, slows).Complete();
                    fastest = math.max(fastest, math.distance(before, swarm.Positions[0]) / RunBot.Dt);
                }
                Assert.Greater(fastest, 10f);
                return fastest;
            }
        }

        [Test]
        public void NobodyGazesAtABunnyInATunnel()
        {
            using Run run = With(new BunnyAbility { GazeSlows = 0.2f, GazeWithin = 6f });
            Assert.IsFalse(run.IsGazedAt, "nobody is there");
            run.Swarm.Add(0, run.Radish.Position.xz + new float2(5f, 0f), 1000f);
            Assert.IsTrue(run.IsGazedAt);

            for (int i = 0; i < 60 && !run.IsUnder; i++) run.Step(new RunInput { Dig = true }, RunBot.Dt);
            Assert.IsTrue(run.IsUnder);
            run.Finish();
            Assert.IsFalse(run.IsGazedAt);

            using Run plain = With(default);
            plain.Swarm.Add(0, plain.Radish.Position.xz + new float2(5f, 0f), 1000f);
            Assert.IsFalse(plain.IsGazedAt);
        }

        [Test]
        public void G15_TheSameSeedGivesTheSameMapAndCardsToEveryBunny()
        {
            RunContent calm = Object.Instantiate(_content);
            calm.Tuning.SafeSeconds = 1000f;
            string[] seen = _content.Bunnies.Select(b => MapAndCards(b.Ability)).ToArray();
            TestContext.WriteLine(seen[0]);
            Assert.AreEqual(1, seen.Distinct().Count(), string.Join("\n", seen));

            string MapAndCards(BunnyAbility ability)
            {
                using Run run = With(ability, calm);
                var cards = new List<string> { run.Map.Fingerprint.ToString() };
                for (float t = 0f; t < 240f && cards.Count < 6; t += RunBot.Dt)
                {
                    if (run.Phase == RunPhase.Choosing)
                    {
                        cards.Add(string.Join("/", run.Offers.Select(o => $"{o.Kind} {o.Id} {o.NextLevel} {o.Treat}")));
                        run.Choose(0);
                    }
                    run.Step(default, RunBot.Dt);
                }
                Assert.AreEqual(6, cards.Count);
                return string.Join(" | ", cards);
            }
        }

        [Test]
        public void EveryBunnyIsGoodAtSomethingOfItsOwn()
        {
            foreach (BunnyData bunny in _content.Bunnies)
            {
                Assert.IsNotEmpty(bunny.Ability.Title, bunny.Title);
                Assert.IsNotEmpty(bunny.Ability.Blurb, bunny.Title);
                bool changes = !bunny.Ability.On(_content.Tuning).Equals(_content.Tuning) || bunny.Ability.HigherBinky > 0f || bunny.Ability.GazeSlows * bunny.Ability.GazeWithin > 0f;
                Assert.IsTrue(changes, $"{bunny.Title}'s ability does nothing");
            }
            CollectionAssert.AllItemsAreUnique(_content.Bunnies.Select(b => b.Ability.Title));
        }

        /// <summary>Two bunnies help a player who stays put, so they are the ones who might never lose.</summary>
        [Test]
        public void StandingStillLosesWithEveryBunny([Values(0, 1, 2, 3)] int bunny, [Values(1, 2, 3)] int seed, [Values(Assists.None, Assists.ExtraHearts | Assists.SlowerEnemies | Assists.AutoJump)] Assists help)
        {
            using var run = new Run(_content, (ulong)seed, Run.FullLength, help) { Ability = _content.Bunnies[bunny].Ability };
            for (float t = 0f; t < 900f && run.Phase != RunPhase.Over; t += RunBot.Dt)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(default, RunBot.Dt);
            }
            TestContext.WriteLine($"{_content.Bunnies[bunny].Title}, seed {seed}, help {help}: stood for {run.Clock:0} s");
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.AreEqual(0, run.Hearts);
        }

        [Test]
        public void G6_NoBunnyOutlastsTheStampede([Values(0, 1, 2, 3)] int bunny, [ValueSource(typeof(RunTests), nameof(RunTests.StrongBuilds))] string build)
        {
            using var run = new Run(_content, 7, 1f) { Ability = _content.Bunnies[bunny].Ability };
            Autopilot.FillLoadout(run.Loadout, _content, build.Split(", "));
            using var bot = new RunBot(run) { Rests = true, Twists = true };
            bot.PlayUntil(() =>
            {
                run.StayForStampede();
                return run.Phase == RunPhase.Over;
            }, 900f);
            TestContext.WriteLine($"{_content.Bunnies[bunny].Title}: {run.Clock:0} s into the Stampede");
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.Less(run.Clock, 421f);
        }
    }
}
