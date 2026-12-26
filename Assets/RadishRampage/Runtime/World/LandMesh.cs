using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>
    /// The shape that is drawn for the ground. The lawn lies exactly on the height field that everybody walks on. A cliff
    /// is only near enough to it: its face is broken into chunks, and turf hangs over the top.
    /// </summary>
    public sealed class LandMesh
    {
        public const int Lawn = 0;
        public const int Walls = 1;
        /// <summary>How far the face of a cliff can be from where it really is.</summary>
        public const float Jolt = 0.42f;

        private const float WallSteepness = 1.3f;
        private const float LawnPicture = 32f;
        private const float CliffPicture = 8f;
        // The lawn is drawn this much further than the garden goes, so the camera never sees where it ends.
        private const float Beyond = 25f;
        // Pieces of a cliff face that are taller than this are broken in two.
        private const float TallestChunk = 1.9f;
        // A face can go round an edge that stays whole only if two thirds of that edge are short enough.
        private const float LongestWhole = 2.8f;
        // A steep patch that rises less than this is only a bump, and is drawn as ground.
        private const float LowestCliff = 1.6f;
        // Where a cliff runs out on a slope its edge goes down steeper than this, and no turf hangs there.
        private const float SteepestEdge = 0.7f;
        private const float LipOut = 0.3f;
        private const float LipDown = 0.18f;
        private const int LipParts = 3;

        private readonly HeightField _ground;
        private readonly float _rough;
        private readonly int _side;
        private readonly Vector3[] _points;
        private readonly Vector3[] _normals;
        private readonly float[] _heaps;
        private readonly Part[,] _parts;
        // Long edges that a cliff shares with the lawn. They stay whole, because the lawn's side of them is.
        private readonly HashSet<int2> _whole = new HashSet<int2>();
        // Where a cliff comes out of the ground.
        private readonly HashSet<int> _feet = new HashSet<int>();
        // Where the top edge of a cliff stops, because it runs out on a slope.
        private readonly HashSet<int> _ends = new HashSet<int>();

        /// <summary>
        /// How high the land may be drawn here. Near a wall that is as high as the wall, because its rocks and
        /// the turf along its top stick out of the ground that everybody walks on.
        /// </summary>
        public static float Top(in HeightField ground, float2 at)
        {
            const float reach = Jolt + 0.1f;
            float here = ground.Height(at);
            var east = new float2(reach, 0f);
            var north = new float2(0f, reach);
            var round = new float4(ground.Height(at + east), ground.Height(at - east), ground.Height(at + north), ground.Height(at - north));
            float highest = math.max(here, math.cmax(round));
            return highest - math.min(here, math.cmin(round)) > 2f * reach * WallSteepness ? highest : here;
        }

        /// <summary>One square piece of the garden, so that what is behind the camera is not drawn.</summary>
        private sealed class Part
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            // The lawn: where to look on the shade picture, 1 on top of a rock, and how much of a heap this is. Walls: metres
            // below the top and above the foot, and how the ground slopes there.
            public readonly List<Vector4> Places = new List<Vector4>();
            public readonly List<int>[] Triangles = { new List<int>(), new List<int>() };
            public readonly Dictionary<int, int> Points = new Dictionary<int, int>();
        }

        private struct Corner
        {
            // On the grid, or -1.
            public int Point;
            public float3 At;
            public float3 Shown;
            public float2 Tall;
            // Sideways part of the normal of the ground that it stands on.
            public float2 Slope;
        }

        /// <param name="parts">Along each side.</param>
        /// <param name="rough">1 for broken earth under ragged turf, down to 0 for a built wall with a straight edge.</param>
        public static Mesh[] Build(in HeightField ground, int parts, float rough) => new LandMesh(ground, parts, rough).Meshes();

        private LandMesh(in HeightField ground, int parts, float rough)
        {
            _ground = ground;
            _rough = rough;
            _side = ground.PointsPerSide;
            _points = new Vector3[_side * _side];
            _normals = new Vector3[_side * _side];
            _parts = new Part[parts, parts];
            for (int z = 0; z < parts; z++)
                for (int x = 0; x < parts; x++) _parts[z, x] = new Part();
            for (int z = 0, i = 0; z < _side; z++)
                for (int x = 0; x < _side; x++, i++)
                {
                    float2 p = ground.PointPosition(x, z) + new float2(Outward(x), Outward(z)) * Beyond;
                    _points[i] = new Vector3(p.x, ground.Heights[i], p.y);
                }

            // Ground too steep to climb is drawn as a cliff, so a wall never looks like a slope.
            var steep = new List<int3>();
            var gentle = new List<int3>();
            for (int z = 0; z < _side - 1; z++)
                for (int x = 0; x < _side - 1; x++)
                {
                    // Same diagonal as HeightField.Height.
                    int i = z * _side + x;
                    Sort(new int3(i, i + _side, i + 1), new float2(_points[i + 1].y - _points[i].y, _points[i + _side].y - _points[i].y));
                    Sort(new int3(i + 1, i + _side, i + _side + 1), new float2(_points[i + _side + 1].y - _points[i + _side].y, _points[i + _side + 1].y - _points[i + 1].y));
                }
            int[] rocks = Patches(steep);
            var rises = new Dictionary<int, float2>();
            foreach (int3 triangle in steep)
                for (int corner = 0; corner < 3; corner++)
                {
                    float height = _points[triangle[corner]].y;
                    float2 rise = rises.TryGetValue(rocks[triangle.x], out float2 known) ? known : height;
                    rises[rocks[triangle.x]] = new float2(math.min(rise.x, height), math.max(rise.y, height));
                }
            for (int i = steep.Count - 1; i >= 0; i--)
            {
                float2 rise = rises[rocks[steep[i].x]];
                if (rise.y - rise.x >= LowestCliff) continue;
                gentle.Add(steep[i]);
                steep.RemoveAt(i);
            }

            // A triangle with walls on all sides is part of the wall. As ground it would stick out of the cliff like a slab.
            // The other way round, one bit of wall in the middle of a slope would be a patch on it.
            MoveLoners(gentle, steep);
            MoveLoners(steep, gentle);

            foreach (int3 triangle in gentle) Join(triangle);
            for (int i = 0; i < _normals.Length; i++) _normals[i] = _normals[i].normalized;
            // The level top of a small heap is part of the heap.
            _heaps = Spread(Spread(Array.ConvertAll(_normals, normal => normal == Vector3.zero ? 0f : 1f - normal.y), math.max), math.min);
            Dictionary<int2, float2> tops = FindTops(steep, gentle);

            // The garden itself is the biggest piece of level ground. All the others are on top of something.
            int[] levels = Patches(gentle);
            int garden = gentle.GroupBy(triangle => levels[triangle.x]).OrderByDescending(level => level.Count()).First().Key;
            foreach (int3 triangle in gentle) AddLawn(triangle, levels[triangle.x] == garden ? 0f : 1f);
            foreach (int3 triangle in steep) Break(CornerAt(triangle.x), CornerAt(triangle.y), CornerAt(triangle.z), PartOf(triangle.x));
            HangTurf(tops);

            void Sort(int3 triangle, float2 climb)
            {
                // The outermost ring is pulled out so far that nothing there is steep.
                (math.length(climb) > WallSteepness * _ground.Spacing && !IsOutermost(triangle) ? steep : gentle).Add(triangle);
            }

            void Join(int3 triangle)
            {
                Vector3 normal = Vector3.Cross(_points[triangle.y] - _points[triangle.x], _points[triangle.z] - _points[triangle.x]);
                for (int corner = 0; corner < 3; corner++)
                {
                    int from = triangle[corner], to = triangle[(corner + 1) % 3];
                    _normals[from] += normal;
                    if (IsLong(_points[from], _points[to]) && Vector3.Distance(_points[from], _points[to]) < LongestWhole) _whole.Add(Edge(from, to));
                }
            }
        }

        /// <summary>Moves the triangles that share no edge with another one of their list.</summary>
        private static void MoveLoners(List<int3> from, List<int3> to)
        {
            var edges = new HashSet<int2>();
            foreach (int3 triangle in from)
                for (int corner = 0; corner < 3; corner++) edges.Add(new int2(triangle[corner], triangle[(corner + 1) % 3]));
            to.AddRange(from.Where(IsAlone));
            from.RemoveAll(IsAlone);

            // A neighbour goes along the same edge the other way.
            bool IsAlone(int3 triangle) => !edges.Contains(triangle.yx) && !edges.Contains(triangle.zy) && !edges.Contains(triangle.xz);
        }

        /// <summary>For every point, the most or the least of all that are near it.</summary>
        private float[] Spread(float[] from, Func<float, float, float> pick)
        {
            const int near = 2;
            var to = new float[from.Length];
            for (int z = 0; z < _side; z++)
                for (int x = 0; x < _side; x++)
                {
                    float found = from[z * _side + x];
                    for (int nearZ = math.max(0, z - near); nearZ <= math.min(_side - 1, z + near); nearZ++)
                        for (int nearX = math.max(0, x - near); nearX <= math.min(_side - 1, x + near); nearX++) found = pick(found, from[nearZ * _side + nearX]);
                    to[z * _side + x] = found;
                }
            return to;
        }

        /// <summary>Gives every point one number, which it shares with all the points that these triangles join it to.</summary>
        private int[] Patches(List<int3> triangles)
        {
            var patch = new int[_points.Length];
            for (int i = 0; i < patch.Length; i++) patch[i] = i;
            foreach (int3 triangle in triangles)
            {
                patch[First(triangle.y)] = First(triangle.x);
                patch[First(triangle.z)] = First(triangle.x);
            }
            for (int i = 0; i < patch.Length; i++) patch[i] = First(i);
            return patch;

            int First(int point)
            {
                while (patch[point] != point) point = patch[point] = patch[patch[point]];
                return point;
            }
        }

        private bool IsOutermost(int3 triangle)
        {
            for (int corner = 0; corner < 3; corner++)
                if (Outward(triangle[corner] % _side) != 0f || Outward(triangle[corner] / _side) != 0f) return true;
            return false;
        }

        private float Outward(int point) => point == 0 ? -1f : point == _side - 1 ? 1f : 0f;

        private Part PartOf(int point)
        {
            int parts = _parts.GetLength(0);
            return _parts[point / _side * parts / _side, point % _side * parts / _side];
        }

        private void AddLawn(int3 triangle, float raised)
        {
            Part part = PartOf(triangle.x);
            for (int corner = 0; corner < 3; corner++)
            {
                int point = triangle[corner];
                if (!part.Points.TryGetValue(point, out int index))
                {
                    part.Points[point] = index = part.Vertices.Count;
                    Vector3 at = _points[point];
                    part.Vertices.Add(at);
                    part.Normals.Add(_normals[point]);
                    part.Uvs.Add(new Vector2(at.x, at.z) / LawnPicture);
                    part.Places.Add(new Vector4(at.x, at.z, raised, _heaps[point]));
                }
                part.Triangles[Lawn].Add(index);
            }
        }

        /// <summary>A corner of a cliff that is also a corner of the grid. These stay where they are.</summary>
        private Corner CornerAt(int point)
        {
            int x = point % _side, z = point / _side;
            float top = float.MinValue, foot = float.MaxValue;
            for (int nearZ = math.max(0, z - 1); nearZ <= math.min(_side - 1, z + 1); nearZ++)
                for (int nearX = math.max(0, x - 1); nearX <= math.min(_side - 1, x + 1); nearX++)
                {
                    float height = _ground.Heights[nearZ * _side + nearX];
                    top = math.max(top, height);
                    foot = math.min(foot, height);
                }
            float3 at = _points[point];
            return new Corner { Point = point, At = at, Shown = at, Tall = new float2(top - at.y, _feet.Contains(point) ? 0f : at.y - foot), Slope = ((float3)_normals[point]).xz };
        }

        /// <summary>Halves every edge that is too long. An edge is shared, and always halved in the same place, so nothing gapes.</summary>
        private void Break(in Corner a, in Corner b, in Corner c, Part into)
        {
            bool ab = IsLong(a, b), bc = IsLong(b, c), ca = IsLong(c, a);
            if (!ab && !bc && !ca)
            {
                AddFace(a, b, c, into);
                return;
            }
            // Turned round until the first edge is a long one, and the last is only long when they all are.
            if (!ab || ca && !bc)
            {
                Break(b, c, a, into);
                return;
            }
            Corner middle = Middle(a, b);
            if (!bc)
            {
                Break(a, middle, c, into);
                Break(middle, b, c, into);
                return;
            }
            Corner side = Middle(b, c);
            Break(middle, b, side, into);
            if (!ca)
            {
                Break(a, middle, side, into);
                Break(a, side, c, into);
                return;
            }
            Corner last = Middle(c, a);
            Break(a, middle, last, into);
            Break(middle, side, last, into);
            Break(last, side, c, into);
        }

        private bool IsLong(in Corner a, in Corner b) => IsLong(a.At, b.At) && !(a.Point >= 0 && b.Point >= 0 && _whole.Contains(Edge(a.Point, b.Point)));

        private static bool IsLong(float3 a, float3 b) => math.distancesq(a, b) > TallestChunk * TallestChunk;

        private static int2 Edge(int a, int b) => new int2(math.min(a, b), math.max(a, b));

        private Corner Middle(in Corner a, in Corner b)
        {
            float3 at = (a.At + b.At) * 0.5f;
            // Mostly broad bulges, so that neighbours turn the same way and make one big face, and a little of its own.
            float3 near = math.round(at * 32f) / 32f;
            var bulge = new float3(noise.snoise(near * 0.36f), noise.snoise(near * 0.36f + 50f) * 0.6f, noise.snoise(near * 0.36f - 50f));
            return new Corner { Point = -1, At = at, Shown = at + (bulge + (Dice(near) - 0.5f) * 0.16f) * (Jolt * _rough), Tall = (a.Tall + b.Tall) * 0.5f, Slope = (a.Slope + b.Slope) * 0.5f };
        }

        /// <summary>Three numbers from 0 to 1 that are always the same for one place.</summary>
        private static float3 Dice(float3 at)
        {
            uint dice = math.hash(new int3(math.round(at * 32f)));
            return new float3(dice & 1023, dice >> 10 & 1023, dice >> 20 & 1023) / 1023f;
        }

        private static void AddFace(in Corner a, in Corner b, in Corner c, Part into)
        {
            float3 across = math.cross(b.Shown - a.Shown, c.Shown - a.Shown);
            float longest = math.max(math.distancesq(a.Shown, b.Shown), math.max(math.distancesq(b.Shown, c.Shown), math.distancesq(c.Shown, a.Shown)));
            // A face as thin as a needle is lit like the cliff behind it. With a light of its own it would look like a slit.
            float3 normal = math.normalize(math.lerp(math.normalize(math.cross(b.At - a.At, c.At - a.At)), math.normalize(across), math.smoothstep(0.15f, 0.4f, math.length(across) / longest)));
            bool facesAlongX = math.abs(normal.x) > math.abs(normal.z);
            Add(a);
            Add(b);
            Add(c);

            void Add(in Corner corner)
            {
                into.Triangles[Walls].Add(into.Vertices.Count);
                into.Vertices.Add(corner.Shown);
                into.Normals.Add(normal);
                into.Uvs.Add(new Vector2(facesAlongX ? corner.Shown.z : corner.Shown.x, corner.Shown.y) / CliffPicture);
                into.Places.Add(new Vector4(corner.Tall.x, corner.Tall.y, corner.Slope.x, corner.Slope.y));
            }
        }

        /// <summary>The top edges of the cliffs, and which way is out from each point on them. The other edges are feet.</summary>
        private Dictionary<int2, float2> FindTops(List<int3> steep, List<int3> gentle)
        {
            var edges = new Dictionary<int2, int>();
            foreach (int3 wall in steep)
                for (int corner = 0; corner < 3; corner++) edges[new int2(wall[corner], wall[(corner + 1) % 3])] = wall[(corner + 2) % 3];

            var tops = new Dictionary<int2, float2>();
            var others = new List<int2>();
            foreach (int3 lawn in gentle)
                for (int corner = 0; corner < 3; corner++)
                {
                    int from = lawn[corner], to = lawn[(corner + 1) % 3];
                    // The two share an edge, and each goes round its own way.
                    if (!edges.TryGetValue(new int2(to, from), out int below)) continue;
                    _feet.Add(from);
                    _feet.Add(to);
                    float2 along = ((float3)(_points[to] - _points[from])).xz;
                    if (_points[below].y > math.min(_points[from].y, _points[to].y) - 1f || math.abs(_points[to].y - _points[from].y) > SteepestEdge * math.length(along))
                        others.Add(new int2(from, to));
                    else
                        tops.Add(new int2(from, to), math.normalize(new float2(-along.y, along.x)));
                }
            // One edge starts where the last one stopped, except at the two ends. There the cliff fades out like at its foot.
            var points = new HashSet<int>(tops.Keys.Select(top => top.x));
            _ends.UnionWith(points);
            _ends.SymmetricExceptWith(tops.Keys.Select(top => top.y));
            points.UnionWith(_ends);
            // Not where the edge only goes up or down a step, and then on.
            foreach (int2 step in others)
                if (points.Contains(step.x) && points.Contains(step.y))
                {
                    _ends.Remove(step.x);
                    _ends.Remove(step.y);
                }
            foreach (int2 top in tops.Keys)
            {
                if (!_ends.Contains(top.x)) _feet.Remove(top.x);
                if (!_ends.Contains(top.y)) _feet.Remove(top.y);
            }
            return tops;
        }

        /// <summary>Turf that hangs over the top edge of every cliff, a little further here than there.</summary>
        private void HangTurf(Dictionary<int2, float2> tops)
        {
            var out_ = new Dictionary<int, float2>();
            foreach ((int2 top, float2 away) in tops)
            {
                out_[top.x] = out_.GetValueOrDefault(top.x) + away;
                out_[top.y] = out_.GetValueOrDefault(top.y) + away;
            }

            foreach (int2 top in tops.Keys)
            {
                Part part = PartOf(top.x);
                float3 from = _points[top.x], to = _points[top.y];
                float2 fromOut = Reach(top.x), toOut = Reach(top.y);
                for (int i = 0; i < LipParts; i++)
                {
                    float s = i / (float)LipParts, t = (i + 1f) / LipParts;
                    float3 a = math.lerp(from, to, s), b = math.lerp(from, to, t);
                    float2 aOut = math.lerp(fromOut, toOut, s), bOut = math.lerp(fromOut, toOut, t);
                    float3 aLip = Lip(a, aOut), bLip = Lip(b, bOut);
                    Quad(part, b, a, aLip, bLip, bOut, aOut, 0f, LipOut);
                    Quad(part, bLip, aLip, Hem(aLip, aOut), Hem(bLip, bOut), bOut, aOut, LipOut, LipOut + LipDown);
                }
            }

            // Next to nothing at the ends, or the turf would stop like a cut plank.
            float2 Reach(int point) => math.normalizesafe(out_[point]) * (_ends.Contains(point) ? 0.05f * LipOut : LipOut);
            float3 Lip(float3 at, float2 way)
            {
                float further = 0.7f + Dice(at).x * 0.9f * _rough;
                return at + new float3(way.x * further, -0.04f, way.y * further);
            }

            float3 Hem(float3 lip, float2 way) =>
                lip + new float3(way.x * -0.3f * _rough, (-LipDown - Dice(lip).y * 0.38f * _rough) * math.length(way) / LipOut, way.y * -0.3f * _rough);
        }

        private static void Quad(Part part, float3 a, float3 b, float3 c, float3 d, float2 aOut, float2 bOut, float near, float far)
        {
            float3 normal = math.normalize(math.cross(b - a, c - a) + math.cross(c - a, d - a));
            // The shade picture is looked up a step back from the edge, on the lawn that the turf belongs to.
            float2 aBack = a.xz - aOut / LipOut * (near + 0.6f), bBack = b.xz - bOut / LipOut * (near + 0.6f);
            int first = part.Vertices.Count;
            Add(a, aBack, near);
            Add(b, bBack, near);
            Add(c, bBack, far);
            Add(d, aBack, far);
            part.Triangles[Lawn].AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });

            void Add(float3 at, float2 back, float down)
            {
                part.Vertices.Add(at);
                part.Normals.Add(normal);
                // Laid out flat, so that the grass is not stretched down the side.
                part.Uvs.Add((back + math.normalizesafe(at.xz - back) * (0.6f + down)) / LawnPicture);
                part.Places.Add(new Vector4(back.x, back.y, 1f, 0f));
            }
        }

        private Mesh[] Meshes()
        {
            var meshes = new List<Mesh>();
            foreach (Part part in _parts)
            {
                var mesh = new Mesh { name = "Land", indexFormat = part.Vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(part.Vertices);
                mesh.SetNormals(part.Normals);
                mesh.SetUVs(0, part.Uvs);
                mesh.SetUVs(1, part.Places);
                mesh.subMeshCount = 2;
                mesh.SetTriangles(part.Triangles[Lawn], Lawn);
                mesh.SetTriangles(part.Triangles[Walls], Walls);
                meshes.Add(mesh);
            }
            return meshes.ToArray();
        }
    }
}
