using System.Collections.Generic;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>Grass, flowers, the fence and the trees behind it, in the shapes that the map gives them. Only for looks: nothing here can be bumped into.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class Scenery : MonoBehaviour
    {
        private const ulong LooksStream = 9000;
        private const int Tufts = 480;
        private const int Flowers = 110;
        // Plants grow in clumps this big, and this far across.
        private const int Clump = 6;
        private const float ClumpWidth = 3.2f;
        private const float TreesApart = 7f;
        // Middle of the bank behind the fence.
        private const float TreeInset = 2.2f;
        // A tree nearer the camera than Radish, or just behind her, would only be in the way. It shrinks to nothing.
        private const float TreeBehindHer = 1.5f;
        private const float TreeGrowsOver = 4f;
        private const float FenceInset = 4.8f;
        private const float PanelWidth = 3f;
        // Beyond this a tuft of grass is a few dots in the haze.
        private const float PlantsSeenWithin = 60f;
        private const float FenceSeenWithin = 140f;

        [SerializeField] private RunDriver _driver;
        [SerializeField] private Camera _camera;
        [SerializeField] private Material _material;

        private readonly List<Matrix4x4> _tufts = new List<Matrix4x4>();
        private readonly List<Matrix4x4>[] _flowers = { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
        private readonly List<Matrix4x4> _trees = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _otherTrees = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _panels = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _seen = new List<Matrix4x4>();
        private readonly Sight _sight = new Sight();

        private void Start()
        {
            _driver.RunStarted += Plant;
            Plant();
        }

        private void OnDestroy() => _driver.RunStarted -= Plant;

        private void Plant()
        {
            HeightField ground = _driver.Run.Map.Ground;
            var random = new SeededRandom(_driver.Run.Seed, LooksStream);
            Scatter(_tufts, Tufts, ground, ref random);
            foreach (List<Matrix4x4> flowers in _flowers) Scatter(flowers, Flowers, ground, ref random);
            PlantTrees(ground, ref random);

            _panels.Clear();
            float side = ground.HalfSize - FenceInset;
            int panels = (int)(side * 2f / PanelWidth);
            for (int i = 0; i < panels; i++)
            {
                float along = -side + (i + 0.5f) * side * 2f / panels;
                AddPanel(ground, new float2(along, side), 0f);
                AddPanel(ground, new float2(along, -side), 0f);
                AddPanel(ground, new float2(side, along), 90f);
                AddPanel(ground, new float2(-side, along), 90f);
            }
        }

        private void AddPanel(in HeightField ground, float2 at, float turn) =>
            _panels.Add(Matrix4x4.TRS(new Vector3(at.x, ground.Height(at) - 0.2f, at.y), Quaternion.Euler(0f, turn, 0f), Vector3.one));

        private void PlantTrees(in HeightField ground, ref SeededRandom random)
        {
            _trees.Clear();
            _otherTrees.Clear();
            float side = ground.HalfSize - TreeInset;
            int each = (int)(side * 2f / TreesApart);
            for (int i = 0; i < each * 4; i++)
            {
                float along = -side + (i % each + random.NextInt(100) * 0.01f) * TreesApart;
                float2 at = (i / each) switch { 0 => new float2(along, side), 1 => new float2(along, -side), 2 => new float2(side, along), _ => new float2(-side, along) };
                Quaternion turn = Quaternion.Euler(0f, random.NextInt(360), 0f);
                float size = 0.7f + random.NextInt(50) * 0.01f;
                (random.NextInt(4) == 0 ? _otherTrees : _trees).Add(Matrix4x4.TRS(new Vector3(at.x, ground.Height(at), at.y), turn, Vector3.one * size));
            }
        }

        private static void Scatter(List<Matrix4x4> into, int count, in HeightField ground, ref SeededRandom random)
        {
            into.Clear();
            float2 clump = default;
            int reach = (int)(ground.HalfSize - 6f - ClumpWidth) * 100;
            while (into.Count < count)
            {
                if (into.Count % Clump == 0) clump = new float2(random.NextInt(reach * 2) - reach, random.NextInt(reach * 2) - reach) * 0.01f;
                float2 at = clump + (new float2(random.NextInt(200), random.NextInt(200)) * 0.01f - 1f) * ClumpWidth * 0.5f;
                float turn = random.NextInt(360), size = 0.7f + random.NextInt(70) * 0.01f;
                float2 gradient = ground.Gradient(at);
                if (math.length(gradient) > 1f)
                {
                    clump = new float2(random.NextInt(reach * 2) - reach, random.NextInt(reach * 2) - reach) * 0.01f;
                    continue;
                }
                Quaternion tilt = Quaternion.FromToRotation(Vector3.up, new Vector3(-gradient.x, 1f, -gradient.y));
                into.Add(Matrix4x4.TRS(new Vector3(at.x, ground.Height(at) - 0.03f, at.y), tilt * Quaternion.Euler(0f, turn, 0f), Vector3.one * size));
            }
        }

        private void LateUpdate()
        {
            var draw = new RenderParams(_material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 200f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true
            };
            _sight.Look(_camera);
            MapLook look = _driver.Run.MapKind.Look;
            Draw(draw, look.Tuft, _tufts, PlantsSeenWithin);
            for (int i = 0; i < _flowers.Length; i++) Draw(draw, look.Flowers[i], _flowers[i], PlantsSeenWithin);
            float toRadish = Vector3.Distance(_camera.transform.position, _driver.State.Position);
            Draw(draw, look.Tree, _trees, FenceSeenWithin, toRadish);
            Draw(draw, look.OtherTree, _otherTrees, FenceSeenWithin, toRadish);
            Draw(draw, look.Fence, _panels, FenceSeenWithin);
        }

        /// <summary>How big to draw a tree, from 0 to 1, by how far it and Radish are from the camera.</summary>
        public static float TreeSize(float away, float toRadish) => Mathf.Clamp01((away - toRadish - TreeBehindHer) / TreeGrowsOver);

        private void Draw(in RenderParams draw, Mesh mesh, List<Matrix4x4> places, float within, float toRadish = 0f)
        {
            Vector3 eye = _camera.transform.position;
            _seen.Clear();
            foreach (Matrix4x4 place in places)
            {
                Vector3 at = place.GetPosition();
                float away = (at - eye).sqrMagnitude;
                if (away > within * within || !_sight.Sees(at)) continue;
                float size = toRadish > 0f ? TreeSize(Mathf.Sqrt(away), toRadish) : 1f;
                if (size > 0f) _seen.Add(size < 1f ? place * Matrix4x4.Scale(Vector3.one * size) : place);
            }
            if (_seen.Count > 0) Graphics.RenderMeshInstanced(draw, mesh, 0, _seen);
        }
    }
}
