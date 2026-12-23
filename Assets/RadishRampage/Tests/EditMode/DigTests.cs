using System.Collections.Generic;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    public sealed class DigTests
    {
        private static readonly RunInput Dig = new RunInput { Dig = true };

        private RunContent _content;

        [SetUp]
        public void Load() => _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        [Test]
        public void ATapOfThePawStampsAndAHoldDigs()
        {
            var paw = new PawButton();
            Assert.AreEqual((false, false), paw.Read(true, true, 0.1f), "not known yet");
            Assert.AreEqual((true, false), paw.Read(false, true, 0.1f), "let go early: a stamp");
            Assert.AreEqual((false, false), paw.Read(false, true, 0.1f), "only one");

            paw.Read(true, true, 0.1f);
            paw.Read(true, true, 0.2f);
            Assert.AreEqual((false, true), paw.Read(true, true, 0.2f), "held: a dig");
            Assert.AreEqual((false, true), paw.Read(true, true, 5f), "for as long as it is held");
            Assert.AreEqual((false, false), paw.Read(false, true, 0.1f), "and letting go of a dig is not a stamp");
        }

        [Test]
        public void InTheAirThereIsNothingToDigSoThePawStampsAtOnce()
        {
            var paw = new PawButton();
            Assert.AreEqual((true, false), paw.Read(true, false, 0.02f));
            Assert.AreEqual((false, false), paw.Read(true, true, 1f), "still holding after she lands does nothing more");
            Assert.AreEqual((false, false), paw.Read(false, true, 0.02f));
        }

        [Test]
        public void G16_ATunnelGetsHerOutOfACrowdUnhurt([Values(1, 2, 3, 4)] int seed)
        {
            using var run = new Run(_content, (ulong)seed, Run.FullLength);
            Surround(run, 60, 4f);
            int hearts = run.Hearts;
            float2 hole = run.Radish.Position.xz;

            StepUntilUnder(run);
            Assert.AreEqual(0f, math.distance(hole, run.Hole), 0.5f);
            for (int i = 0; i < 150 && run.IsUnder; i++)
            {
                Assert.AreEqual(RunEvents.None, run.Events & RunEvents.Hurt);
                run.Step(Dig, RunBot.Dt);
            }

            Assert.AreEqual(RunEvents.PoppedUp, run.Events & RunEvents.PoppedUp);
            Assert.AreEqual(hearts, run.Hearts);
            float2 end = run.Radish.Position.xz;
            Assert.Greater(math.distance(end, hole), 10f, "a good way off");
            int near = 0;
            for (int i = 0; i < run.Swarm.Count; i++)
                if (math.distance(run.Swarm.Positions[i], end) < 5f) near++;
            Assert.Less(near, 6, "they are still looking down the hole");
        }

        [Test]
        public void SheComesUpWhenThePawIsLetGo()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            StepUntilUnder(run);
            for (int i = 0; i < 10; i++) run.Step(Dig, RunBot.Dt);
            Assert.IsTrue(run.IsUnder);
            run.Step(default, RunBot.Dt);
            Assert.IsFalse(run.IsUnder);
            Assert.IsFalse(run.Radish.Grounded, "with a hop");
        }

        [Test]
        public void ADigIsPaidForWithAThumpAndEarnsNothingOnTheWay()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            // Bees go along with her, so there is something to splat them.
            Autopilot.FillLoadout(run.Loadout, _content, new[] { "Bee Escort" });
            Assert.AreEqual(1f, run.ThumpCharge);
            StepUntilUnder(run);
            Assert.AreEqual(0f, run.ThumpCharge);

            int defeats = run.Defeats;
            for (int i = 0; i < 150 && run.IsUnder; i++)
            {
                for (int pea = 0; pea < 8 && run.Swarm.Count < 200; pea++)
                {
                    math.sincos(pea * math.PI / 4f, out float s, out float c);
                    run.Swarm.Add(0, run.Radish.Position.xz + new float2(c, s) * 3f, 0.001f);
                }
                Assert.AreEqual(0f, run.ThumpCharge, "nothing splatted meanwhile pays for the next one");
                run.Step(Dig, RunBot.Dt);
            }
            Assert.Greater(run.Defeats, defeats, "or this shows nothing");
        }

        [Test]
        public void OnePressIsOneTunnel()
        {
            RunContent quick = Object.Instantiate(_content);
            quick.Tuning.ThumpDefeats = 1;
            quick.Tuning.Hearts = 1000;
            using var run = new Run(quick, 1, Run.FullLength);
            StepUntilUnder(run);
            PlayUntil(run, Dig, () => !run.IsUnder, 5f);
            PlayUntil(run, Dig, () => run.ThumpCharge >= 1f && run.Radish.Grounded, 60f);
            for (int i = 0; i < 60; i++)
            {
                Play(run, Dig);
                Assert.AreEqual(0f, run.DigDepth, "still the same press");
            }
            Play(run, default);
            StepUntilUnder(run);
        }

        [Test]
        public void ThereIsNoSecondDigUntilItIsEarned()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            StepUntilUnder(run);
            PlayUntil(run, Dig, () => !run.IsUnder, 5f);
            run.Step(default, RunBot.Dt);
            for (int i = 0; i < 90 && run.Defeats < 5; i++)
            {
                run.Step(Dig, RunBot.Dt);
                Assert.AreEqual(0f, run.DigDepth);
            }
        }

        [Test]
        public void LettingGoBeforeSheIsUnderCostsNothing()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            run.Step(Dig, RunBot.Dt);
            Assert.Greater(run.DigDepth, 0f);
            run.Step(default, RunBot.Dt);
            Assert.AreEqual(0f, run.DigDepth);
            Assert.AreEqual(1f, run.ThumpCharge);
        }

        [Test]
        public void UndergroundSheNeitherFightsNorRestsNorGrazes()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            Surround(run, 20, 8f);
            StepUntilUnder(run);
            int droppings = run.DroppingsMade;
            for (int i = 0; i < 150 && run.IsUnder; i++)
            {
                Assert.IsFalse(run.HasFired(0));
                Assert.IsFalse(run.IsLoafing || run.IsGrazing);
                run.Step(Dig, RunBot.Dt);
            }
            Assert.AreEqual(droppings, run.DroppingsMade);
        }

        [Test]
        public void ATunnelNeverEndsSomewhereSheMayNotBe([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            // Hard to flop and quick to dig again, so one run tries many tunnels.
            RunContent sturdy = Object.Instantiate(_content);
            sturdy.Tuning.Hearts = 10000;
            sturdy.Tuning.ThumpDefeats = 1;
            using var run = new Run(sturdy, (ulong)seed, Run.FullLength);
            int digs = 0;
            for (int turn = 0; turn < 60; turn++)
            {
                math.sincos(turn * 2.4f, out float s, out float c);
                var there = new RunInput { Move = new float2(c, s), Dig = true };
                for (int i = 0; i < 120; i++)
                {
                    if (run.Phase == RunPhase.Choosing) run.Choose(0);
                    run.Step(there, RunBot.Dt);
                    if ((run.Events & RunEvents.Dug) != 0) digs++;
                    if (run.IsUnder) Assert.AreEqual(run.Map.Ground.Height(run.Radish.Position.xz), run.Radish.Position.y, 1e-3f);
                }
                for (int i = 0; i < 45; i++)
                {
                    if (run.Phase == RunPhase.Choosing) run.Choose(0);
                    run.Step(default, RunBot.Dt);
                }
                Assert.IsFalse(run.Radish.Grounded && run.Map.TryFindWayOff(run.Radish.Position, out _), $"turn {turn}: came up at {run.Radish.Position}");
            }
            Assert.Greater(digs, 20);
        }

        [Test]
        public void ARunPutAwayMidTunnelCarriesOnAboveGround()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            StepUntilUnder(run);
            for (int i = 0; i < 20; i++) run.Step(Dig, RunBot.Dt);
            using Run again = Run.Load(_content, run.Save());
            Assert.IsFalse(again.IsUnder);
            Assert.AreEqual(0f, again.ThumpCharge);
            Assert.AreEqual(0f, math.distance(run.Radish.Position.xz, again.Radish.Position.xz), 1e-3f);
        }

        [Test]
        public void ACaveInHoldsWhoeverIsOnTop()
        {
            Assert.Less(Wander(TunnelEnd.CavesIn), Wander(TunnelEnd.FillsIn) * 0.35f);

            // How far those at the hole get in the second after she comes up.
            float Wander(TunnelEnd after)
            {
                using var run = new Run(_content, 1, Run.FullLength) { Tunnels = Rules(after) };
                Surround(run, 30, 5f);
                StepUntilUnder(run);
                PlayUntil(run, Dig, () => !run.IsUnder, 5f);
                bool fell = false;
                for (int i = 0; i < 15; i++)
                {
                    Play(run, default);
                    fell |= (run.Events & RunEvents.CavedIn) != 0;
                }
                Assert.AreEqual(after == TunnelEnd.CavesIn, fell);

                float2[] from = run.Swarm.Positions.ToArray();
                for (int i = 0; i < 30; i++) Play(run, default);
                float sum = 0f;
                int near = 0;
                for (int i = 0; i < 30; i++)
                {
                    if (math.distance(from[i], run.Hole) > 2f) continue;
                    near++;
                    sum += math.distance(from[i], run.Swarm.Positions[i]);
                }
                Assert.Greater(near, 5, "or this shows nothing");
                return sum / near;
            }
        }

        [Test]
        public void ALimitIsCountedAndSurvivesASave()
        {
            RunContent quick = Object.Instantiate(_content);
            quick.Tuning.ThumpDefeats = 1;
            quick.Tuning.Hearts = 1000;
            TunnelRules two = Rules(TunnelEnd.FillsIn, 2);
            using var run = new Run(quick, 1, Run.FullLength) { Tunnels = two };
            DigOne(run);
            Assert.AreEqual(1, run.TunnelsLeft);

            using Run again = Run.Load(quick, run.Save());
            again.Tunnels = two;
            Assert.AreEqual(1, again.TunnelsLeft);
            DigOne(again);
            Assert.AreEqual(0, again.TunnelsLeft);
            PlayUntil(again, default, () => again.ThumpCharge >= 1f && again.Radish.Grounded, 60f);
            Assert.IsFalse(again.CanDig);
            for (int i = 0; i < 30; i++)
            {
                Play(again, Dig);
                Assert.AreEqual(0f, again.DigDepth);
            }
            again.Tunnels = Rules(TunnelEnd.FillsIn);
            Assert.IsTrue(again.CanDig, "a change counts at once");

            void DigOne(Run digging)
            {
                PlayUntil(digging, default, () => digging.CanDig && digging.ThumpCharge >= 1f, 60f);
                StepUntilUnder(digging);
                PlayUntil(digging, Dig, () => !digging.IsUnder, 5f);
            }
        }

        [Test]
        public void ARunSavedBeforeTunnelsWereCountedStillLoads()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            // The boss came later still: the length of his name, its letters, and whether it is the full game.
            byte[] now = run.Save(), before = new byte[now.Length - sizeof(int) - 1 - run.BossKind.name.Length - sizeof(bool)];
            System.Array.Copy(now, before, before.Length);
            using Run again = Run.Load(_content, before);
            Assert.AreEqual(0, again.TunnelsDug);
        }

        [Test]
        public void ALongerTunnelGoesFurther()
        {
            Assert.Greater(Reach(150), Reach(50) + 12f);

            float Reach(int percent)
            {
                using var run = new Run(_content, 1, Run.FullLength) { Tunnels = new TunnelRules { MostInARun = TunnelRules.NoLimit, LengthPercent = percent } };
                StepUntilUnder(run);
                float2 last = run.Hole;
                float far = 0f;
                for (int i = 0; i < 150 && run.IsUnder; i++)
                {
                    run.Step(Dig, RunBot.Dt);
                    far += math.distance(last, run.Radish.Position.xz);
                    last = run.Radish.Position.xz;
                }
                return far;
            }
        }

        private static TunnelRules Rules(TunnelEnd after, int most = TunnelRules.NoLimit) => new TunnelRules { After = after, MostInARun = most, LengthPercent = 100 };

        [Test]
        public void G16_DiggingAllRunStillLoses([Values(1, 7, 9)] int seed, [ValueSource(typeof(RunTests), nameof(RunTests.StrongBuilds))] string build, [Values(false, true)] bool everythingUp)
        {
            // A one-second run puts the Stampede at the start, where 15:00 on the clock is 7 minutes in.
            // Everything up is every setting turned the player's way, help included.
            using var run = new Run(_content, (ulong)seed, 1f, everythingUp ? Assists.ExtraHearts | Assists.SlowerEnemies | Assists.AutoJump : Assists.None);
            if (everythingUp) run.Tunnels = new TunnelRules { After = TunnelEnd.CavesIn, MostInARun = TunnelRules.NoLimit, LengthPercent = 150 };
            Autopilot.FillLoadout(run.Loadout, _content, build.Split(", "));
            using var bot = new RunBot(run) { Digs = true };
            int digs = 0;
            bot.PlayUntil(() =>
            {
                if ((run.Events & RunEvents.Dug) != 0) digs++;
                run.StayForStampede();
                return run.Phase == RunPhase.Over;
            }, 900f);
            TestContext.WriteLine($"seed {seed}: {run.Phase} {run.Clock:0} s into the Stampede, {digs} digs{(everythingUp ? ", long ones that cave in, with all the help" : "")}, {build}");
            Assert.Greater(digs, 0);
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.Less(run.Clock, 421f);
        }

        [Test]
        public void G16_ThePawAndNothingElseStillLoses([Values(BurrowTests.Has.FreeGame, BurrowTests.Has.FullGame)] BurrowTests.Has has, [Values(false, true)] bool letsGo)
        {
            const int seeds = 15;
            List<float> lasted = PawOnly(seeds, has, run => !letsGo || run.DigDepth > 0f || run.ThumpCharge >= 1f);
            Assert.Less(lasted[seeds / 2], Run.FullLength, "seconds: the middle run never sees the Stampede");
            Assert.Less(lasted[seeds - 1], 900f, "seconds, for the luckiest run");
        }

        /// <summary>How long Radish lasts on each seed when all she ever does is dig, shortest first.</summary>
        private List<float> PawOnly(int seeds, BurrowTests.Has has, System.Func<Run, bool> dig)
        {
            var lasted = new List<float>();
            for (int seed = 1; seed <= seeds; seed++)
            {
                using var run = new Run(_content, (ulong)seed, Run.FullLength, Assists.None, BurrowTests.Items(_content, has));
                for (int step = 0; run.Phase != RunPhase.Over && step < 900f / RunBot.Dt; step++) Play(run, new RunInput { Dig = dig(run) });
                lasted.Add(run.Clock);
            }
            lasted.Sort();
            TestContext.WriteLine($"paw only, for {string.Join(", ", lasted.ConvertAll(seconds => seconds.ToString("0")))} s");
            return lasted;
        }

        /// <summary>One step, with nothing left waiting for a player: a run with cards open never moves.</summary>
        private static void Play(Run run, RunInput input)
        {
            if (run.Phase == RunPhase.Choosing) run.Choose(0);
            if (run.Phase == RunPhase.Won) run.StayForStampede();
            run.Step(input, RunBot.Dt);
        }

        private static void PlayUntil(Run run, RunInput input, System.Func<bool> done, float seconds)
        {
            for (float left = seconds; left > 0f && !done(); left -= RunBot.Dt) Play(run, input);
            Assert.IsTrue(done(), $"still waiting after {seconds} s, at {run.Clock:0} s, {run.Phase}");
        }

        private static void Surround(Run run, int crowd, float distance)
        {
            for (int i = 0; i < crowd; i++)
            {
                math.sincos(i * math.PI2 / crowd, out float s, out float c);
                run.Swarm.Add(0, run.Radish.Position.xz + new float2(c, s) * distance, 1000f);
            }
        }

        private static void StepUntilUnder(Run run)
        {
            for (int i = 0; i < 60 && !run.IsUnder; i++) run.Step(Dig, RunBot.Dt);
            Assert.IsTrue(run.IsUnder, "she should be under by now");
            Assert.AreEqual(RunEvents.Dug, run.Events & RunEvents.Dug);
        }
    }
}
