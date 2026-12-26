using System;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    /// <summary>Several bunnies in one garden, with no phones and no network.</summary>
    public class TogetherTests
    {
        private RunContent _content;
        /// <summary>As shipped, but nobody arrives, nothing is thrown and nobody grazes.</summary>
        private RunContent _quiet;

        [OneTimeSetUp]
        public void Load()
        {
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            _quiet = Object.Instantiate(_content);
            _quiet.Enemies = Array.ConvertAll(_content.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in _quiet.Enemies) enemy.Stats.Speed = 0.01f;
            _quiet.Weapons = Array.ConvertAll(_content.Weapons, Object.Instantiate);
            _quiet.Weapons[0].LevelOne.Range = 0.1f;
            _quiet.Tuning.MostDroppings = 0;
            _quiet.Tuning.GrazeDelay = _quiet.Tuning.LoafDelay = 1000f;
        }

        private static Run Garden(RunContent content, int players, ulong seed = 1) => new Run(content, seed, Run.FullLength, players: players);

        private static void Wait(Run run, float seconds)
        {
            for (float t = 0f; t < seconds && run.Phase == RunPhase.Playing; t += RunBot.Dt) run.Step(default, RunBot.Dt);
        }

        /// <summary>Puts vegetables under a bunny's feet until she has had enough.</summary>
        private static void Flop(Run run, RunPlayer player)
        {
            for (int i = 0; i < 3000 && !player.IsDown && run.Phase == RunPhase.Playing; i++)
            {
                if (!player.IsSafe) run.Swarm.Add(0, player.Radish.Position.xz, 1000f);
                run.Step(default, RunBot.Dt);
            }
            Assert.IsTrue(player.IsDown);
        }

        /// <summary>Walks one bunny to a place while everybody else stands still.</summary>
        private static void Walk(Run run, RunPlayer player, float2 to, float near = 0.5f)
        {
            for (int i = 0; i < 600 && math.distance(player.Radish.Position.xz, to) > near; i++)
            {
                var input = new RunInput { Move = math.normalizesafe(to - player.Radish.Position.xz) };
                if (player == run.Me) run.Step(input, RunBot.Dt);
                else
                {
                    player.Ask(input, RunBot.Dt);
                    run.Step(default, RunBot.Dt);
                }
            }
            Assert.LessOrEqual(math.distance(player.Radish.Position.xz, to), near + 0.5f, "she got there");
        }

        [Test]
        public void EverybodyStartsSideBySide()
        {
            foreach (MapData map in _content.Maps)
            {
                using var run = new Run(_content, 5, Run.FullLength, map: map, players: Run.MostPlayers);
                foreach (RunPlayer one in run.Players)
                {
                    Assert.IsFalse(run.Map.IsOutOfReach(one.Radish.Position.xz), map.name);
                    Assert.AreEqual(one.MaxHearts, one.Hearts);
                    foreach (RunPlayer other in run.Players)
                        if (other != one) Assert.Greater(math.distance(one.Radish.Position.xz, other.Radish.Position.xz), 0.8f, map.name);
                }
            }
        }

        [Test]
        public void ThePhoneThatPlaysHerSaysWhichBunnyIsMe()
        {
            using var run = new Run(_content, 1, Run.FullLength, Assists.ExtraHearts, players: 3, me: 2);
            Assert.AreSame(run.Players[2], run.Me);
            Assert.AreEqual(run.Players[0].MaxHearts + _content.Tuning.AssistHearts, run.MaxHearts);
        }

        [Test]
        public void VegetablesGoForWhoeverIsNearest()
        {
            var ground = new HeightField(129, 1f, Unity.Collections.Allocator.Persistent);
            using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { EnemyStats.Plain }, 4, 2);
            var left = new float2(-20f, 0f);
            var right = new float2(20f, 0f);
            swarm.Aim(left);
            swarm.Add(0, new float2(-8f, 0f), 1f);
            swarm.Add(0, new float2(8f, 0f), 1f);
            Go(2f, false);
            Assert.Less(swarm.Positions[0].x, -10f);
            Assert.Greater(swarm.Positions[1].x, 10f);

            // The one on the right has flopped, so everybody turns round.
            float before = swarm.Positions[1].x;
            Go(2f, true);
            Assert.Less(swarm.Positions[1].x, before - 1f);
            ground.Dispose();

            void Go(float seconds, bool rightIsGone)
            {
                for (float t = 0f; t < seconds; t += RunBot.Dt)
                {
                    swarm.Watch(0, new Prey { Position = left, MeetAt = left });
                    swarm.Watch(1, new Prey { Position = right, MeetAt = right, IsGone = rightIsGone });
                    swarm.Schedule(ground, 1f, RunBot.Dt).Complete();
                }
            }
        }

        [Test]
        public void TwoBunniesWithTheSameWeaponBothCount()
        {
            var ground = new HeightField(65, 1f, Unity.Collections.Allocator.Persistent);
            using var swarm = new Swarm(ground, SwarmTuning.Default, new[] { new EnemyStats { Health = 100f, Size = 1f } }, 4, 2);
            swarm.Aim(float2.zero);
            swarm.Add(0, new float2(5f, 5f), 1f);
            // The second bunny's throw is older than the first one's. It must not be mistaken for one that has hit already.
            swarm.Hits.Add(new HitCircle { Centre = new float2(5f, 5f), Radius = 1f, Damage = 10f, Source = 0, Serial = 9 });
            swarm.Hits.Add(new HitCircle { Centre = new float2(5f, 5f), Radius = 1f, Damage = 7f, Source = Swarm.Sources, Serial = 4 });
            swarm.Watch(1, new Prey { IsGone = true });
            swarm.Schedule(ground, float3.zero, 0f, 1f, RunBot.Dt).Complete();
            Assert.AreEqual(83f, swarm.Health[0], 1e-3f);
            Assert.AreEqual(10f, swarm.DamageBySource[0], 1e-3f);
            Assert.AreEqual(7f, swarm.DamageBySource[Swarm.Sources], 1e-3f);
            ground.Dispose();
        }

        [Test]
        public void EachBunnyWalksHerOwnWay()
        {
            using Run run = Garden(_quiet, 2);
            float2 first = run.Players[0].Radish.Position.xz, second = run.Players[1].Radish.Position.xz;
            for (int i = 0; i < 30; i++)
            {
                run.Players[1].Ask(new RunInput { Move = new float2(0f, 1f) }, RunBot.Dt);
                run.Step(new RunInput { Move = new float2(1f, 0f) }, RunBot.Dt);
            }
            Assert.Greater(run.Players[0].Radish.Position.x - first.x, 3f);
            Assert.Greater(run.Players[1].Radish.Position.z - second.y, 3f);
        }

        [Test]
        public void TwoAskingsInOneStepCountForBoth()
        {
            // A phone that sends twice between two of the host's frames has walked twice as far.
            using Run once = Garden(_quiet, 2), twice = Garden(_quiet, 2);
            var walk = new RunInput { Move = new float2(0f, 1f) };
            for (int i = 0; i < 20; i++)
            {
                once.Players[1].Ask(walk, 1f / 60f);
                once.Step(default, 1f / 60f);
                if (i % 2 == 0) continue;
                twice.Players[1].Ask(walk, 1f / 60f);
                twice.Players[1].Ask(walk, 1f / 60f);
                twice.Step(default, 1f / 30f);
            }
            Assert.AreEqual(0f, math.distance(once.Players[1].Radish.Position, twice.Players[1].Radish.Position), 1e-4f);
        }

        [Test]
        public void ALevelUpWaitsUntilEverybodyHasPicked()
        {
            using Run run = Garden(_content, 2);
            using var bot = new RunBot(run);
            while (run.Phase != RunPhase.Choosing)
            {
                run.Players[1].Ask(default, RunBot.Dt);
                run.Step(bot.Think(), RunBot.Dt);
            }
            RunPlayer first = run.Players[0], second = run.Players[1];
            Assert.IsTrue(first.IsChoosing && second.IsChoosing);
            Assert.AreEqual(LevelUps.Choices, second.Offers.Length);

            while (first.IsChoosing) run.Choose(first, 0);
            Assert.AreEqual(RunPhase.Choosing, run.Phase, "her friend is still thinking");
            Assert.Throws<InvalidOperationException>(() => run.Choose(first, 0));
            float clock = run.Clock;
            run.Step(default, RunBot.Dt);
            Assert.AreEqual(clock, run.Clock);

            while (second.IsChoosing) run.Choose(second, 0);
            Assert.AreEqual(RunPhase.Playing, run.Phase);
        }

        [Test]
        public void FriendsAreNotDealtTheSameCards()
        {
            int same = 0;
            for (ulong seed = 1; seed <= 8; seed++)
            {
                using Run run = Garden(_content, 2, seed);
                using var bot = new RunBot(run);
                while (run.Phase != RunPhase.Choosing) run.Step(bot.Think(), RunBot.Dt);
                if (run.Players[0].Offers.SequenceEqual(run.Players[1].Offers)) same++;
            }
            Assert.Less(same, 4);
        }

        [Test]
        public void AFlopIsTheEndOnlyWhenEverybodyHasFlopped()
        {
            using Run run = Garden(_quiet, 2);
            Walk(run, run.Me, run.Me.Radish.Position.xz + new float2(10f, 0f));
            Flop(run, run.Players[1]);
            Assert.AreEqual(RunPhase.Playing, run.Phase);
            Assert.IsTrue(run.Me.IsUp);

            float2 lies = run.Players[1].Radish.Position.xz;
            for (int i = 0; i < 30; i++)
            {
                run.Players[1].Ask(new RunInput { Move = new float2(1f, 0f), ButtonHeld = true, Thump = true }, RunBot.Dt);
                run.Step(default, RunBot.Dt);
            }
            Assert.Less(math.distance(lies, run.Players[1].Radish.Position.xz), 0.5f, "she stays where she flopped");

            Flop(run, run.Me);
            Assert.AreEqual(RunPhase.Over, run.Phase);
        }

        [Test]
        public void AFriendWhoStandsBesideHerGetsHerUpAgain()
        {
            using Run run = Garden(_quiet, 2);
            Walk(run, run.Me, run.Me.Radish.Position.xz + new float2(10f, 0f));
            RunPlayer friend = run.Players[1];
            Flop(run, friend);
            Wait(run, Run.HelpSeconds * 2f);
            Assert.IsTrue(friend.IsDown, "nobody is near");

            Walk(run, run.Me, friend.Radish.Position.xz, 1f);
            Wait(run, Run.HelpSeconds * 0.5f);
            Assert.IsTrue(friend.IsDown);
            Assert.Greater(friend.Helped, 0.3f);
            Wait(run, Run.HelpSeconds);
            Assert.IsTrue(friend.IsUp);
            Assert.GreaterOrEqual(friend.Hearts, 1);
            Assert.Less(friend.Hearts, friend.MaxHearts);
            Assert.IsTrue(friend.IsSafe);
        }

        [Test]
        public void NothingHealsABunnyWhoHasFloppedButAFriend()
        {
            using Run run = Garden(_quiet, 2);
            Walk(run, run.Me, run.Map.Chests[0], 1.5f);
            RunPlayer friend = run.Players[1];
            Flop(run, friend);
            Wait(run, 10f);
            Assert.IsTrue(friend.IsDown);
            Assert.AreEqual(0, friend.Hearts);
        }

        [Test]
        public void ACrateHoldsSomethingForEverybody()
        {
            using Run run = Garden(_quiet, 3);
            RunEvents seen = RunEvents.None;
            for (int i = 0; i < 1200 && (seen & RunEvents.ChestOpened) == 0; i++)
            {
                float2 to = run.Map.Chests.OrderBy(chest => math.distance(chest, run.Map.Start)).First() - run.Radish.Position.xz;
                run.Step(new RunInput { Move = math.normalizesafe(to) }, RunBot.Dt);
                seen |= run.Events;
            }
            Assert.AreNotEqual(RunEvents.None, seen & RunEvents.ChestOpened);
            foreach (RunPlayer player in run.Players)
            {
                int held = player.Loadout.Weapons.Sum(item => item.Level) + player.Loadout.Charms.Sum(item => item.Level);
                Assert.AreEqual(player.LastFind.Kind == FindKind.Item ? 2 : 1, held, "what she found is hers");
            }
        }

        [Test]
        public void OnlyWhatSheSplattedChargesHerThump()
        {
            using Run run = Garden(_quiet, 2);
            foreach (RunPlayer player in run.Players)
            {
                player.Ask(new RunInput { Thump = true }, RunBot.Dt);
                run.Step(default, RunBot.Dt);
            }
            for (int i = 0; i < 60; i++) run.Step(default, RunBot.Dt);
            Assert.Less(run.Players[0].ThumpCharge, 1f);
            Assert.Less(run.Players[1].ThumpCharge, 1f);
            float first = run.Players[0].ThumpCharge, second = run.Players[1].ThumpCharge;

            // One pea in reach of a twist by the second bunny only.
            Walk(run, run.Players[1], run.Players[1].Radish.Position.xz + new float2(0f, 9f));
            run.Swarm.Add(0, run.Players[1].Radish.Position.xz + new float2(1.6f, 0f), 0.01f);
            for (int i = 0; i < 24; i++)
            {
                run.Players[1].Ask(new RunInput { ButtonHeld = i < 3 || i >= 9 && i < 12 }, RunBot.Dt);
                run.Step(default, RunBot.Dt);
            }
            Assert.AreEqual(1, run.Players[1].Defeats);
            Assert.AreEqual(0, run.Players[0].Defeats);
            Assert.Greater(run.Players[1].ThumpCharge, second);
            Assert.AreEqual(first, run.Players[0].ThumpCharge);
        }

        [Test]
        public void SlowerVegetablesForOneIsSlowerForAll()
        {
            using Run plain = Garden(_content, 2), helped = Garden(_content, 2);
            helped.Players[1].Assists = Assists.SlowerEnemies;
            float2 start = plain.Map.Start + new float2(0f, 18f);
            while (!plain.Swarm.CanStandAt(start)) start.y -= 1f;
            foreach (Run run in new[] { plain, helped })
            {
                run.Swarm.Add(0, start, 1000f);
                Wait(run, 2f);
            }
            Assert.Less(math.distance(start, helped.Swarm.Positions[0]), math.distance(start, plain.Swarm.Positions[0]) - 0.5f);
        }

        [Test]
        public void WhoeverLeavesHoldsNobodyUp()
        {
            using Run run = Garden(_content, 2);
            using var bot = new RunBot(run);
            while (run.Phase != RunPhase.Choosing) run.Step(bot.Think(), RunBot.Dt);
            while (run.Me.IsChoosing) run.Choose(0);
            Assert.AreEqual(RunPhase.Choosing, run.Phase);
            run.Leave(run.Players[1]);
            Assert.AreEqual(RunPhase.Playing, run.Phase);
            Wait(run, 5f);
            Assert.IsEmpty(run.Players[1].Projectiles);
            Assert.AreEqual(run.Players[1].MaxHearts, run.Players[1].Hearts, "nobody minds her any more");
        }

        [Test]
        public void TheRunIsOverWhenTheLastOneUpLeaves()
        {
            using Run run = Garden(_quiet, 2);
            Walk(run, run.Me, run.Me.Radish.Position.xz + new float2(10f, 0f));
            Flop(run, run.Me);
            Assert.AreEqual(RunPhase.Playing, run.Phase);
            run.Leave(run.Players[1]);
            Assert.AreEqual(RunPhase.Over, run.Phase);
        }

        /// <summary>Whether it is fun is for the children to say. This only catches runs that are broken.</summary>
        [TestCase(2, 1)]
        [TestCase(2, 3)]
        [TestCase(3, 2)]
        [TestCase(4, 1)]
        public void WholeRunsTogetherEnd(int players, int seed)
        {
            using var run = new Run(_content, (ulong)seed, Run.FullLength, Assists.None, Burrow.FreeItems(_content), players: players);
            RunBot[] bots = run.Players.Select(player => new RunBot(run, player) { SeekGateAt = 300f }).ToArray();
            string line = "";
            int flops = 0, minute = 0;
            var down = new bool[players];
            for (int step = 0; step < 1000f / RunBot.Dt && run.Phase != RunPhase.Over; step++)
            {
                run.StayForStampede();
                if (run.Phase == RunPhase.Choosing)
                {
                    for (int i = 0; i < players; i++)
                        while (run.Players[i].IsChoosing) run.Choose(run.Players[i], bots[i].PickCard());
                    continue;
                }
                for (int i = 1; i < players; i++) run.Players[i].Ask(bots[i].Think(), RunBot.Dt);
                run.Step(bots[0].Think(), RunBot.Dt);
                for (int i = 0; i < players; i++)
                {
                    if (run.Players[i].IsDown && !down[i]) flops++;
                    down[i] = run.Players[i].IsDown;
                }
                if (run.Clock < (minute + 1) * 60) continue;
                minute++;
                line += $" | {minute}m L{run.Experience.Level} h{string.Join("/", run.Players.Select(p => p.Hearts))} n{run.Swarm.Count} k{run.Defeats}";
            }
            foreach (RunBot bot in bots) bot.Dispose();
            TestContext.WriteLine($"{players} bunnies, seed {seed}: {run.Clock:0} s, level {run.Experience.Level}, boss beaten {run.BossBeaten}, {flops} flops, splats {string.Join("/", run.Players.Select(p => p.Defeats))}{line}");
            Assert.AreEqual(RunPhase.Over, run.Phase, "G6: no build lasts past 15 minutes");
            Assert.Greater(run.Clock, 60f);
        }
    }
}
