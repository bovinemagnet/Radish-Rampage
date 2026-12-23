using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class PatchTests
    {
        private RunContent _quiet;

        [SetUp]
        public void SetUp()
        {
            _quiet = Object.Instantiate(AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath));
            _quiet.Enemies = System.Array.ConvertAll(_quiet.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in _quiet.Enemies) enemy.Stats.Speed = 0.01f;
        }

        private int Kind(string title) => System.Array.FindIndex(_quiet.Enemies, enemy => enemy.Title == title);

        private static void Step(Run run, in RunInput input)
        {
            if (run.Phase == RunPhase.Choosing) run.Choose(0);
            run.Step(input, RunBot.Dt);
        }

        [Test]
        public void ASplattedOnionLeavesACloudThatSlowsRadishAndThenBlowsAway()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            float usual = run.RabbitTuning.WalkSpeed;
            run.Swarm.Add(Kind("Onion"), run.Radish.Position.xz + new float2(0f, 4f), 0.01f);
            for (int i = 0; i < 300 && run.Patches.Count == 0; i++) Step(run, default);
            Assert.AreEqual(1, run.Patches.Count);
            Assert.IsFalse(run.IsSlowed, "it is over there, and she is over here");

            float2 cloud = run.Patches[0].Place;
            float slowest = usual;
            int sniffs = 0;
            for (int i = 0; i < 300 && run.Patches.Count > 0; i++)
            {
                float2 there = cloud - run.Radish.Position.xz;
                Step(run, new RunInput { Move = math.length(there) > 0.3f ? math.normalize(there) : float2.zero });
                if ((run.Events & RunEvents.Sniff) != 0) sniffs++;
                if (run.IsSlowed && run.Radish.Grounded) slowest = math.min(slowest, run.RabbitTuning.WalkSpeed);
            }
            Assert.Less(slowest, usual * 0.7f);
            Assert.Greater(slowest, usual * 0.3f, "she can always get out");
            Assert.AreEqual(1, sniffs, "once for each time she walks in");
            Step(run, default);
            Assert.IsFalse(run.IsSlowed);
            Assert.AreEqual(usual, run.RabbitTuning.WalkSpeed);
        }

        [Test]
        public void AChilliLeavesFiresThatWarnFirstAndCanBeJumped()
        {
            int chilli = Kind("Chilli");
            // Its fire reaches further than it does, so only the fire can burn her.
            _quiet.Enemies[chilli].Leaves.Radius = 2f;
            _quiet.Tuning.Hearts = 50;
            using var run = new Run(_quiet, 1, Run.FullLength);
            float2 place = run.Radish.Position.xz + new float2(0f, 1.7f);
            run.Swarm.Add(chilli, place, 1e6f);
            int burnt = 0;
            float lit = -1f;
            for (int i = 0; i < 600; i++)
            {
                if (lit < 0f && run.Patches.Count > 0) lit = run.Clock;
                float air = run.Radish.Position.y - run.Map.Ground.Height(run.Radish.Position.xz);
                run.Swarm.MoveTo(0, place);
                Step(run, new RunInput { ButtonHeld = i % 20 < 3 });
                if ((run.Events & RunEvents.Hurt) == 0) continue;
                burnt++;
                Assert.Less(air, 1f, "she was up in the air");
                Assert.GreaterOrEqual(run.Clock - lit, Run.PatchWarning, "there was no time to move");
            }
            Assert.Greater(burnt, 2);
        }

        [Test]
        public void ThereAreNeverMoreFiresThanAPhoneAndAPlayerCanCopeWith()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            for (int i = 0; i < Difficulty.MostEnemies; i++)
            {
                math.sincos(i * 2.4f, out float s, out float c);
                run.Swarm.Add(Kind("Chilli"), run.Radish.Position.xz + new float2(c, s) * (3f + i * 0.045f), 1e6f);
            }
            int most = 0;
            for (int i = 0; i < 200 && run.Phase != RunPhase.Over; i++)
            {
                Step(run, default);
                most = math.max(most, run.Patches.Count);
                for (int a = 0; a < run.Patches.Count; a++)
                    for (int b = 0; b < a; b++)
                        Assert.Greater(math.distance(run.Patches[a].Place, run.Patches[b].Place), _quiet.Enemies[Kind("Chilli")].Leaves.Radius);
            }
            Assert.Greater(most, 20);
            Assert.LessOrEqual(most, Run.MostPatches);
        }

        [Test]
        public void ACloudBesideRadishLastsItsFullTimeHoweverManyFiresThereAre()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            int onion = Kind("Onion"), most = 0;
            run.Swarm.Add(onion, run.Radish.Position.xz + new float2(0f, 4f), 0.01f);
            for (int i = 1; i < Difficulty.MostEnemies; i++)
            {
                math.sincos(i * 2.4f, out float s, out float c);
                run.Swarm.Add(Kind("Chilli"), run.Radish.Position.xz + new float2(c, s) * (6f + i * 0.045f), 1e6f);
            }
            float oldest = 0f;
            for (int i = 0; i < 240 && run.Phase != RunPhase.Over; i++)
            {
                Step(run, default);
                most = math.max(most, run.Patches.Count);
                foreach (Patch patch in run.Patches)
                    if (patch.Kind == onion) oldest = math.max(oldest, patch.Age);
            }
            Assert.AreEqual(Run.MostPatches, most, "or this proves nothing");
            Assert.Greater(oldest, _quiet.Enemies[onion].Leaves.Seconds - 0.1f);
        }

        [Test]
        public void ASlideThatStartsOutsideACloudGoesStraightThroughIt()
        {
            float Crossed(bool slides, bool cloud)
            {
                using var run = new Run(_quiet, 1, Run.FullLength);
                var ahead = new float2(0f, 1f);
                if (cloud) run.Swarm.Add(Kind("Onion"), run.Radish.Position.xz + ahead * 4f, 0.01f);
                for (int i = 0; i < 300 && cloud && run.Patches.Count == 0; i++) Step(run, default);
                for (int i = 0; i < 15; i++) Step(run, default);
                float2 from = run.Radish.Position.xz;
                bool slowed = false;
                // The cloud starts 1.6 m away, so she is sliding before she gets there.
                for (int i = 0; i < 30; i++)
                {
                    Step(run, new RunInput { Move = ahead, ButtonHeld = slides && i > 3 });
                    slowed |= run.IsSlowed;
                }
                Assert.AreEqual(cloud, slowed);
                return math.distance(from, run.Radish.Position.xz);
            }

            float walked = Crossed(false, false), wept = Crossed(false, true), slid = Crossed(true, false), slidThrough = Crossed(true, true);
            TestContext.WriteLine($"in a second: walking {walked:0.0} m, through a cloud {wept:0.0} m, sliding {slid:0.0} m, sliding through a cloud {slidThrough:0.0} m");
            Assert.Less(wept, walked * 0.85f);
            Assert.Greater(slidThrough, slid * 0.95f);
        }

        /// <summary>A run with this many Tomatoes in a ring, all rooted to the spot and too tough to splat.</summary>
        private Run AmongTomatoes(int tomatoes, float away)
        {
            _quiet.Tuning.Hearts = 50;
            var run = new Run(_quiet, 1, Run.FullLength);
            for (int i = 0; i < tomatoes; i++)
            {
                math.sincos(i * 2.4f, out float s, out float c);
                run.Swarm.Add(Kind("Tomato"), run.Radish.Position.xz + new float2(c, s) * away, 1e6f);
            }
            return run;
        }

        [Test]
        public void ATomatoThrowsAtWhereRadishStandsAndSheHasTimeToMove()
        {
            PatchStats thrown = _quiet.Enemies[Kind("Tomato")].Leaves;
            using Run run = AmongTomatoes(1, thrown.Throws - 2f);
            float2 stood = run.Radish.Position.xz;
            float threw = -1f, hit = -1f, landed = -1f;
            for (int i = 0; i < 600 && hit < 0f; i++)
            {
                Step(run, default);
                if (threw < 0f && run.Patches.Count > 0)
                {
                    threw = run.Clock;
                    Assert.Less(math.distance(run.Patches[0].Place, stood), 0.1f);
                    Assert.Greater(math.distance(run.Patches[0].From, stood), thrown.Throws - 3f);
                }
                if ((run.Events & RunEvents.Splat) != 0) landed = run.Clock;
                if ((run.Events & RunEvents.Hurt) != 0) hit = run.Clock;
            }
            Assert.Greater(threw, 0f);
            Assert.GreaterOrEqual(hit - threw, thrown.Flight - RunBot.Dt);
            Assert.AreEqual(landed, hit, RunBot.Dt * 1.5f, "it is heard as it lands");
        }

        [Test]
        public void ATomatoOutOfRangeKeepsItsSplats()
        {
            using Run run = AmongTomatoes(1, _quiet.Enemies[Kind("Tomato")].Leaves.Throws + 1f);
            for (int i = 0; i < 400; i++) Step(run, default);
            Assert.AreEqual(0, run.Patches.Count);
        }

        [Test]
        public void KeepingMovingIsEnoughHoweverManyTomatoesThrow()
        {
            using Run run = AmongTomatoes(40, 13f);
            float2 middle = run.Radish.Position.xz;
            int thrown = 0, flying = 0, hits = 0;
            float flight = _quiet.Enemies[Kind("Tomato")].Leaves.Flight;
            for (int i = 0; i < 900; i++)
            {
                // Round and round, well inside the ring.
                float2 out_ = run.Radish.Position.xz - middle;
                float2 round = new float2(-out_.y, out_.x) + out_ * (6f - math.length(out_));
                Step(run, new RunInput { Move = math.length(out_) < 0.1f ? new float2(0f, 1f) : math.normalizesafe(round) });
                int now = run.Patches.Count(patch => patch.Age < flight);
                thrown += math.max(0, now - flying);
                flying = now;
                Assert.LessOrEqual(now, Run.MostInTheAir);
                if ((run.Events & RunEvents.Hurt) != 0) hits++;
            }
            Assert.Greater(thrown, 20);
            Assert.AreEqual(0, hits);
        }

        [Test]
        public void AMistakeInWhatAVegetableLeavesIsCaught()
        {
            _quiet.Enemies[Kind("Onion")].Leaves.Slows = 1f;
            _quiet.Enemies[Kind("Chilli")].Leaves.Mesh = null;
            _quiet.Enemies[Kind("Tomato")].Leaves.Flight = 0.2f;
            string[] problems = ContentCheck.Problems(_quiet).Where(problem => problem.Contains("leaves")).ToArray();
            Assert.AreEqual(3, problems.Length, string.Join("\n", problems));
        }
    }
}
