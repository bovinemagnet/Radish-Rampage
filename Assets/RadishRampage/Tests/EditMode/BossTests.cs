using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Mathematics;
using UnityEditor;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    public class BossTests
    {
        private const float Dt = RunBot.Dt;

        private RunContent _content;

        [OneTimeSetUp]
        public void Load()
        {
            _content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
        }

        /// <summary>The names of the data files, so that a test says which boss it is about.</summary>
        private static IEnumerable<string> Names =>
            AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath).Maps.SelectMany(map => map.Bosses).Select(boss => boss.name);

        internal static IEnumerable<string> FullGameNames
        {
            get
            {
                var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
                return content.Map.Bosses.Where(boss => boss.FullGame).Concat(content.FullGameMaps.SelectMany(map => map.Bosses)).Select(boss => boss.name);
            }
        }

        /// <summary>The real content on this boss's own map, with nobody else behind the gate, whoever is playing.</summary>
        internal static RunContent Only(RunContent content, string name)
        {
            RunContent only = Object.Instantiate(content);
            only.Map = Object.Instantiate(content.Maps.Single(map => map.Bosses.Any(b => b.name == name)));
            BossData boss = Object.Instantiate(only.Map.Bosses.Single(b => b.name == name));
            (boss.name, boss.FullGame) = (name, false);
            only.Map.Bosses = new[] { boss };
            return only;
        }

        /// <summary>
        /// He was tuned and measured before the other bosses came, so sharing their code must not change him.
        /// If you change his numbers on purpose, write down the new places that this prints.
        /// </summary>
        [Test]
        public void BigBrotherFightsJustAsHeAlwaysHas()
        {
            using HeightField ground = Flat();
            var boss = new Boss(_content.Map.Bosses[0].Stats, new float2(0f, 9f), 100f, 100f);
            var places = new StringBuilder();
            int hurts = 0;
            for (int i = 1; i <= 1800; i++)
            {
                float t = i * Dt;
                math.sincos(t * 0.7f, out float s, out float c);
                if (boss.Step(ground, new float2(c, s) * 8f, math.max(0f, math.sin(t * 2f)) * 2f, 1.2f, Dt)) hurts++;
                if (i % 300 == 0) places.Append($"{boss.Position.x:0.0},{boss.Position.y:0.0} ");
            }
            Assert.AreEqual("17.2,-2.8 4.3,2.9 0.5,4.4 -3.3,-0.1 8.8,2.9 -11.5,12.9 hurts 44", $"{places}hurts {hurts}");
        }

        [Test]
        public void OnlyTheFullGameMeetsTheOthersAndTheSeedDecides()
        {
            var met = new Dictionary<string, int>();
            const int seeds = 60;
            for (ulong seed = 1; seed <= seeds; seed++)
            {
                using var free = new Run(_content, seed, Run.FullLength, Assists.None, Burrow.FreeItems(_content));
                Assert.AreSame(_content.Map.Bosses[0], free.BossKind);

                using var full = new Run(_content, seed, Run.FullLength, Assists.None, Burrow.EveryItem(_content));
                using var again = new Run(_content, seed, Run.QuickHopLength, Assists.SlowerEnemies, Burrow.EveryItem(_content));
                Assert.AreSame(full.BossKind, again.BossKind);
                Assert.AreEqual(free.Map.Fingerprint, full.Map.Fingerprint, "who is behind the gate must not move the garden");
                met[full.BossKind.name] = met.GetValueOrDefault(full.BossKind.name) + 1;
            }
            Assert.AreEqual(_content.Map.Bosses.Length, met.Count);
            foreach (KeyValuePair<string, int> boss in met) Assert.Greater(boss.Value, seeds / _content.Map.Bosses.Length / 2, boss.Key);
        }

        [Test]
        public void TheFullGameBringsItsBossesEvenBeforeAnythingIsEarned()
        {
            SavedRun.Folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
            try
            {
                var burrow = new Burrow();
                Assert.IsFalse(burrow.Open(_content).FullGame);
                burrow.HasFullGame = true;
                Assert.IsTrue(burrow.Open(_content).FullGame);
                Assert.IsFalse(Burrow.FreeItems(_content).FullGame, "a family seed must match a phone without it");
            }
            finally
            {
                Directory.Delete(SavedRun.Folder, true);
                SavedRun.Folder = null;
            }
        }

        [Test]
        public void EveryMoveWarnsFirstAndRestsAfterwards([ValueSource(nameof(Names))] string name)
        {
            BossStats stats = Only(_content, name).Map.Bosses[0].Stats;
            using var map = new GardenMap(_content.Map.Lay(3));
            var boss = new Boss(stats, map.Start + new float2(0f, 9f), 100f, 100f);
            float warned = 0f, rested = 0f;
            var seen = new HashSet<int>();
            BossMood last = boss.Mood;
            for (int i = 0; i < 1800; i++)
            {
                boss.Step(map.Ground, map.Start, 0f, 1f, Dt);
                if (boss.Mood == BossMood.WindUp) warned += Dt;
                if (boss.Mood == BossMood.Dizzy) rested += Dt;
                if (last != boss.Mood && boss.Mood == BossMood.Act)
                {
                    // The first time has the long warning. By the next, the player knows what is coming.
                    Assert.Greater(warned, boss.Done == 0 ? 0.6f : 0.4f, boss.Move.Trick.ToString());
                    warned = 0f;
                    seen.Add((int)boss.Move.Trick);
                }
                if (last == BossMood.Dizzy && boss.Mood == BossMood.Stalk)
                {
                    Assert.Greater(rested, 1f);
                    rested = 0f;
                }
                last = boss.Mood;
            }
            Assert.AreEqual(stats.Moves.Select(move => move.Trick).Distinct().Count(), seen.Count);
        }

        /// <summary>A sidestep works on every rush, and she must see him go past.</summary>
        [Test]
        public void TheDogOvershootsAndComesBack()
        {
            BossStats stats = _content.Map.Bosses.Single(boss => boss.name == "The Dog").Stats;
            using var ground = Flat();
            var dog = new Boss(stats, new float2(0f, 0f), 100f, 100f);
            float2 radish = new float2(0f, 9f);
            while (dog.Mood != BossMood.Act) dog.Step(ground, radish, 0f, 0f, Dt);
            Assert.AreEqual(BossTrick.Rush, dog.Move.Trick);

            // She has stepped aside, and he only finds out afterwards.
            float2 aside = radish + new float2(4f, 0f);
            bool hurt = false;
            while (dog.Mood == BossMood.Act) hurt |= dog.Step(ground, aside, 0f, 0f, Dt);
            float past = dog.Position.y - radish.y;
            Assert.IsFalse(hurt);
            Assert.Greater(past, 1.5f);

            float2 stopped = dog.Position;
            while (dog.Mood == BossMood.WindUp) dog.Step(ground, aside, 0f, 0f, Dt);
            Assert.Greater(dog.Position.y, stopped.y + 1f, "he skids");
            Assert.AreEqual(1, dog.Done);
            Assert.Less(dog.Heading.y, 0f, "and he has turned round");
        }

        [Test]
        public void EachBarkSendsOutARingOfItsOwn()
        {
            BossData kind = _content.Map.Bosses.Single(boss => boss.name == "The Dog");
            BossMove bark = kind.Stats.Moves.Single(move => move.Trick == BossTrick.Bark);
            using var ground = Flat();
            var dog = new Boss(kind.Stats, float2.zero, 100f, 100f);
            int rings = 0;
            float before = 0f;
            while (dog.Move.Trick != BossTrick.Bark || dog.Mood != BossMood.Dizzy)
            {
                dog.Step(ground, new float2(0f, 30f), 0f, 0f, Dt);
                if (dog.RingRadius > 0f && before <= 0f) rings++;
                before = dog.RingRadius;
            }
            Assert.AreEqual(bark.Times, rings, "a ring must be gone before the next one, or it would vanish half way");
        }

        [Test]
        public void ABeatenAnimalHasANapAndIsNobodysSalad([ValueSource(nameof(Names))] string name)
        {
            RunContent easy = Only(_content, name);
            BossData kind = easy.Map.Bosses[0];
            kind.Stats.Health = 60f;
            easy.Tuning.Hearts = 60;
            using var run = new Run(easy, 3, Run.FullLength);
            using var bot = new RunBot(run) { SeekGateAt = 0f };
            int splats = 0, defeats = 0;
            bot.PlayUntil(() =>
            {
                if (!run.BossBeaten) defeats = run.Defeats;
                splats += run.Splats.Count(splat => splat.Kind == Run.BossSplat);
                return run.BossBeaten;
            }, 150f);

            Assert.IsTrue(run.BossBeaten);
            Assert.AreEqual(kind.Nap == null ? 1 : 0, splats);
            Assert.AreEqual(BossMood.Defeated, run.Boss.Mood);
            Assert.AreEqual(RunPhase.Won, run.Phase);
        }

        [Test]
        public void AZigzagGoesOneWayThenTheOtherThenStraightAtHer()
        {
            using HeightField ground = Flat();
            var stats = new BossStats
            {
                Radius = 1f, Speed = 0.01f, StalkSeconds = 0.1f, RingSpeed = 9f, RingReach = 9f,
                Moves = new[] { new BossMove { Trick = BossTrick.Rush, WindUpSeconds = 0.5f, Seconds = 0.1f, Speed = 1f, Times = 3, AgainSeconds = 0.5f, DizzySeconds = 1f, Zigzag = 50f } }
            };
            var boss = new Boss(stats, new float2(0f, 20f), 100f, 100f);
            var ways = new List<float>();
            BossMood last = boss.Mood;
            for (int i = 0; i < 90; i++)
            {
                boss.Step(ground, float2.zero, 0f, 1f, Dt);
                if (boss.Mood == BossMood.Act && last != BossMood.Act) ways.Add(math.degrees(math.atan2(boss.Heading.x, -boss.Heading.y)));
                last = boss.Mood;
            }
            Assert.AreEqual(3, ways.Count);
            Assert.AreEqual(50f, math.abs(ways[0]), 2f);
            Assert.AreEqual(-ways[0], ways[1], 4f);
            Assert.AreEqual(0f, ways[2], 2f);
        }

        [Test]
        public void SomethingHeavyCannotTurnQuicklySoTheSafePlaceIsBehindIt()
        {
            using HeightField ground = Flat();
            var stats = new BossStats
            {
                Radius = 1f, Speed = 4f, TurnSpeed = 90f, StalkSeconds = 3f, RingSpeed = 9f, RingReach = 9f,
                Moves = new[] { new BossMove { Trick = BossTrick.Rush, WindUpSeconds = 0.6f, Seconds = 1f, Speed = 12f, Times = 1, DizzySeconds = 1f } }
            };
            // It starts out facing south, and she is to the north.
            var mower = new Boss(stats, float2.zero, 100f, 100f);
            var radish = new float2(0f, 10f);
            float2 facing = mower.Heading;
            Assert.AreEqual(-1f, facing.y, 1e-3f);
            float furthestSouth = 0f;
            for (int i = 0; i < 75; i++)
            {
                mower.Step(ground, radish, 0f, 1f, Dt);
                float turned = math.degrees(math.acos(math.clamp(math.dot(facing, mower.Heading), -1f, 1f)));
                Assert.LessOrEqual(turned, 90f * Dt + 0.1f);
                Assert.AreEqual(1f, math.length(mower.Heading), 1e-3f);
                facing = mower.Heading;
                furthestSouth = math.min(furthestSouth, mower.Position.y);
            }
            Assert.Less(furthestSouth, -1f, "it drives on in a bend");
            Assert.Greater(math.dot(facing, math.normalize(radish - mower.Position)), 0.99f, "and comes round in the end");

            // If she is behind it when it sets off, it goes the wrong way.
            while (mower.Mood != BossMood.WindUp) mower.Step(ground, radish, 0f, 1f, Dt);
            float2 behind = mower.Position - mower.Heading * 4f, from = mower.Position;
            while (mower.Mood != BossMood.Dizzy) Assert.IsFalse(mower.Step(ground, behind, 0f, 1f, Dt));
            Assert.Greater(math.distance(mower.Position, behind), math.distance(from, behind));
        }

        /// <summary>It has gone right past her each time, so it needs long enough to turn all the way round.</summary>
        [Test]
        public void TheRideOnMowerMowsUpAndDownTheSameLine()
        {
            BossStats stats = _content.Maps.SelectMany(map => map.Bosses).Single(boss => boss.name == "The Ride-On Mower").Stats;
            using HeightField ground = Flat();
            var mower = new Boss(stats, float2.zero, 100f, 100f);
            var radish = new float2(0f, 10f);
            var ways = new List<float2>();
            BossMood last = mower.Mood;
            while (mower.Mood != BossMood.Dizzy)
            {
                mower.Step(ground, radish, 0f, 1f, Dt);
                if (mower.Mood == BossMood.Act && last != BossMood.Act)
                {
                    Assert.Greater(math.dot(mower.Heading, math.normalize(radish - mower.Position)), 0.99f, $"pass {ways.Count + 1} is not aimed at her");
                    ways.Add(mower.Heading);
                }
                last = mower.Mood;
            }
            Assert.AreEqual(stats.Moves[0].Times, ways.Count);
            for (int i = 1; i < ways.Count; i++) Assert.Less(math.dot(ways[i], ways[i - 1]), -0.95f, "up, then down");
        }

        [Test]
        public void ASavedRunKeepsItsBoss()
        {
            using Run dog = Meets("The Dog");
            using Run back = Run.Load(_content, dog.Save());
            Assert.AreEqual("The Dog", back.BossKind.name);
            using Run twice = Run.Load(_content, back.Save());
            Assert.AreEqual("The Dog", twice.BossKind.name);
            Assert.AreEqual(dog.Open, twice.Open);

            byte[] now = dog.Save();
            byte[] before = now.Take(now.Length - "The Dog".Length - 1 - sizeof(bool)).ToArray();
            using Run old = Run.Load(_content, before);
            Assert.AreSame(_content.Map.Bosses[0], old.BossKind, "there was only one boss when it was put away");

            RunContent without = Only(_content, _content.Map.Bosses[0].name);
            Assert.IsNull(Run.Load(without, now));
        }

        /// <summary>Alone with each boss, for a careful player who only has the stick.</summary>
        [Test]
        public void EveryBossCanBeDodged([ValueSource(nameof(Names))] string name)
        {
            const float seconds = 60f;
            int careful = Hurts(name, seconds, true), still = Hurts(name, seconds, false);
            TestContext.WriteLine($"{name}: over 4 gardens of {seconds:0} s, caught {careful} times when dodging and {still} when standing still");
            Assert.Less(careful, still * 0.5f);
        }

        /// <summary>Not a test of anything but wild numbers. What is fun is for the children to say.</summary>
        [Test]
        public void EveryBossCanBeBeatenAndNotTooSoon([ValueSource(nameof(Names))] string name)
        {
            RunContent only = Only(_content, name);
            // Whoever comes with the full game is only ever met with everything on offer.
            ItemSet open = FullGameNames.Contains(name) ? Burrow.EveryItem(only) : Burrow.FreeItems(only);
            // With 12, two gardens going the other way were enough to fail it.
            const int seeds = 24;
            int beaten = 0;
            var took = new List<float>();
            string hurts = "";
            for (ulong seed = 1; seed <= seeds; seed++)
            {
                using var run = new Run(only, seed, Run.FullLength, Assists.None, open);
                using var bot = new RunBot(run) { SeekGateAt = 300f };
                float woke = 0f;
                bot.PlayUntil(() =>
                {
                    if ((run.Events & RunEvents.BossWoke) != 0) woke = run.Clock;
                    return run.Phase == RunPhase.Over || run.BossBeaten;
                }, 900f);
                hurts += bot.Hurts + " ";
                if (!run.BossBeaten) continue;
                beaten++;
                took.Add(run.Clock - woke);
            }
            took.Sort();
            TestContext.WriteLine($"{name}: beaten in {beaten} of {seeds} gardens, in {string.Join("/", took.Select(t => $"{t:0}"))} s. Hurt by {hurts}");
            Assert.GreaterOrEqual(beaten, seeds / 2);
            Assert.Greater(took[took.Count / 2], 8f);
        }

        private int Hurts(string name, float seconds, bool dodges)
        {
            RunContent alone = Only(_content, name);
            alone.Enemies = Array.ConvertAll(_content.Enemies, Object.Instantiate);
            foreach (EnemyData enemy in alone.Enemies) enemy.Stats.Speed = 0.01f;
            alone.Map.Bosses[0].Stats.Health = 1e6f;
            alone.Tuning.Hearts = 1000;
            int hurts = 0, met = 0;
            for (ulong seed = 1; seed <= 20 && met < 4; seed++)
            {
                using var run = new Run(alone, seed, Run.FullLength);
                using var bot = new RunBot(run) { SeekGateAt = 0f };
                bot.PlayUntil(() => run.GateOpen, 60f);
                // In some gardens the crowd, which cannot move, stands in the way.
                if (!run.GateOpen) continue;
                met++;
                for (float t = 0f; t < seconds; t += Dt)
                {
                    if (run.Phase == RunPhase.Choosing) run.Choose(0);
                    run.Step(dodges ? bot.Think() : default, Dt);
                    if ((run.Events & RunEvents.Hurt) != 0) hurts++;
                }
            }
            Assert.AreEqual(4, met);
            return hurts;
        }

        /// <summary>A full game in which the seed has put this boss behind the gate.</summary>
        private Run Meets(string name)
        {
            for (ulong seed = 1; ; seed++)
            {
                var run = new Run(_content, seed, Run.FullLength, Assists.None, Burrow.EveryItem(_content));
                if (run.BossKind.name == name) return run;
                run.Dispose();
            }
        }

        private static HeightField Flat() => new HeightField(129, 1f, Allocator.Persistent);
    }
}
