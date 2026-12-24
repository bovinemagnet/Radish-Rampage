using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    /// <summary>Plays the real content, so these fail when someone changes a number too far.</summary>
    public class RunTests
    {
        private RunContent _content;

        [OneTimeSetUp]
        public void Load()
        {
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
        }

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
            using var run = new Run(_content, (ulong)seed, Run.FullLength);
            using var bot = new RunBot(run) { UsesButtons = false };
            bot.PlayUntil(() => run.Defeats >= 14, 60f);

            Assert.GreaterOrEqual(run.Defeats, 14);
            Assert.Greater(run.Hearts, 0);
        }

        [Test]
        public void G2_NothingMovesWhileACardIsOpen()
        {
            using var run = new Run(_content, 4, Run.FullLength);
            using var bot = new RunBot(run);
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

        /// <summary>Builds meant to last: the free game's, then the full game's guards, its hardest hitters, its survivors and its cooks.</summary>
        internal static readonly string[] StrongBuilds =
        {
            "",
            "Bee Escort, Runaway Mower, Garden Gnome, Giant Seeds, Extra Helping, Second Breakfast, Alarm Clock",
            "Watering Can, Bee Escort, Garden Gnome, Giant Seeds, Extra Helping, Second Breakfast, Alarm Clock",
            "Runaway Mower, Wheelie Bin, Grumpy Cloud, Giant Seeds, Extra Helping, Alarm Clock, Second Breakfast",
            "Watering Can, Dandelion Puff, Runaway Mower, Giant Seeds, Extra Helping, Slippery Soap, Second Breakfast",
            "Watering Can, Bee Escort, Grumpy Cloud, Giant Seeds, Extra Helping, Snooze Button, Second Breakfast",
            // Four recipes at once, free and then not.
            "Watering Can, Acorn Sling, Dandelion Puff, Big Ears, Second Breakfast, Lucky Foot, Alarm Clock",
            "Muddy Paws, Bee Escort, Watering Can, Big Ears, Spring Boots, Angry Compost, Second Breakfast",
            // The carrots always have a slot, so only three of the full game's recipes fit at a time.
            "Garden Gnome, Runaway Mower, Wheelie Bin, Extra Helping, Slippery Soap, Giant Seeds, Big Ears",
            "Runaway Mower, Wheelie Bin, Grumpy Cloud, Slippery Soap, Giant Seeds, Snooze Button, Big Ears"
        };

        [Test]
        public void G6_TheStrongestBuildCannotOutlastTheStampede([Values(1, 7, 9)] int seed, [ValueSource(nameof(StrongBuilds))] string build)
        {
            OutlastTheStampede(seed, build, _content.Map);
        }

        [Test]
        public void G6_NorCanItOnTheMapsOfTheFullGame([ValueSource(typeof(MapTests), nameof(MapTests.FullGameTitles))] string map, [ValueSource(nameof(StrongBuilds))] string build) =>
            OutlastTheStampede(1, build, MapTests.Called(map));

        private void OutlastTheStampede(int seed, string build, MapData map)
        {
            // A one-second run puts the Stampede at the start, where 15:00 on the clock is 7 minutes in.
            using var run = new Run(_content, (ulong)seed, 1f, map: map);
            Autopilot.FillLoadout(run.Loadout, _content, build.Split(", "));

            using var bot = new RunBot(run);

            // Well past the limit, so the report says how long a run that is too strong really lasts.
            bot.PlayUntil(() =>
            {
                run.StayForStampede();
                return run.Phase == RunPhase.Over;
            }, 900f);

            TestContext.WriteLine($"seed {seed}: {run.Phase} {run.Clock:0} s into the Stampede, {run.Defeats} splats, with {GrazingTests.Describe(_content, run)}");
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
            CollectionAssert.Contains(ContentCheck.Problems(bigger), "Parsnip: grows on no map, so it would never be met");
            bigger.Map = Object.Instantiate(_content.Map);
            bigger.Map.Enemies = _content.Map.Enemies.Append(parsnip).ToArray();
            // The two things a new vegetable needs are its file and its noise.
            string[] problems = ContentCheck.Problems(bigger).ToArray();
            Assert.AreEqual(1, problems.Length, string.Join("\n", problems));
            StringAssert.StartsWith("Parsnip: has no sound", problems[0]);

            using var run = new Run(bigger, 1, Run.FullLength);
            int kind = bigger.Enemies.Length - 1, splats = 0;
            using var bot = new RunBot(run);
            bot.PlayUntil(() =>
            {
                foreach (Splat splat in run.Splats)
                    if (splat.Kind == kind) splats++;
                return splats > 0;
            }, 60f);
            Assert.Greater(splats, 0);
        }

        [Test]
        public void WhatTheFamilyAddedStaysInItsPlaceWhenTheContentIsBuiltAgain()
        {
            // Saved runs know a vegetable by its place in the list, so nothing may move.
            EnemyData[] ours = _content.Enemies;
            EnemyData parsnip = ScriptableObject.CreateInstance<EnemyData>();
            CollectionAssert.AreEqual(new[] { ours[0], parsnip, ours[1], ours[2] }, ContentBuilder.WithNew(new[] { ours[0], parsnip, ours[1] }, new[] { ours[0], ours[1], ours[2] }));
            CollectionAssert.AreEqual(ours, ContentBuilder.WithNew(null, ours));
        }

        [Test]
        public void NobodyCanHideOnTopOfARock([ValueSource(typeof(MapTests), nameof(MapTests.Titles))] string title)
        {
            using var map = new GardenMap(MapTests.Called(title).Lay(3));
            int perches = 0;
            for (float z = -63f; z <= 63f; z += 1f)
            {
                for (float x = -63f; x <= 63f; x += 1f)
                {
                    RabbitState radish = RabbitMotor.Spawn(map.Ground, new float2(x, z));
                    if (!map.TryFindWayOff(radish.Position, out _)) continue;
                    perches++;
                    for (int i = 0; i < 90; i++)
                    {
                        RabbitMotor.Step(ref radish, default, RabbitTuning.Default, map.Ground, 1f / 60f);
                        if (radish.Grounded && map.TryFindWayOff(radish.Position, out float2 off)) RabbitMotor.Tumble(ref radish, off - radish.Position.xz);
                    }
                    Assert.IsFalse(radish.Grounded && map.TryFindWayOff(radish.Position, out _), $"still perched after starting at {x}, {z}");
                }
            }
            Assert.Greater(perches, 50);
        }

        [Test]
        public void StandingStillLosesTheRun([ValueSource(typeof(MapTests), nameof(MapTests.Titles))] string title)
        {
            using var run = new Run(_content, 1, Run.FullLength, map: MapTests.Called(title));
            for (float t = 0f; t < 180f && run.Phase != RunPhase.Over; t += RunBot.Dt)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(default, RunBot.Dt);
            }
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.AreEqual(0, run.Hearts);
        }

        [Test]
        public void G7_ChestsGiveThingsAndOnlyOnce()
        {
            RunContent sleepy = Object.Instantiate(_content);
            sleepy.Enemies = System.Array.ConvertAll(_content.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in sleepy.Enemies) enemy.Stats.Speed = 0.1f;
            sleepy.Tuning.Hearts = 50;
            using var run = new Run(sleepy, 5, Run.FullLength);
            int opened = 0;
            using var bot = new RunBot(run);
            bot.PlayUntil(() =>
            {
                if ((run.Events & RunEvents.ChestOpened) != 0) opened++;
                return opened == 3;
            }, 200f);

            Assert.AreEqual(3, opened);
            Assert.AreEqual(3, Enumerable.Range(0, run.Map.Chests.Length).Count(run.IsChestOpen));
        }

        [Test]
        public void G7_AShrineSendsACrowdAndGivesACard()
        {
            RunContent calm = Object.Instantiate(_content);
            calm.Tuning.SafeSeconds = 1000f;
            calm.Tuning.ShrineRadius = 200f;
            using var run = new Run(calm, 5, Run.FullLength);
            int before = 0;
            while (run.Phase == RunPhase.Playing && run.Clock < 5f)
            {
                before = run.Swarm.Count;
                run.Step(default, RunBot.Dt);
            }

            Assert.AreEqual(RunPhase.Choosing, run.Phase);
            Assert.IsTrue(run.ShrineCards);
            Assert.Greater(run.Swarm.Count, before + 10);
            for (int i = 0; i < run.Map.Shrines.Length; i++) run.Choose(0);
            Assert.AreEqual(RunPhase.Playing, run.Phase);
        }

        [Test]
        public void LoafingHeals()
        {
            RunContent calm = Object.Instantiate(_content);
            calm.Tuning.SafeSeconds = 1000f;
            using var run = new Run(calm, 1, Run.FullLength);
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
        public void AHitEndsALoaf()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            for (float t = 0f; !run.IsLoafing; t += RunBot.Dt)
            {
                Assert.Less(t, 5f);
                run.Step(default, RunBot.Dt);
            }
            run.Swarm.Add(0, run.Radish.Position.xz + new float2(0.4f, 0f), 100f);
            for (float t = 0f; run.Hearts == run.MaxHearts; t += RunBot.Dt)
            {
                Assert.Less(t, 3f);
                Assert.IsTrue(run.IsLoafing);
                run.Step(default, RunBot.Dt);
            }
            Assert.IsFalse(run.IsLoafing);
        }

        [Test]
        public void ATwistFlingsWhoeverIsNear()
        {
            Assert.Greater(FurtherAwayAfterAJump(true), FurtherAwayAfterAJump(false) + 1f);

            float FurtherAwayAfterAJump(bool twist)
            {
                using var run = new Run(_content, 1, Run.FullLength);
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(2f, 0f), 100f);
                for (int i = 0; i < 24; i++) run.Step(new RunInput { ButtonHeld = i < 3 || twist && i >= 9 && i < 12 }, RunBot.Dt);
                return math.distance(run.Swarm.Positions[0], run.Radish.Position.xz);
            }
        }

        [Test]
        public void WhatAThumpSplatsDoesNotChargeTheNextOne()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            int crowd = _content.Tuning.ThumpDefeats + 5;
            for (int i = 0; i < crowd; i++)
            {
                math.sincos(i * math.PI2 / crowd, out float s, out float c);
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(c, s) * 5f, 1f);
            }

            run.Step(new RunInput { Thump = true }, RunBot.Dt);

            Assert.GreaterOrEqual(run.Defeats, _content.Tuning.ThumpDefeats);
            Assert.AreEqual(0f, run.ThumpCharge);
        }

        [Test]
        public void ThumpStunsTheCrowdThenRechargesFromDefeats()
        {
            using var run = new Run(_content, 2, Run.FullLength);
            Assert.AreEqual(1f, run.ThumpCharge);
            run.Step(new RunInput { Thump = true }, RunBot.Dt);
            Assert.IsTrue((run.Events & RunEvents.Thump) != 0);
            Assert.AreEqual(0f, run.ThumpCharge);

            run.Step(new RunInput { Thump = true }, RunBot.Dt);
            Assert.IsTrue((run.Events & RunEvents.Thump) == 0);

            using var bot = new RunBot(run) { UsesButtons = false };

            bot.PlayUntil(() => run.Defeats >= _content.Tuning.ThumpDefeats, 120f);
            Assert.AreEqual(1f, run.ThumpCharge, 1e-3f);
        }

        [Test]
        public void BeatingTheBossWinsAndTheRunCanGoOn()
        {
            RunContent easy = BossTests.Only(_content, _content.Map.Bosses[0].name);
            easy.Map.Bosses[0].Stats.Health = 60f;
            easy.Tuning.Hearts = 60;
            using var run = new Run(easy, 3, Run.FullLength);
            using var bot = new RunBot(run) { SeekGateAt = 0f };
            bot.PlayUntil(() => run.Phase == RunPhase.Won, 150f);

            Assert.AreEqual(RunPhase.Won, run.Phase);
            Assert.IsTrue(run.BossBeaten);
            run.StayForStampede();
            Assert.AreEqual(RunPhase.Playing, run.Phase);
        }

        [Test]
        public void WholeRunsEndBetweenOneAndFifteenMinutes([Values(1, 2, 3, 4, 5, 6)] int seed, [Values] BurrowTests.Has has)
        {
            using var run = new Run(_content, (ulong)seed, Run.FullLength, Assists.None, BurrowTests.Items(_content, has));
            PlayToTheEnd(run, $"seed {seed}, {has}");
        }

        [Test]
        public void SoDoRunsOnTheMapsOfTheFullGame([ValueSource(typeof(MapTests), nameof(MapTests.FullGameTitles))] string map, [Values(1, 2, 3)] int seed)
        {
            using var run = new Run(_content, (ulong)seed, Run.FullLength, Assists.None, Burrow.EveryItem(_content), MapTests.Called(map));
            PlayToTheEnd(run, $"{map}, seed {seed}");
        }

        /// <summary>Whether it is fun is for the children to say. This only catches runs that are broken.</summary>
        private void PlayToTheEnd(Run run, string about)
        {
            using var bot = new RunBot(run) { SeekGateAt = 300f };
            string line = "";
            float woke = 0f;
            for (int minute = 1; minute <= 15 && run.Phase != RunPhase.Over; minute++)
            {
                int until = minute * 60;
                bot.PlayUntil(() =>
                {
                    if ((run.Events & RunEvents.BossWoke) != 0) woke = run.Clock;
                    return run.Clock >= until || run.Phase == RunPhase.Over || run.Phase == RunPhase.Won;
                }, 200f);
                if (run.Phase == RunPhase.Won)
                {
                    line += $" [boss beaten {run.Clock:0}s, {run.Clock - woke:0}s after waking, by {string.Join("/", run.Loadout.Weapons.Select((w, i) => $"{_content.Weapons[w.Id].Title}={run.BossDamageBy(i):0}"))}]";
                    run.StayForStampede();
                }
                line += $" | {run.Clock:0}s L{run.Experience.Level} h{run.Hearts}/{run.MaxHearts} n{run.Swarm.Count} k{run.Defeats}";
            }
            TestContext.WriteLine($"{about}: {run.Clover} Clover{line} | hurt by {bot.Hurts} | damage {string.Join("/", run.Loadout.Weapons.Select((w, i) => $"{_content.Weapons[w.Id].Title}={run.DamageBy(i):0}"))}");
            Assert.Greater(run.Clock, 60f);
            Assert.AreEqual(RunPhase.Over, run.Phase, "G6: no build lasts past 15 minutes");
        }
    }
}
