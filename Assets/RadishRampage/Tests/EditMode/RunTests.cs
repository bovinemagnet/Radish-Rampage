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
    /// <summary>Plays the real content, so these fail when someone changes a number too far.</summary>
    public class RunTests
    {
        private HeightField _ground;
        private RunContent _content;

        [OneTimeSetUp]
        public void Load()
        {
            _ground = GreyHill.Build(Allocator.Persistent);
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
        }

        [OneTimeTearDown]
        public void Unload() => _ground.Dispose();

        [Test]
        public void TheShippedContentHasNoProblems() => CollectionAssert.IsEmpty(ContentCheck.Problems(_content));

        [Test]
        public void ContentCheckNamesWhatIsMissing()
        {
            RunContent broken = Object.Instantiate(_content);
            broken.Enemies = _content.Enemies.Select(Object.Instantiate).ToArray();
            broken.Enemies[0].Mesh = null;
            broken.Enemies[0].Stats.Health = 0f;

            Assert.AreEqual(2, ContentCheck.Problems(broken).Count);
        }

        [Test]
        public void G1_AStickOnlyPlayerClearsTheFirstWave([Values(1, 2, 3)] int seed)
        {
            using var run = new Run(_content, _ground, (ulong)seed, Run.FullLength);
            new RunBot(run, _ground) { UsesButtons = false }.PlayUntil(() => run.Defeats >= 14, 60f);

            Assert.GreaterOrEqual(run.Defeats, 14);
            Assert.Greater(run.Hearts, 0);
        }

        [Test]
        public void G2_NothingMovesWhileACardIsOpen()
        {
            using var run = new Run(_content, _ground, 4, Run.FullLength);
            var bot = new RunBot(run, _ground);
            // Long enough that retuning the numbers cannot break this.
            bot.PlayUntil(() => run.Phase == RunPhase.Choosing, 300f);
            Assert.AreEqual(RunPhase.Choosing, run.Phase);
            Assert.AreEqual(LevelUps.Choices, run.Offers.Length);

            float2[] before = run.Swarm.Positions.ToArray();
            float clock = run.Clock;
            float3 radish = run.Radish.Position;
            for (int i = 0; i < 60; i++) run.Step(new RunInput { Move = new float2(1f, 0f), ButtonHeld = i % 2 == 0 }, RunBot.Dt);

            CollectionAssert.AreEqual(before, run.Swarm.Positions.ToArray());
            Assert.AreEqual(clock, run.Clock);
            Assert.AreEqual(radish, run.Radish.Position);

            run.Choose(0);
            Assert.AreEqual(RunPhase.Playing, run.Phase);
        }

        [Test]
        public void G5_TheGateCanBeReachedOnAThousandSeeds()
        {
            using var flow = new FlowField(_ground, SwarmTuning.Default.MaxClimb, Allocator.Persistent);
            flow.Aim(GreyHill.Start).Execute();
            for (ulong seed = 0; seed < 1000; seed += 1)
            {
                using var run = new Run(_content, _ground, seed, Run.FullLength);
                int cell = flow.CellAt(run.Gate);
                Assert.IsTrue(!flow.IsBlocked(cell) && flow.IsReachable(cell), $"seed {seed}");
                Assert.Greater(math.distance(run.Gate, GreyHill.Start), 40f);
            }
        }

        [Test]
        public void G6_TheStrongestBuildCannotOutlastTheStampede([Values(1, 2, 3)] int seed)
        {
            // A one-second run puts the Stampede at the start, where 15:00 on the clock is 7 minutes in.
            using var run = new Run(_content, _ground, (ulong)seed, 1f);
            Autopilot.FillLoadout(run.Loadout, _content);

            new RunBot(run, _ground).PlayUntil(() => run.Phase == RunPhase.Over, 430f);

            TestContext.WriteLine($"seed {seed}: flopped {run.Clock:0} s into the Stampede, {run.Defeats} splats");
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.Less(run.Clock, 421f);
        }

        [Test]
        public void ANewEnemyWithAKnownTrickNeedsOnlyAFile()
        {
            RunContent bigger = Object.Instantiate(_content);
            EnemyData leek = _content.Enemies.First(e => e.Stats.Trick == EnemyTrick.Charge);
            EnemyData parsnip = Object.Instantiate(leek);
            parsnip.name = parsnip.Title = "Parsnip";
            parsnip.FirstSeen = 0f;
            parsnip.Weight = 10;
            bigger.Enemies = _content.Enemies.Append(parsnip).ToArray();
            CollectionAssert.IsEmpty(ContentCheck.Problems(bigger));

            using var run = new Run(bigger, _ground, 1, Run.FullLength);
            int kind = bigger.Enemies.Length - 1, splats = 0;
            new RunBot(run, _ground).PlayUntil(() =>
            {
                foreach (Splat splat in run.Splats)
                    if (splat.Kind == kind) splats++;
                return splats > 0;
            }, 60f);
            Assert.Greater(splats, 0);
        }

        [Test]
        public void StandingStillLosesTheRun()
        {
            using var run = new Run(_content, _ground, 1, Run.FullLength);
            for (float t = 0f; t < 180f && run.Phase != RunPhase.Over; t += RunBot.Dt)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(default, RunBot.Dt);
            }
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.AreEqual(0, run.Hearts);
        }

        [Test]
        public void LoafingHeals()
        {
            RunContent calm = Object.Instantiate(_content);
            calm.Tuning.SafeSeconds = 1000f;
            using var run = new Run(calm, _ground, 1, Run.FullLength);
            bool hurt = false, healed = false;
            for (float t = 0f; t < 60f && !healed; t += RunBot.Dt)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(default, RunBot.Dt);
                hurt |= run.Hearts < run.MaxHearts;
                healed = hurt && run.Hearts == run.MaxHearts;
            }
            Assert.IsTrue(hurt);
            Assert.IsTrue(healed);
        }

        [Test]
        public void ThumpStunsTheCrowdThenRechargesFromDefeats()
        {
            using var run = new Run(_content, _ground, 2, Run.FullLength);
            Assert.AreEqual(1f, run.ThumpCharge);
            run.Step(new RunInput { Thump = true }, RunBot.Dt);
            Assert.IsTrue((run.Events & RunEvents.Thump) != 0);
            Assert.AreEqual(0f, run.ThumpCharge);

            run.Step(new RunInput { Thump = true }, RunBot.Dt);
            Assert.IsTrue((run.Events & RunEvents.Thump) == 0);

            new RunBot(run, _ground) { UsesButtons = false }.PlayUntil(() => run.Defeats >= _content.Tuning.ThumpDefeats, 120f);
            Assert.AreEqual(1f, run.ThumpCharge, 1e-3f);
        }

        [Test]
        public void BeatingTheBossWinsAndTheRunCanGoOn()
        {
            RunContent easy = Object.Instantiate(_content);
            easy.Boss = Object.Instantiate(_content.Boss);
            easy.Boss.Stats.Health = 60f;
            easy.Tuning.Hearts = 60;
            using var run = new Run(easy, _ground, 3, Run.FullLength);
            new RunBot(run, _ground) { SeekGateAt = 0f }.PlayUntil(() => run.Phase == RunPhase.Won, 150f);

            Assert.AreEqual(RunPhase.Won, run.Phase);
            Assert.IsTrue(run.BossBeaten);
            run.StayForStampede();
            Assert.AreEqual(RunPhase.Playing, run.Phase);
        }

        [Test]
        public void WholeRunsEndBetweenOneAndFifteenMinutes([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            // Whether it is fun is for the children to say. This only catches runs that are broken.
            using var run = new Run(_content, _ground, (ulong)seed, Run.FullLength);
            var bot = new RunBot(run, _ground) { SeekGateAt = 300f };
            string line = "";
            for (int minute = 1; minute <= 15 && run.Phase != RunPhase.Over; minute++)
            {
                int until = minute * 60;
                bot.PlayUntil(() => run.Clock >= until || run.Phase == RunPhase.Over || run.Phase == RunPhase.Won, 200f);
                if (run.Phase == RunPhase.Won)
                {
                    line += $" [boss beaten {run.Clock:0}s]";
                    run.StayForStampede();
                }
                line += $" | {run.Clock:0}s L{run.Experience.Level} h{run.Hearts}/{run.MaxHearts} n{run.Swarm.Count} k{run.Defeats}";
            }
            TestContext.WriteLine($"seed {seed}:{line} | hurt by {bot.Hurts} | damage {string.Join("/", run.Loadout.Weapons.Select((w, i) => $"{_content.Weapons[w.Id].Title}={run.DamageBy(i):0}"))}");
            Assert.Greater(run.Clock, 60f);
            Assert.AreEqual(RunPhase.Over, run.Phase, "G6: no build lasts past 15 minutes");
        }
    }
}
