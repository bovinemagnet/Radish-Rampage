using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;

namespace RadishRampage.Tests
{
    public class AssistTests
    {
        private const Assists Everything = Assists.ExtraHearts | Assists.SlowerEnemies | Assists.AutoJump;

        private RunContent _content;

        [OneTimeSetUp]
        public void Load() => _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        [Test]
        public void ExtraHeartsAreThereFromTheStart()
        {
            using var plain = new Run(_content, 1, Run.FullLength);
            using var helped = new Run(_content, 1, Run.FullLength, Assists.ExtraHearts);
            Assert.AreEqual(plain.Hearts + _content.Tuning.AssistHearts, helped.Hearts);
            Assert.AreEqual(helped.MaxHearts, helped.Hearts);
        }

        [Test]
        public void HelpCanChangeHalfWayThroughButIsNoFreeSnack()
        {
            using var run = new Run(_content, 1, Run.FullLength);
            int hearts = run.Hearts;
            run.Assists = Assists.ExtraHearts;
            Assert.AreEqual(hearts, run.Hearts);
            Assert.AreEqual(hearts + _content.Tuning.AssistHearts, run.MaxHearts);

            using var helped = new Run(_content, 1, Run.FullLength, Assists.ExtraHearts);
            helped.Assists = Assists.None;
            Assert.AreEqual(helped.MaxHearts, helped.Hearts);
        }

        [Test]
        public void SlowerEnemiesSlowsEveryTrickAlike([Values(0, 1, 2)] int kind)
        {
            // A few seconds of slow motion should look like fewer seconds at full speed, charges and rolls included.
            float pace = _content.Tuning.AssistEnemyPace;
            float2 slowed = WhereItGets(kind, 3.5f, Assists.SlowerEnemies), plain = WhereItGets(kind, 3.5f * pace, Assists.None);
            Assert.Less(math.distance(slowed, plain), 1.5f, _content.Enemies[kind].Title);
            Assert.Greater(math.distance(WhereItGets(kind, 2.2f, Assists.SlowerEnemies), WhereItGets(kind, 2.2f, Assists.None)), 1.5f, _content.Enemies[kind].Title);
        }

        [Test]
        public void G9_TheYoungestPlayerCanBeatTheBossWithHelp([Values] BurrowTests.Has has)
        {
            const int seeds = 8;
            ItemSet open = BurrowTests.Items(_content, has);
            RunContent content = BossTests.Only(_content, _content.Map.Bosses[0].name);
            int plain = BossesBeaten(content, seeds, Assists.None, open), helped = BossesBeaten(content, seeds, Everything, open);
            TestContext.WriteLine($"stick only and slow to react: {plain} of {seeds} bosses beaten without help, {helped} of {seeds} with it");
            Assert.GreaterOrEqual(helped, seeds - 1);
            Assert.Less(plain, helped);
        }

        [Test]
        public void G9_JumpForMeHopsTheRings()
        {
            int plain = HurtByRings(Assists.None), helped = HurtByRings(Assists.AutoJump);
            TestContext.WriteLine($"caught by {plain} rings without help, {helped} with it");
            Assert.Less(helped, plain * 0.5f);
        }

        [Test]
        public void G6_HelpCannotOutlastTheStampede([Values(1, 7, 9)] int seed, [ValueSource(typeof(RunTests), nameof(RunTests.StrongBuilds))] string build)
        {
            // A one-second run puts the Stampede at the start, where 15:00 on the clock is 7 minutes in.
            using var run = new Run(_content, (ulong)seed, 1f, Everything);
            Autopilot.FillLoadout(run.Loadout, _content, build.Split(", "));
            using var bot = new RunBot(run);
            // Well past the limit, so the report says how long a run that is too strong really lasts.
            bot.PlayUntil(() =>
            {
                run.StayForStampede();
                return run.Phase == RunPhase.Over;
            }, 900f);
            TestContext.WriteLine($"seed {seed}: with every upgrade and all the help, {run.Phase} {run.Clock:0} s into the Stampede");
            Assert.AreEqual(RunPhase.Over, run.Phase);
            Assert.Less(run.Clock, 421f);
        }

        [Test]
        public void StandingStillLosesEvenWithHelp([Values(BurrowTests.Has.FreeGame, BurrowTests.Has.FullGame)] BurrowTests.Has has)
        {
            // The boss gate has to be walked to, so sitting it out can never win. It must not last for ever either.
            List<float> lasted = GrazingTests.StandStill(_content, 30, Everything, has);
            Assert.Less(lasted[lasted.Count - 1], GrazingTests.LongestRun, "seconds, for the luckiest run");
        }

        [Test]
        public void SettingsAreKeptOnTheDevice()
        {
            SavedRun.Folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
            try
            {
                Assert.AreEqual(Assists.None, Settings.Load().Assists);
                Assert.IsNull(Settings.Load().Tunnels, "the game's data decides until a player does");
                new Settings { Assists = Assists.SlowerEnemies | Assists.AutoJump, LeftHanded = true, ButtonPercent = 125, VolumePercent = 0 }.Save();
                Settings kept = Settings.Load();
                Assert.AreEqual(Assists.SlowerEnemies | Assists.AutoJump, kept.Assists);
                Assert.IsTrue(kept.LeftHanded);
                Assert.AreEqual((125, 0), (kept.ButtonPercent, kept.VolumePercent));
                Assert.IsNull(kept.Tunnels);

                foreach (int most in new[] { TunnelRules.NoLimit, 0, 10 })
                {
                    kept.Tunnels = new TunnelRules { After = TunnelEnd.CavesIn, MostInARun = most, LengthPercent = 150 };
                    kept.Save();
                    Assert.AreEqual(kept.Tunnels, Settings.Load().Tunnels);
                }
            }
            finally
            {
                Directory.Delete(SavedRun.Folder, true);
                SavedRun.Folder = null;
            }
        }

        private float2 WhereItGets(int kind, float seconds, Assists assists)
        {
            RunContent unarmed = Quiet();
            unarmed.Enemies[kind].Stats = _content.Enemies[kind].Stats;
            unarmed.Weapons = Array.ConvertAll(_content.Weapons, UnityEngine.Object.Instantiate);
            unarmed.Weapons[0].LevelOne.Range = 0.1f;
            unarmed.Tuning.MostDroppings = 0;
            unarmed.Tuning.GrazeDelay = 1000f;
            using var run = new Run(unarmed, 1, Run.FullLength, assists);
            float2 start = run.Radish.Position.xz + new float2(0f, 18f);
            while (!run.Swarm.CanStandAt(start)) start.y -= 1f;
            run.Swarm.Add(kind, start, 1000f);
            while (run.Clock < seconds) run.Step(default, RunBot.Dt);
            return run.Swarm.Positions[0];
        }

        /// <summary>Everything as shipped, but the crowd is far too slow to arrive.</summary>
        private RunContent Quiet()
        {
            RunContent quiet = UnityEngine.Object.Instantiate(_content);
            quiet.Enemies = Array.ConvertAll(_content.Enemies, UnityEngine.Object.Instantiate);
            foreach (EnemyData enemy in quiet.Enemies) enemy.Stats.Speed = 0.01f;
            return quiet;
        }

        [Test]
        public void G9_HelpIsEnoughForTheBossesOfTheFullGameToo([ValueSource(typeof(BossTests), nameof(BossTests.FullGameNames))] string name)
        {
            const int seeds = 8;
            int helped = BossesBeaten(BossTests.Only(_content, name), seeds, Everything, Burrow.EveryItem(_content));
            TestContext.WriteLine($"{name}: stick only and slow to react: {helped} of {seeds} beaten with help");
            Assert.GreaterOrEqual(helped, seeds - 1);
        }

        private static int BossesBeaten(RunContent content, int seeds, Assists assists, ItemSet open)
        {
            int beaten = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                using var run = new Run(content, (ulong)seed, Run.FullLength, assists, open);
                using var bot = new RunBot(run) { UsesButtons = false, ReactionSeconds = 0.5f, SeekGateAt = 180f };
                bot.PlayUntil(() => run.Phase == RunPhase.Over || run.BossBeaten, 700f);
                if (run.BossBeaten) beaten++;
            }
            return beaten;
        }

        private int HurtByRings(Assists assists)
        {
            RunContent alone = Quiet();
            alone.Tuning.Hearts = 1000;
            int hurt = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                using var run = new Run(alone, seed, Run.FullLength, assists);
                using var bot = new RunBot(run) { UsesButtons = false, SeekGateAt = 0f };
                bot.PlayUntil(() =>
                {
                    if ((run.Events & RunEvents.Hurt) != 0 && run.Boss != null && run.Boss.RingRadius > 0f) hurt++;
                    return run.BossBeaten;
                }, 120f);
            }
            return hurt;
        }
    }
}
