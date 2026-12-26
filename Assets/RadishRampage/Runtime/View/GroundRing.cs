using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// A ring painted on the ground, with a glow inside it. It lies on every slope, and leaves out whatever is steep or far
    /// above or below its middle, so it never climbs a rock or hangs over an edge.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GroundRing : MonoBehaviour
    {
        private const int Points = 96;
        // The glow, from nothing, and then the line itself. The line begins sharply, so there are two corners there.
        private const int Across = 4;
        private const float Lift = 0.12f;
        private const float GlowWidth = 5f;
        private const float GlowStrength = 0.35f;
        private const float TooSteep = 1.2f;

        [SerializeField] private float _width = 0.3f;

        private readonly Vector3[] _corners = new Vector3[Points * Across];
        private readonly Color[] _colours = new Color[Points * Across];
        private Mesh _mesh;
        private MeshRenderer _renderer;
        private (float2, float, Color) _shown;

        public float Width { set => _width = value; }

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _renderer.enabled = false;
            _mesh = new Mesh { name = "Ring" };
            _mesh.MarkDynamic();
            _mesh.vertices = _corners;
            _mesh.triangles = Triangles();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void OnDestroy() => Destroy(_mesh);

        public void Hide() => _renderer.enabled = false;

        public void Show(in HeightField ground, float2 centre, float radius, Color colour)
        {
            // The ring round a scarecrow stays as it is most of the time.
            if (_renderer.enabled && _shown.Equals((centre, radius, colour))) return;
            _shown = (centre, radius, colour);
            float middle = ground.Height(centre), reach = 1.5f + radius * 0.5f;
            for (int i = 0; i < Points; i++)
            {
                math.sincos(i * math.PI2 / Points, out float s, out float c);
                var out_ = new float2(c, s);
                float2 on = centre + out_ * radius;
                float shown = math.saturate((reach - math.abs(ground.Height(on) - middle)) * 2f) * math.saturate((TooSteep - math.length(ground.Gradient(on))) * 3f);
                Corner(ground, i, 0, centre + out_ * math.max(0f, radius - _width * GlowWidth), colour, 0f);
                Corner(ground, i, 1, on, colour, shown * GlowStrength);
                Corner(ground, i, 2, on, colour, shown);
                Corner(ground, i, 3, on + out_ * _width, colour, shown);
            }
            _mesh.vertices = _corners;
            _mesh.colors = _colours;
            _mesh.RecalculateBounds();
            _renderer.enabled = true;
        }

        private void Corner(in HeightField ground, int point, int across, float2 at, Color colour, float strength)
        {
            colour.a *= strength;
            _corners[point * Across + across] = new Vector3(at.x, ground.Height(at) + Lift, at.y);
            _colours[point * Across + across] = colour;
        }

        private static int[] Triangles()
        {
            var triangles = new int[Points * 2 * 6];
            int next = 0;
            for (int i = 0; i < Points; i++)
                foreach (int inner in new[] { 0, 2 })
                {
                    int a = i * Across + inner, b = (i + 1) % Points * Across + inner;
                    foreach (int corner in new[] { a, a + 1, b, b, a + 1, b + 1 }) triangles[next++] = corner;
                }
            return triangles;
        }
    }
}
