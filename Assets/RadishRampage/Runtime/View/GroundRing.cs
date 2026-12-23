using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>A glowing ring that lies on the hill.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class GroundRing : MonoBehaviour
    {
        private const int Points = 64;
        private const float Lift = 0.25f;

        private readonly Vector3[] _points = new Vector3[Points];
        private LineRenderer _line;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.positionCount = Points;
            _line.enabled = false;
        }

        public void Hide() => _line.enabled = false;

        public void Show(in HeightField ground, float2 centre, float radius, Color colour)
        {
            for (int i = 0; i < Points; i++)
            {
                math.sincos(i * math.PI2 / Points, out float s, out float c);
                float2 p = centre + new float2(c, s) * radius;
                _points[i] = new Vector3(p.x, ground.Height(p) + Lift, p.y);
            }
            _line.SetPositions(_points);
            _line.startColor = _line.endColor = colour;
            _line.enabled = true;
        }
    }
}
