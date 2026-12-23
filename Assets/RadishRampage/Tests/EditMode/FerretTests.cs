using System;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    public class FerretTests
    {
        private const string Name = "The Ferret";
        private const float Dt = RunBot.Dt;

        private RunContent _alone;

        /// <summary>Nobody else can move, nobody can win, and there is nowhere to hide behind.</summary>
        [SetUp]
        public void SetUp()
        {
            RunContent content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            _alone = BossTests.Only(content, Name);
            _alone.Enemies = Array.ConvertAll(content.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in _alone.Enemies) enemy.Stats.Speed = 0.01f;
            _alone.Map.Bosses[0].Stats.Health = 1e6f;
            _alone.Tuning.Hearts = 1000;
        }

        [Test]
        public void HeFollowsHerUnderTheGroundThenStopsBeforeHeComesUp()
        {
            using var ground = new HeightField(129, 1f, Allocator.Persistent);
            var ferret = new Boss(_alone.Map.Bosses[0].Stats, new float2(0f, 9f), 100f, 100f);
            while (!ferret.IsUnder) ferret.Step(ground, float2.zero, 0f, 1f, Dt);
            Assert.AreEqual(BossTrick.Burrow, ferret.Move.Trick);

            // She is running off to one side the whole time.
            float2 radish = float2.zero;
            while (!ferret.IsSurfacing)
            {
                radish.x += 7f * Dt;
                Assert.IsFalse(ferret.Step(ground, radish, 0f, 1f, Dt), "he cannot touch her from down there");
            }
            Assert.Less(math.distance(ferret.Position, radish), 2f, "right underneath her");

            float2 spot = ferret.Position;
            float warned = 0f;
            bool hurt = false;
            while (ferret.IsUnder)
            {
                Assert.AreEqual(0f, math.distance(spot, ferret.Position), 1e-4f);
                hurt = ferret.Step(ground, spot, 0f, 1f, Dt);
                warned += Dt;
            }
            Assert.GreaterOrEqual(warned, 0.55f);
            Assert.IsTrue(hurt, "she stayed where the circle was");
            Assert.Greater(ferret.RingRadius, 0f);
            Assert.AreEqual(0f, math.distance(spot, ferret.RingCentre), 1e-4f);
        }

        [Test]
        public void NothingReachesHimWhileHeIsUnder()
        {
            using var ground = new HeightField(129, 1f, Allocator.Persistent);
            using var counts = new NativeArray<int>(1, Allocator.Persistent);
            var damage = new float[Swarm.Sources];
            var ferret = new Boss(_alone.Map.Bosses[0].Stats, new float2(0f, 9f), 100f, 100f);
            int serial = 0;
            void Hit()
            {
                using var hits = new NativeArray<HitCircle>(1, Allocator.Persistent) { [0] = new HitCircle { Centre = ferret.Position, Radius = 1f, Damage = 5f, Serial = ++serial } };
                ferret.TakeHits(hits, counts, damage);
            }

            Hit();
            Assert.AreEqual(95f, ferret.Health);
            while (!ferret.IsUnder) ferret.Step(ground, float2.zero, 0f, 1f, Dt);
            Hit();
            Assert.AreEqual(95f, ferret.Health);
            while (ferret.IsUnder) ferret.Step(ground, float2.zero, 0f, 1f, Dt);
            Hit();
            Assert.AreEqual(90f, ferret.Health);
        }

        [Test]
        public void ATunnelDoesNotHideHerFromHim()
        {
            using Run run = Met();
            StepUntil(run, () => run.Boss.IsUnder && run.Boss.MoodLeft > 2f && run.ThumpCharge >= 1f);
            float2 away = math.normalizesafe(run.Radish.Position.xz - run.Boss.Position, new float2(1f, 0f));
            while (!run.Boss.IsSurfacing) Step(run, new RunInput { Move = away, Dig = true });
            Assert.IsTrue(run.IsUnder);
            Assert.Greater(math.distance(run.Radish.Position.xz, run.Hole), 5f, "or this proves nothing");
            Assert.Less(math.distance(run.Boss.Position, run.Radish.Position.xz), math.distance(run.Boss.Position, run.Hole));
        }

        [Test]
        public void ComingUpUnderHerTunnelSendsHerUpToo()
        {
            // She digs in and goes nowhere, so the circle is all round her.
            _alone.Tuning.DigSpeed = 0.01f;
            using Run run = Met();
            StepUntil(run, () => run.Boss.IsUnder && run.Boss.MoodLeft < 1.6f && run.Boss.MoodLeft > 1.2f && run.ThumpCharge >= 1f);
            while (run.Boss.IsUnder) Step(run, new RunInput { Dig = true });
            Assert.AreNotEqual(RunEvents.None, run.Events & RunEvents.PoppedUp);
            Assert.IsFalse(run.IsUnder);
            bool hurt = (run.Events & RunEvents.Hurt) != 0;
            for (int i = 0; i < 4; i++)
            {
                Step(run, default);
                hurt |= (run.Events & RunEvents.Hurt) != 0;
            }
            Assert.IsTrue(hurt);
        }

        /// <summary>Digging at every chance and otherwise standing still must not be a way to sit him out.</summary>
        [Test]
        public void DiggingAtEveryChanceIsNoHidingPlace()
        {
            int Hurts(bool digs)
            {
                using Run run = Met();
                int hurts = 0;
                for (float t = 0f; t < 120f; t += Dt)
                {
                    Step(run, new RunInput { Dig = digs && (run.ThumpCharge >= 1f || run.DigDepth > 0f), Move = new float2(math.sin(t), math.cos(t)) * (run.IsUnder ? 1f : 0f) });
                    if ((run.Events & RunEvents.Hurt) != 0) hurts++;
                }
                return hurts;
            }

            int digging = Hurts(true), still = Hurts(false);
            TestContext.WriteLine($"in two minutes with him: hit {digging} times when digging at every chance, {still} when doing nothing");
            Assert.Greater(digging, still / 4);
        }

        private Run Met()
        {
            var run = new Run(_alone, 1, Run.FullLength);
            using var bot = new RunBot(run) { SeekGateAt = 0f };
            bot.PlayUntil(() => run.GateOpen, 60f);
            Assert.IsTrue(run.GateOpen);
            return run;
        }

        private static void StepUntil(Run run, Func<bool> ready)
        {
            for (int i = 0; i < 3000 && !ready(); i++) Step(run, default);
            Assert.IsTrue(ready());
        }

        private static void Step(Run run, in RunInput input)
        {
            if (run.Phase == RunPhase.Choosing) run.Choose(0);
            run.Step(input, Dt);
        }
    }
}
