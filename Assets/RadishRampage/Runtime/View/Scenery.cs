using System;
using System.Collections.Generic;
using System.Linq;
using RadishRampage.Rules;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>Grass, flowers and stones, the fence and what stands behind it, in the shapes that the map gives them. Only for looks: nothing here can be bumped into.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class Scenery : MonoBehaviour
    {
        private const ulong LooksStream = 9000;
        private const int Flowers = 170;
        private const int Stones = 150;
        // Plants grow in clumps this big, and this far across.
        private const int TuftClump = 7;
        private const float TuftClumpWidth = 2.2f;
        private const int Clump = 6;
        private const float ClumpWidth = 3f;
        // Ground beside something this much higher is the foot of a cliff, where no mower gets to the grass.
        private const float Cliff = 1.5f;
        private const float DeepestDrop = 1.1f;
        // Just behind the lip of the bank round the edge.
        private const float FenceInset = 3.3f;
        private const float PanelWidth = 3f;
        // Two rows, behind the fence. The second is off the edge of the map.
        private const float TreesApart = 6.5f;
        private const float TreeInset = -0.5f;
        private const float FarTreesApart = 9f;
        private const float FarTreeInset = -10f;
        // A tree nearer the camera than Radish, or just behind her, would only be in the way. It shrinks to nothing.
        private const float TreeBehindHer = 1.5f;
        private const float TreeGrowsOver = 4f;
        // Beyond this a tuft of grass is a few dots, and it has shrunk away before that.
        private const float TuftsSeenWithin = 40f;
        private const float PlantsSeenWithin = 60f;
        private const float ShrinksOver = 10f;
        // Right by the camera a flower would be as big as she is.
        private const float PlantsTooNear = 1.6f;
        private const float FenceSeenWithin = 150f;

        [SerializeField] private RunDriver _driver;
        [SerializeField] private HillWorld _world;
        [SerializeField] private Camera _camera;

        // Tufts, three kinds of flowers, and stones.
        private readonly NativeArray<Matrix4x4>[] _small = new NativeArray<Matrix4x4>[5];
        private readonly List<Matrix4x4> _trees = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _otherTrees = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _panels = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _seen = new List<Matrix4x4>();
        private readonly Sight _sight = new Sight();
        private List<Matrix4x4>[] _behind = Array.Empty<List<Matrix4x4>>();
        private NativeArray<Matrix4x4> _picked;
        private NativeArray<Plane> _planes;
        private NativeReference<int> _pickedCount;
        private float _fence;

        private void Start()
        {
            _planes = new NativeArray<Plane>(_sight.Planes, Allocator.Persistent);
            _pickedCount = new NativeReference<int>(Allocator.Persistent);
            _driver.RunStarted += Plant;
            Plant();
        }

        private void OnDestroy()
        {
            _driver.RunStarted -= Plant;
            PullUp();
            if (_planes.IsCreated) _planes.Dispose();
            if (_pickedCount.IsCreated) _pickedCount.Dispose();
        }

        private void PullUp()
        {
            foreach (NativeArray<Matrix4x4> plants in _small)
                if (plants.IsCreated) plants.Dispose();
            if (_picked.IsCreated) _picked.Dispose();
        }

        private void Plant()
        {
            HeightField ground = _driver.Run.Map.Ground;
            var random = new SeededRandom(_driver.Run.Seed, LooksStream);
            List<float2> feet = CliffFeet(ground);
            MapLook look = _driver.Run.MapKind.Look;
            PullUp();
            _small[0] = Scatter(look.Tufts, TuftClump, TuftClumpWidth, ground, ref random, feet, 5);
            for (int i = 1; i < 4; i++) _small[i] = Scatter(Flowers, Clump, ClumpWidth, ground, ref random, feet, 3);
            _small[4] = Scatter(Stones, 1, 0.5f, ground, ref random, feet, 10);
            _picked = new NativeArray<Matrix4x4>(_small.Max(plants => plants.Length), Allocator.Persistent);
            _world.Dim(_small.Skip(1).SelectMany(plants => plants));

            _fence = ground.HalfSize - FenceInset;
            _panels.Clear();
            int panels = (int)(_fence * 2f / PanelWidth);
            float width = _fence * 2f / panels;
            for (int i = 0; i < panels; i++)
                for (int side = 0; side < 4; side++)
                    AddPanel(ground, OnSide(side, -_fence + i * width, _fence), OnSide(side, -_fence + (i + 1) * width, _fence));

            _behind = Array.ConvertAll(look.Behind, _ => new List<Matrix4x4>());
            _trees.Clear();
            _otherTrees.Clear();
            PlantRow(ground, TreeInset, TreesApart, true, ref random);
            PlantRow(ground, FarTreeInset, FarTreesApart, false, ref random);
        }

        /// <summary>A place on one of the four sides. Going along from low to high, the garden is always on the left.</summary>
        private static float2 OnSide(int side, float along, float outwards) => side switch
        {
            0 => new float2(along, -outwards),
            1 => new float2(outwards, along),
            2 => new float2(-along, outwards),
            _ => new float2(-outwards, -along)
        };

        /// <summary>A panel leans along with the ground but its posts stay upright, as a real fence does on a slope.</summary>
        private void AddPanel(in HeightField ground, float2 from, float2 to)
        {
            float low = ground.Height(from), high = ground.Height(to);
            float2 middle = (from + to) * 0.5f, along = (to - from) / PanelWidth, inwards = math.normalize(new float2(-along.y, along.x));
            var place = Matrix4x4.identity;
            // Its left is along the side, because it faces the garden.
            place.SetColumn(0, new Vector4(-along.x, (low - high) / PanelWidth, -along.y, 0f));
            place.SetColumn(2, new Vector4(inwards.x, 0f, inwards.y, 0f));
            place.SetColumn(3, new Vector4(middle.x, (low + high) * 0.5f - 0.06f, middle.y, 1f));
            _panels.Add(place);
        }

        private void PlantRow(in HeightField ground, float inset, float apart, bool near, ref SeededRandom random)
        {
            float outwards = ground.HalfSize - inset;
            int each = (int)(outwards * 2f / apart);
            for (int i = 0; i < each * 4; i++)
            {
                float2 at = OnSide(i / each, -outwards + (i % each + 0.2f + random.NextInt(60) * 0.01f) * apart, outwards + (random.NextInt(200) - 100) * 0.012f);
                int kind = random.NextInt(near ? 6 : 4);
                float size = (near ? 0.75f : 1.1f) + random.NextInt(45) * 0.01f, turn = random.NextInt(360);
                List<Matrix4x4> into = kind == 0 ? _otherTrees : _trees;
                if (kind >= 4 && _behind.Length > 0)
                {
                    into = _behind[random.NextInt(_behind.Length)];
                    // These have a front, which looks towards the garden, more or less.
                    size = 0.9f + random.NextInt(25) * 0.01f;
                    turn = i / each * -90f + random.NextInt(30) - 15;
                }
                into.Add(Matrix4x4.TRS(new Vector3(at.x, ground.Height(at) - 0.05f, at.y), Quaternion.Euler(0f, turn, 0f), Vector3.one * size));
            }
        }

        /// <summary>Every whole metre that lies level beside a cliff.</summary>
        private static List<float2> CliffFeet(in HeightField ground)
        {
            var feet = new List<float2>();
            int side = ground.PointsPerSide;
            for (int z = 2; z < side - 2; z++)
                for (int x = 2; x < side - 2; x++)
                {
                    int i = z * side + x;
                    float height = ground.Heights[i], highest = height;
                    for (int near = 0; near < 9; near++) highest = math.max(highest, ground.Heights[i + (near / 3 - 1) * side + near % 3 - 1]);
                    if (highest - height > Cliff) feet.Add(ground.PointPosition(x, z));
                }
            return feet;
        }

        /// <summary>How far down it goes within a metre.</summary>
        private static float Drop(in HeightField ground, float2 at) => ground.Height(at) - math.cmin(new float4(
            ground.Height(at + new float2(1f, 0f)), ground.Height(at - new float2(1f, 0f)), ground.Height(at + new float2(0f, 1f)), ground.Height(at - new float2(0f, 1f))));

        /// <param name="besideCliffs">How many clumps in ten grow at the foot of a cliff.</param>
        private static NativeArray<Matrix4x4> Scatter(int count, int clumpSize, float width, in HeightField ground, ref SeededRandom random, List<float2> feet, int besideCliffs)
        {
            var places = new NativeArray<Matrix4x4>(count, Allocator.Persistent);
            int planted = 0;
            float2 clump = default;
            int reach = (int)(ground.HalfSize - 6f - width) * 100;
            bool isNew = true;
            while (planted < count)
            {
                if (isNew || planted % clumpSize == 0)
                    clump = feet.Count > 0 && random.NextInt(10) < besideCliffs
                        ? feet[random.NextInt(feet.Count)]
                        : new float2(random.NextInt(reach * 2) - reach, random.NextInt(reach * 2) - reach) * 0.01f;
                float2 at = clump + (new float2(random.NextInt(200), random.NextInt(200)) * 0.01f - 1f) * width * 0.5f;
                float turn = random.NextInt(360), size = 0.65f + random.NextInt(70) * 0.01f;
                float2 gradient = ground.Gradient(at);
                // Nor half-way up a wall, where one little piece may be level.
                isNew = math.length(gradient) > 1f || Drop(ground, at) > DeepestDrop;
                if (isNew) continue;
                Quaternion tilt = Quaternion.FromToRotation(Vector3.up, new Vector3(-gradient.x, 1f, -gradient.y));
                places[planted++] = Matrix4x4.TRS(new Vector3(at.x, ground.Height(at) - 0.03f, at.y), tilt * Quaternion.Euler(0f, turn, 0f), Vector3.one * size);
            }
            return places;
        }

        private void LateUpdate()
        {
            MapLook look = _driver.Run.MapKind.Look;
            var draw = new RenderParams(look.Plants)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 260f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true
            };
            _sight.Look(_camera);
            _planes.CopyFrom(_sight.Planes);
            DrawSmall(draw, look.Tuft, _small[0], TuftsSeenWithin);
            for (int i = 1; i < 4; i++) DrawSmall(draw, look.Flowers[i - 1], _small[i], PlantsSeenWithin);
            DrawSmall(draw, look.Stone, _small[4], PlantsSeenWithin);
            float toRadish = Vector3.Distance(_camera.transform.position, _driver.State.Position);
            DrawTall(draw, look.Tree, _trees, toRadish);
            DrawTall(draw, look.OtherTree, _otherTrees, toRadish);
            for (int i = 0; i < _behind.Length; i++) DrawTall(draw, look.Behind[i], _behind[i], toRadish);
            DrawFence(draw, look.Fence);
        }

        /// <summary>How big to draw a tree, from 0 to 1, by how far it and Radish are from the camera.</summary>
        public static float TreeSize(float away, float toRadish) => Mathf.Clamp01((away - toRadish - TreeBehindHer) / TreeGrowsOver);

        private void DrawSmall(in RenderParams draw, Mesh mesh, NativeArray<Matrix4x4> places, float within)
        {
            new Pick { Places = places, Planes = _planes, Eye = _camera.transform.position, Within = within, Picked = _picked, Count = _pickedCount }.Run();
            if (_pickedCount.Value > 0) Graphics.RenderMeshInstanced(draw, mesh, 0, _picked, _pickedCount.Value);
        }

        /// <summary>Finds the plants that can be seen, out of thousands. They shrink where they are nearly too far away or too near.</summary>
        [BurstCompile]
        private struct Pick : IJob
        {
            [ReadOnly] public NativeArray<Matrix4x4> Places;
            [ReadOnly] public NativeArray<Plane> Planes;
            public float3 Eye;
            public float Within;
            [WriteOnly] public NativeArray<Matrix4x4> Picked;
            [WriteOnly] public NativeReference<int> Count;

            public void Execute()
            {
                int count = 0;
                for (int i = 0; i < Places.Length; i++)
                {
                    float4x4 place = Places[i];
                    float3 at = place.c3.xyz;
                    float away = math.distance(at, Eye);
                    if (away > Within || !Sight.Sees(Planes.AsReadOnlySpan(), at)) continue;
                    float size = math.saturate((Within - away) / ShrinksOver) * math.saturate((away - PlantsTooNear) / PlantsTooNear);
                    if (size > 0f) Picked[count++] = new float4x4(place.c0 * size, place.c1 * size, place.c2 * size, place.c3);
                }
                Count.Value = count;
            }
        }

        private void DrawTall(in RenderParams draw, Mesh mesh, List<Matrix4x4> places, float toRadish)
        {
            Vector3 eye = _camera.transform.position;
            _seen.Clear();
            foreach (Matrix4x4 place in places)
            {
                Vector3 at = place.GetPosition();
                float away = Vector3.Distance(at, eye);
                if (away < FenceSeenWithin && _sight.Sees(at)) Add(place, TreeSize(away, toRadish));
            }
            Draw(draw, mesh);
        }

        /// <summary>When the camera backs out over the fence on one side, that side sinks out of the way.</summary>
        private void DrawFence(in RenderParams draw, Mesh mesh)
        {
            Vector3 eye = _camera.transform.position;
            _seen.Clear();
            foreach (Matrix4x4 place in _panels)
            {
                if (!_sight.Sees(place.GetPosition())) continue;
                float past = -Vector3.Dot(eye, place.GetColumn(2)) - _fence;
                float tall = Mathf.Clamp01(-past / 1.5f - 0.2f);
                if (tall > 0f) _seen.Add(tall < 1f ? place * Matrix4x4.Scale(new Vector3(1f, tall, 1f)) : place);
            }
            Draw(draw, mesh);
        }

        private void Add(in Matrix4x4 place, float size)
        {
            if (size > 0f) _seen.Add(size < 1f ? place * Matrix4x4.Scale(Vector3.one * size) : place);
        }

        private void Draw(in RenderParams draw, Mesh mesh)
        {
            if (_seen.Count > 0) Graphics.RenderMeshInstanced(draw, mesh, 0, _seen);
        }
    }
}
