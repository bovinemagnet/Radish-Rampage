using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.EditorTools;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    /// <summary>The ground that is drawn has to be the ground that everybody walks on, on every map.</summary>
    public class LandMeshTests
    {
        [Test]
        public void TheGroundIsDrawnWhereItIsAndACliffHasNoGapsInIt([Values(0, 1, 2)] int kind, [Values(4242ul, 7ul, 90125ul)] ulong seed)
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            using var run = new Run(content, seed, Run.FullLength, map: content.Maps.ElementAt(kind));
            HeightField ground = run.Map.Ground;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            Mesh[] parts = LandMesh.Build(ground, 5, 1f);
            long made = clock.ElapsedMilliseconds;
            Object.DestroyImmediate(LandShade.Paint(ground, new Vector3(0.4f, 1f, 0.3f)));
            long shaded = clock.ElapsedMilliseconds - made;

            var drawn = new HashSet<(int, int, int)>();
            // Along a crack, an edge would belong to one face only. The top and the foot of a cliff belong to the lawn as well.
            var edges = new Dictionary<((int, int, int), (int, int, int)), int>();
            foreach (Mesh part in parts)
            {
                Vector3[] vertices = part.vertices;
                foreach (Vector3 vertex in vertices) drawn.Add(Key(vertex));
                foreach (int skin in new[] { LandMesh.Lawn, LandMesh.Walls })
                {
                    int[] triangles = part.GetTriangles(skin);
                    for (int i = 0; i < triangles.Length; i++)
                    {
                        Vector3 a = vertices[triangles[i]], b = vertices[triangles[i % 3 == 2 ? i - 2 : i + 1]];
                        // Far behind the fence nobody looks for a crack.
                        if (Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(a.z)) > ground.HalfSize - 1.5f) continue;
                        (int, int, int) from = Key(a), to = Key(b);
                        var edge = from.CompareTo(to) < 0 ? (from, to) : (to, from);
                        edges[edge] = edges.GetValueOrDefault(edge) + (skin == LandMesh.Walls ? 100 : 1);
                    }
                }
            }

            TestContext.WriteLine($"{parts.Sum(part => part.GetTriangles(0).Length) / 3} triangles of lawn, {parts.Sum(part => part.GetTriangles(1).Length) / 3} of wall, made in {made} ms, shaded in {shaded} ms");
            foreach (Mesh part in parts) Object.DestroyImmediate(part);
            int side = ground.PointsPerSide;
            for (int i = 0; i < side * side; i++)
            {
                int x = i % side, z = i / side;
                if (x == 0 || z == 0 || x == side - 1 || z == side - 1) continue;
                Unity.Mathematics.float2 at = ground.PointPosition(x, z);
                Assert.IsTrue(drawn.Contains(Key(new Vector3(at.x, ground.Heights[i], at.y))), $"{x} {z}");
            }
            Assert.AreEqual(0, edges.Count(edge => edge.Value == 100));
        }

        /// <summary>The rocks and the turf of a cliff stick out of the ground that everybody walks on. A wall that hides Radish has to fade all the same.</summary>
        [Test]
        public void WhatIsDrawnInFrontOfRadishIsKnownToHideHer([Values(0, 1, 2)] int kind)
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            MapData map = content.Maps.ElementAt(kind);
            using var run = new Run(content, 4242, Run.FullLength, map: map);
            HeightField ground = run.Map.Ground;
            MeshCollider[] solids = LandMesh.Build(ground, 5, map.Look.Rough).Select(mesh =>
            {
                var solid = new GameObject("Solid land").AddComponent<MeshCollider>();
                solid.sharedMesh = mesh;
                return solid;
            }).ToArray();
            Physics.SyncTransforms();

            var dice = new Unity.Mathematics.Random(77);
            int covered = 0, missed = 0, clear = 0, wrong = 0;
            for (int view = 0; view < 20000; view++)
            {
                float2 place = dice.NextFloat2(-56f, 56f);
                if (math.length(ground.Gradient(place)) > 1.1f) continue;
                var feet = new float3(place.x, ground.Height(place), place.y);
                CameraOrbit orbit = CameraOrbit.Default;
                orbit.Yaw = dice.NextFloat(2f * math.PI);
                math.sincos(orbit.Pitch, out float up, out float along);
                float3 focus = feet + new float3(0f, 1.4f, 0f);
                float3 eye = focus + new float3(-orbit.Forward.x * along, up, -orbit.Forward.y * along) * orbit.Distance;
                eye.y = math.max(eye.y + CameraOrbit.Climb(ground, focus, eye, float2.zero) * dice.NextFloat(), ground.Height(eye.xz) + 0.8f);

                int parts = 0;
                // From her chest to her ears. Paws behind the brow of a hill are only natural.
                for (float high = 0.5f; high < 1.2f; high += 0.3f) if (Physics.Linecast(eye, feet + new float3(0f, high, 0f))) parts++;
                bool hides = CameraOrbit.Hides(ground, feet, eye);
                if (parts == 0) { clear++; if (hides) wrong++; }
                else { covered++; if (!hides) missed++; }
            }

            foreach (MeshCollider solid in solids)
            {
                Object.DestroyImmediate(solid.sharedMesh);
                Object.DestroyImmediate(solid.gameObject);
            }
            TestContext.WriteLine($"covered {covered} times, missed {missed}; in the clear {clear} times, faded for nothing {wrong}");
            Assert.Greater(covered, 500);
            Assert.Less(missed, covered * 0.01f, "hidden, and the wall does not fade");
            Assert.Less(wrong, clear * 0.05f, "a wall fades that hides nothing");
        }

        /// <summary>Where a cliff runs out on a slope its edge goes steeply down, and turf there would stick out like a slab.</summary>
        [Test]
        public void TurfHangsOnlyFromAnEdgeThatIsNearlyLevel([Values(0, 1, 2)] int kind, [Values(4242ul, 77ul)] ulong seed)
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            using var run = new Run(content, seed, Run.FullLength, map: content.Maps.ElementAt(kind));
            Mesh[] parts = LandMesh.Build(run.Map.Ground, 5, 1f);
            int turf = 0;
            float steepest = 0f;
            foreach (Mesh part in parts)
            {
                Vector3[] vertices = part.vertices;
                var places = new List<Vector4>();
                part.GetUVs(1, places);
                int[] lawn = part.GetTriangles(LandMesh.Lawn);
                for (int i = 0; i < lawn.Length; i += 3)
                {
                    // Only turf looks up its shade somewhere else than where it is.
                    Vector3 a = vertices[lawn[i]], b = vertices[lawn[i + 1]];
                    if (Mathf.Abs(places[lawn[i]].x - a.x) + Mathf.Abs(places[lawn[i]].y - a.z) < 0.01f || lawn[i + 1] != lawn[i] + 1) continue;
                    // Every second piece is a hem, which hangs from the piece before it and not from the ground.
                    if (turf++ % 2 == 1) continue;
                    steepest = Mathf.Max(steepest, Mathf.Abs(a.y - b.y) / new Vector2(a.x - b.x, a.z - b.z).magnitude);
                }
                Object.DestroyImmediate(part);
            }
            TestContext.WriteLine($"{turf} pieces of turf, the steepest {steepest:0.00}");
            Assert.Greater(turf, 100);
            Assert.Less(steepest, 0.71f);
        }

        /// <summary>Cut off straight, a low bank on the side of a mound would look like a poster that was stuck on it.</summary>
        [Test]
        public void ACliffFadesIntoTheGroundWhereItRunsOut([Values(0, 1, 2)] int kind, [Values(4242ul, 77ul)] ulong seed)
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            using var run = new Run(content, seed, Run.FullLength, map: content.Maps.ElementAt(kind));
            var turf = new List<(int, int, int)>();
            var bareWalls = new HashSet<(int, int, int)>();
            foreach (Mesh part in LandMesh.Build(run.Map.Ground, 5, 1f))
            {
                Vector3[] vertices = part.vertices;
                var places = new List<Vector4>();
                part.GetUVs(1, places);
                int[] lawn = part.GetTriangles(LandMesh.Lawn);
                for (int i = 0, pieces = 0; i < lawn.Length; i += 3)
                {
                    Vector3 a = vertices[lawn[i]];
                    if (Mathf.Abs(places[lawn[i]].x - a.x) + Mathf.Abs(places[lawn[i]].y - a.z) < 0.01f || lawn[i + 1] != lawn[i] + 1) continue;
                    if (pieces++ % 2 == 1) continue;
                    turf.Add(Key(a));
                    turf.Add(Key(vertices[lawn[i + 1]]));
                }
                foreach (int corner in part.GetTriangles(LandMesh.Walls))
                    if (places[corner].y > 0f) bareWalls.Add(Key(vertices[corner]));
                Object.DestroyImmediate(part);
            }
            // Turf goes on from piece to piece, so a point that only one piece has is where it stops. If more begins right
            // beside it, that is only a step in the edge of a cliff that goes on.
            var stops = turf.GroupBy(point => point).Where(point => point.Count() == 1).Select(point => point.Key).ToList();
            float beside = Key(new Vector3(run.Map.Ground.Spacing * 1.5f, 0f)).Item1;
            var ends = stops.Where(stop => !stops.Any(other => other != stop && Mathf.Abs(other.Item1 - stop.Item1) < beside && Mathf.Abs(other.Item3 - stop.Item3) < beside)).ToList();
            TestContext.WriteLine($"{ends.Count} ends and {stops.Count - ends.Count} beside another");
            Assert.Greater(ends.Count, 0);
            Assert.AreEqual(0, ends.Count(bareWalls.Contains));
        }

        /// <summary>
        /// A level triangle half-way up a cliff would be drawn as a slab of lawn that sticks out of it, and a steep one in the
        /// middle of a slope as a patch of cliff.
        /// </summary>
        [Test]
        public void NoCliffHasAScrapOfLawnInItNorTheLawnAScrapOfCliff([Values(0, 1, 2)] int kind, [Values(4242ul, 77ul)] ulong seed)
        {
            var content = AssetDatabase.LoadAssetAtPath<RunContent>(ContentBuilder.ContentPath);
            using var run = new Run(content, seed, Run.FullLength, map: content.Maps.ElementAt(kind));
            var lawns = new List<(int, int, int)[]>();
            foreach (Mesh part in LandMesh.Build(run.Map.Ground, 5, 1f))
            {
                Vector3[] vertices = part.vertices;
                var places = new List<Vector4>();
                part.GetUVs(1, places);
                int[] lawn = part.GetTriangles(LandMesh.Lawn);
                for (int i = 0; i < lawn.Length; i += 3)
                {
                    // Only turf looks up its shade somewhere else than where it is.
                    Vector3 a = vertices[lawn[i]];
                    if (Mathf.Abs(places[lawn[i]].x - a.x) + Mathf.Abs(places[lawn[i]].y - a.z) > 0.01f) continue;
                    lawns.Add(new[] { Key(a), Key(vertices[lawn[i + 1]]), Key(vertices[lawn[i + 2]]) });
                }
                Object.DestroyImmediate(part);
            }
            var edges = new HashSet<((int, int, int), (int, int, int))>();
            foreach ((int, int, int)[] lawn in lawns)
                for (int i = 0; i < 3; i++) edges.Add((lawn[i], lawn[(i + 1) % 3]));
            // A neighbour goes along the same edge the other way.
            int alone = lawns.Count(lawn => Enumerable.Range(0, 3).All(i => !edges.Contains((lawn[(i + 1) % 3], lawn[i]))));
            TestContext.WriteLine($"{alone} of {lawns.Count} triangles of lawn stand alone");
            Assert.AreEqual(0, alone);

            // Where the lawn stops, one edge leads to the next. A hole in it for one triangle has three.
            var rims = edges.Where(edge => !edges.Contains((edge.Item2, edge.Item1))).ToLookup(edge => edge.Item1, edge => edge.Item2);
            int holes = rims.Sum(rim => rim.Sum(second => rims[second].Count(third => rims[third].Contains(rim.Key)))) / 3;
            Assert.AreEqual(0, holes, "holes with a scrap of cliff in them");
        }

        private static (int, int, int) Key(Vector3 at) => (Mathf.RoundToInt(at.x * 500f), Mathf.RoundToInt(at.y * 500f), Mathf.RoundToInt(at.z * 500f));
    }
}
