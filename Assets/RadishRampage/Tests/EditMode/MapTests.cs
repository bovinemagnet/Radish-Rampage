using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEditor;

namespace RadishRampage.Tests
{
    public class MapTests
    {
        private const string Home = "........\n........\n........\n...r....\n........\n........\n........\n........";
        private const string Hill = "........\n.123321.\n.24s542.\n.3566g3.\n.356653.\n.2455c2.\n.123321.\n........";
        private const string Rocks = "........\n.#..c.#.\n...#....\n....s...\n.#....#.\n...#g...\n.#....#.\n........";

        internal static IEnumerable<string> Titles => Content.Maps.Select(map => map.Title);
        internal static IEnumerable<string> FullGameTitles => Content.FullGameMaps.Select(map => map.Title);
        private static RunContent Content => AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);

        internal static MapData Called(string title) => Content.Maps.Single(map => map.Title == title);

        private static MapPiece Read(string drawing, bool isStart = false)
        {
            Assert.IsTrue(MapPiece.TryRead(drawing, isStart, out MapPiece piece, out string problem), problem);
            return piece;
        }

        [Test]
        public void NorthIsAtTheTopAndMarksTakeTheHeightAroundThem()
        {
            MapPiece hill = Read(Hill);
            Assert.AreEqual(1, hill.LevelAt(1, 6));
            Assert.AreEqual('s', hill.TileAt(3, 5));
            // 4, 5, 3 and 6 around it: four and a half, rounded up.
            Assert.AreEqual(5, hill.LevelAt(3, 5));
        }

        [TestCase("too short", "needs 8 lines")]
        [TestCase("........\n........\n..?.....\n........\n........\n........\n........\n........", "line 3 has a '?'")]
        [TestCase("...#....\n........\n........\n........\n........\n........\n........\n........", "at the edge")]
        [TestCase("........\n........\n..c.....\n....s...\n........\n........\n........\n........", "at least one 'g'")]
        [TestCase("........\n..##....\n.#c#....\n..##.s..\n.....g..\n........\n........\n........", "cannot be walked to")]
        [TestCase("........\n.555555.\n.555555.\n.55c555.\n.55s5g5.\n.555555.\n.555555.\n........", "cannot be walked to")]
        [TestCase("........\n.####...\n.###..s.\n.##..##.\n.c..###.\n...####.\n.g.##...\n........", "line 7, character 6 cannot be walked to when the fence")]
        public void AMistakeInADrawingIsExplained(string drawing, string expected)
        {
            Assert.IsFalse(MapPiece.TryRead(drawing, false, out _, out string problem));
            StringAssert.Contains(expected, problem);
        }

        [Test]
        public void G4_TheSameSeedGivesTheSameMapOnEveryPhone()
        {
            MapPiece[] pieces = { Read(Hill), Read(Rocks) };
            MapLayout map = MapLayout.Build(Read(Home, true), pieces, 42);
            Assert.AreEqual(map.Fingerprint(), MapLayout.Build(Read(Home, true), pieces, 42).Fingerprint());

            // Written down once. Whole numbers cannot round differently on another phone, so this only
            // changes if someone changes how maps are built, which would break every shared seed.
            Assert.AreEqual(GoldenFingerprint, map.Fingerprint());
        }

        private const ulong GoldenFingerprint = 3662830428000017991UL;

        [Test]
        public void DifferentSeedsGiveDifferentMaps()
        {
            MapPiece[] pieces = { Read(Hill), Read(Rocks) };
            var seen = new HashSet<ulong>();
            for (ulong seed = 0; seed < 50; seed++) seen.Add(MapLayout.Build(Read(Home, true), pieces, seed).Fingerprint());
            Assert.AreEqual(50, seen.Count);
        }

        [Test]
        public void NoTwoMapsEverLayASeedOutAlike()
        {
            // A saved run finds its way back to its own map by this.
            var seen = new HashSet<ulong>();
            foreach (MapData map in Content.Maps)
                for (ulong seed = 0; seed < 200; seed++) Assert.IsTrue(seen.Add(map.Lay(seed).Fingerprint()), $"{map.Title}, seed {seed}");
        }

        [Test]
        public void TheCrowdCanReachRadishWhereverSheCanStand([ValueSource(nameof(Titles))] string title)
        {
            MapData data = Called(title);
            var hidingPlaces = new List<string>();
            int tried = 0;
            for (ulong seed = 0; seed < 8; seed++)
            {
                using var map = new GardenMap(data.Lay(seed));
                using var flow = new FlowField(map.Ground, SwarmTuning.Default.MaxClimb, Allocator.Persistent);
                for (float z = -61f; z <= 61f; z += 1f)
                {
                    for (float x = -61f; x <= 61f; x += 1f)
                    {
                        var radish = new float2(x, z);
                        bool canStand = math.length(map.Ground.Gradient(radish)) <= RabbitTuning.Default.MaxClimb
                                        && !map.TryFindWayOff(new float3(x, map.Ground.Height(radish), z), out _);
                        // Open ground is easy. Only the awkward corners are worth the time.
                        if (!canStand || !flow.IsBlocked(flow.CellAt(radish))) continue;
                        tried++;
                        if (!WalksTo(radish, map, flow)) hidingPlaces.Add($"seed {seed} at {x}, {z}");
                    }
                }
            }
            Assert.Greater(tried, 100);
            Assert.IsEmpty(hidingPlaces, $"{hidingPlaces.Count} of {tried}");
        }

        private static bool WalksTo(float2 radish, GardenMap map, in FlowField flow)
        {
            flow.Aim(map.NearestReachable(radish)).Run();
            float2 enemy = map.Start, velocity = default;
            for (float t = 0f; t < 60f; t += 0.05f)
            {
                if (math.distance(enemy, radish) < SwarmTuning.Default.Reach) return true;
                velocity = flow.DirectionFrom(enemy, radish) * 5f;
                enemy = GroundWalk.Step(map.Ground, enemy, ref velocity, SwarmTuning.Default.MaxClimb, 0.05f);
            }
            return false;
        }

        /// <summary>The real content with a second map, which has fewer pieces and grows only leeks.</summary>
        private static RunContent WithLeekPatch(out MapData patch)
        {
            RunContent content = UnityEngine.Object.Instantiate(Content);
            content.Enemies = System.Array.ConvertAll(content.Enemies, UnityEngine.Object.Instantiate);
            EnemyData leek = content.Enemies.Single(enemy => enemy.Title == "Leek");
            leek.FirstSeen = 0f;
            patch = UnityEngine.Object.Instantiate(content.Map);
            patch.Title = "The Leek Patch";
            patch.Pieces = content.Map.Pieces.Take(4).ToArray();
            patch.Enemies = new[] { leek };
            content.FullGameMaps = new[] { patch };
            return content;
        }

        [Test]
        public void OnlyWhatGrowsOnAMapComesOutOfIt()
        {
            RunContent content = WithLeekPatch(out MapData patch);
            int leek = System.Array.FindIndex(content.Enemies, enemy => enemy.Title == "Leek");
            using var home = new Run(content, 3, Run.FullLength);
            Assert.AreSame(content.Map, home.MapKind, "nobody asked for another map");
            using var away = new Run(content, 3, Run.FullLength, Assists.None, Burrow.EveryItem(content), patch);
            Assert.AreSame(patch, away.MapKind);
            Assert.AreNotEqual(home.Map.Fingerprint, away.Map.Fingerprint);

            using var bot = new RunBot(away);
            bot.PlayUntil(() => away.Clock > 20f, 30f);
            Assert.Greater(away.Swarm.Count, 0);
            for (int i = 0; i < away.Swarm.Count; i++) Assert.AreEqual(leek, away.Swarm.Kinds[i]);
        }

        [Test]
        public void ASavedRunGoesBackToItsOwnMap()
        {
            RunContent content = WithLeekPatch(out MapData patch);
            foreach (MapData map in content.Maps)
            {
                using var run = new Run(content, 5, Run.FullLength, Assists.None, Burrow.EveryItem(content), map);
                using Run back = Run.Load(content, run.Save());
                Assert.AreSame(map, back.MapKind);
                Assert.AreSame(run.BossKind, back.BossKind);
            }

            using var gone = new Run(content, 5, Run.FullLength, Assists.None, Burrow.EveryItem(content), patch);
            byte[] saved = gone.Save();
            content.FullGameMaps = new MapData[0];
            Assert.IsNull(Run.Load(content, saved), "its map is no longer in the game");
        }

        [Test]
        public void G5_G7_EverythingCanBeReachedOnAThousandGeneratedMaps([ValueSource(nameof(Titles))] string title)
        {
            MapData data = Called(title);
            for (ulong seed = 0; seed < 1000; seed++)
            {
                using var map = new GardenMap(data.Lay(seed));
                Assert.GreaterOrEqual(map.Chests.Length, 8);
                Assert.GreaterOrEqual(map.Shrines.Length, 3);
                Assert.Greater(math.distance(map.Gate, map.Start), 40f, $"seed {seed}");
                foreach (float2 place in map.Chests.Concat(map.Shrines).Append(map.Gate))
                    Assert.IsFalse(map.IsOutOfReach(place), $"seed {seed}, {place}");
            }
        }
    }
}
