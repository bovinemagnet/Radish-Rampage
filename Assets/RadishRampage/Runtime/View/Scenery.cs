using System.Collections.Generic;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>Grass, daisies and the garden fence. Only for looks: nothing here can be bumped into.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class Scenery : MonoBehaviour
    {
        private const ulong LooksStream = 9000;
        private const int Tufts = 420;
        private const int Daisies = 160;
        private const float FenceInset = 4.8f;
        private const float PanelWidth = 3f;
        // Beyond this a tuft of grass is a few dots in the haze.
        private const float PlantsSeenWithin = 60f;
        private const float FenceSeenWithin = 140f;

        [SerializeField] private RunDriver _driver;
        [SerializeField] private Camera _camera;
        [SerializeField] private Material _material;
        [SerializeField] private Mesh _tuft;
        [SerializeField] private Mesh _daisy;
        [SerializeField] private Mesh _fence;

        private readonly List<Matrix4x4> _tufts = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _daisies = new List<Matrix4x4>();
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
            Scatter(_daisies, Daisies, ground, ref random);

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

        private static void Scatter(List<Matrix4x4> into, int count, in HeightField ground, ref SeededRandom random)
        {
            into.Clear();
            int reach = (int)(ground.HalfSize - 6f) * 100;
            while (into.Count < count)
            {
                var at = new float2(random.NextInt(reach * 2) - reach, random.NextInt(reach * 2) - reach) * 0.01f;
                float turn = random.NextInt(360), size = 0.7f + random.NextInt(70) * 0.01f;
                float2 gradient = ground.Gradient(at);
                if (math.length(gradient) > 1f) continue;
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
            Draw(draw, _tuft, _tufts, PlantsSeenWithin);
            Draw(draw, _daisy, _daisies, PlantsSeenWithin);
            Draw(draw, _fence, _panels, FenceSeenWithin);
        }

        private void Draw(in RenderParams draw, Mesh mesh, List<Matrix4x4> places, float within)
        {
            Vector3 eye = _camera.transform.position;
            _seen.Clear();
            foreach (Matrix4x4 place in places)
            {
                Vector3 at = place.GetPosition();
                if ((at - eye).sqrMagnitude < within * within && _sight.Sees(at)) _seen.Add(place);
            }
            if (_seen.Count > 0) Graphics.RenderMeshInstanced(draw, mesh, 0, _seen);
        }
    }
}
