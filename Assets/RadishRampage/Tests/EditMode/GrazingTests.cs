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
    public class GrazingTests
    {
        /// <summary>G6: no build lasts past 15 minutes.</summary>
        internal const float LongestRun = 890f;

        private RunContent _content;

        /// <summary>Everything as shipped, but the enemies are far too slow to arrive.</summary>
        private RunContent _quiet;

        [SetUp]
        public void SetUp()
        {
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            _quiet = Object.Instantiate(_content);
            _quiet.Enemies = System.Array.ConvertAll(_content.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in _quiet.Enemies) enemy.Stats.Speed = 0.01f;
        }

        [Test]
        public void G14_StoppingToGrazeLeavesDroppings()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            PlayTo(run, 0.2f, float2.zero);
            Assert.IsFalse(run.IsGrazing);
            Assert.AreEqual(0, run.Droppings.Count);

            PlayTo(run, 2f, float2.zero);
            Assert.IsTrue(run.IsGrazing);
            int left = run.Droppings.Count;
            Assert.That(left, Is.InRange(2, 5));

            PlayTo(run, 4f, new float2(0f, 1f));
            Assert.IsFalse(run.IsGrazing, "she only grazes while she stands still");
            Assert.AreEqual(left, run.Droppings.Count);

            PlayTo(run, 40f, float2.zero);
            Assert.AreEqual(_content.Tuning.MostDroppings, run.Droppings.Count);
        }

        [Test]
        public void G14_ADroppingBurstsUnderAnEnemyAndNeverHurtsRadish()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            while (run.Droppings.Count == 0) run.Step(default, RunBot.Dt);
            float2 dropping = run.Droppings[0];
            Assert.Less(math.distance(dropping, run.Radish.Position.xz), _content.Tuning.DroppingBlast, "close enough to hurt her, if it could");
            int hearts = run.Hearts, defeats = run.Defeats;

            run.Swarm.Add(0, dropping, 1f);
            run.Step(default, RunBot.Dt);
            Assert.AreEqual(RunEvents.DroppingBurst, run.Events & RunEvents.DroppingBurst);
            Assert.AreEqual(1, run.Bursts.Count);
            Assert.AreEqual(0, run.Droppings.Count);
            Assert.AreEqual(defeats + 1, run.Defeats, "a fresh pea does not survive one");
            Assert.AreEqual(hearts, run.Hearts);
            Assert.Greater(run.DroppingDamage, 0f);
        }

        [Test]
        public void G14_GrazingAllDayStillLoses([Values(BurrowTests.Has.FreeGame, BurrowTests.Has.FullGame)] BurrowTests.Has has)
        {
            // A few in every hundred are very lucky, so a small sample passes or fails by chance.
            List<float> lasted = StandStill(_content, 200, Assists.None, has);
            // Bees and clouds look after a Radish who stands still, so the full game gives her longer.
            Assert.Less(lasted[lasted.Count / 2], has == BurrowTests.Has.FreeGame ? 60f : 120f, "seconds, for the middle run");
            Assert.Less(lasted[lasted.Count * 9 / 10], 300f, "seconds, for all but the luckiest tenth");
            Assert.Less(lasted[lasted.Count - 1], LongestRun, "seconds, for the luckiest run");
        }

        [Test]
        public void VegetablesDigTheirHeelsInWhenSheStaysInOneSpot()
        {
            using var run = new Run(_quiet, 1, Run.FullLength);
            PlayTo(run, 9f, float2.zero);
            Assert.AreEqual(1f, run.ShoveLeft, "time enough to rest, graze or wake a shrine");

            // Shuffling her feet does not count as moving on.
            PlayTo(run, 9.2f, new float2(0f, 1f));
            PlayTo(run, 9.4f, new float2(0f, -1f));
            PlayTo(run, 15f, float2.zero);
            Assert.That(run.ShoveLeft, Is.InRange(0.3f, 0.7f));
            PlayTo(run, 21f, float2.zero);
            Assert.AreEqual(0f, run.ShoveLeft);

            PlayTo(run, 22.5f, new float2(0f, 1f));
            Assert.AreEqual(1f, run.ShoveLeft, "a few steps are enough");
        }

        [Test]
        public void G14_StandingStillLosesEvenWithEveryWeaponAtItsHighest([Values(BurrowTests.Has.FreeGame, BurrowTests.Has.FullGame)] BurrowTests.Has has)
        {
            var stood = new List<float>();
            int toTheStampede = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                using var run = new Run(_content, (ulong)seed, Run.FullLength, Assists.None, BurrowTests.Items(_content, has));
                using var bot = new RunBot(run);
                int slots = math.min(Loadout.SlotsPerKind, Enumerable.Range(0, _content.Weapons.Length).Count(id => run.Open.Has(ItemKind.Weapon, id)));
                bot.PlayUntil(() => run.Phase == RunPhase.Over || run.Phase == RunPhase.Playing
                    && run.Loadout.Weapons.Count == slots && run.Loadout.Weapons.All(weapon => weapon.Level == Loadout.MaxLevel), 400f);
                if (run.Phase == RunPhase.Over) continue;

                float from = run.Clock;
                while (run.Phase != RunPhase.Over && !run.IsStampede)
                {
                    // In case the boss walks over and loses.
                    run.StayForStampede();
                    if (run.Phase == RunPhase.Choosing) run.Choose(bot.PickCard());
                    else run.Step(default, RunBot.Dt);
                }
                if (run.Phase != RunPhase.Over) toTheStampede++;
                stood.Add(run.Clock - from);
            }
            stood.Sort();
            TestContext.WriteLine($"with every weapon at its highest, stood still for {string.Join(", ", stood.ConvertAll(seconds => seconds.ToString("0")))} s, {toTheStampede} to the Stampede");
            Assert.GreaterOrEqual(stood.Count, 6, "too few runs got that far to say");
            Assert.AreEqual(0, toTheStampede);
            Assert.Less(stood[stood.Count / 2], 120f, "seconds, for the middle run");
        }

        [Test]
        public void G6_AGrazerCannotOutlastTheStampede([Values(1, 2)] int seed)
        {
            using var run = new Run(_content, (ulong)seed, Run.FullLength);
            using var bot = new RunBot(run) { SeekGateAt = 300f, Grazes = true };
            bot.PlayUntil(() =>
            {
                run.StayForStampede();
                return run.Phase == RunPhase.Over;
            }, 900f);
            TestContext.WriteLine($"seed {seed}: grazed and ran for {run.Clock:0} s, {run.Defeats} splats, {run.DroppingsMade} droppings, damage {run.DroppingDamage:0} against {run.DamageBy(0):0} from the first weapon");
            Assert.AreEqual(RunPhase.Over, run.Phase);
        }

        /// <summary>How long Radish lasts on each seed without ever moving, shortest first.</summary>
        internal static List<float> StandStill(RunContent content, int seeds, Assists assists, BurrowTests.Has has)
        {
            var lasted = new List<float>();
            for (int seed = 1; seed <= seeds; seed++)
            {
                using var run = new Run(content, (ulong)seed, Run.FullLength, assists, BurrowTests.Items(content, has));
                while (run.Phase != RunPhase.Over && run.Clock < 900f)
                {
                    if (run.Phase == RunPhase.Choosing) run.Choose(0);
                    run.Step(default, RunBot.Dt);
                }
                lasted.Add(run.Clock);
                if (run.Clock > 240f)
                    TestContext.WriteLine($"  seed {seed}: {run.Clock:0} s with {Describe(content, run)}");
            }
            lasted.Sort();
            TestContext.WriteLine($"stood still for {string.Join(", ", lasted.ConvertAll(seconds => seconds.ToString("0")))} s");
            return lasted;
        }

        internal static string Describe(RunContent content, Run run)
        {
            var parts = new List<string>();
            for (int slot = 0; slot < run.Loadout.Weapons.Count; slot++)
                parts.Add($"{content.Weapons[run.Loadout.Weapons[slot].Id].Title} {run.Loadout.Weapons[slot].Level} ({run.DamageBy(slot):0})");
            foreach (HeldItem charm in run.Loadout.Charms) parts.Add($"{content.Charms[charm.Id].Title} {charm.Level}");
            return $"{string.Join(", ", parts)}, droppings {run.DroppingDamage:0}, {run.Defeats} splats";
        }

        private static void PlayTo(Run run, float clock, float2 move)
        {
            while (run.Clock < clock)
            {
                if (run.Phase == RunPhase.Choosing) run.Choose(0);
                run.Step(new RunInput { Move = move }, RunBot.Dt);
            }
        }
    }
}
