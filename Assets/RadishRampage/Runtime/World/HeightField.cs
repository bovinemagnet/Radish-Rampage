using System;
using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>
    /// The ground, as a square grid of heights centred on the origin. The mesh, Radish and every
    /// enemy read this one grid, so nothing needs a raycast to stand on the hill.
    /// </summary>
    public struct HeightField : IDisposable
    {
        [ReadOnly] public NativeArray<float> Heights;
        public readonly int PointsPerSide;
        public readonly float Spacing;

        public HeightField(int pointsPerSide, float spacing, Allocator allocator)
        {
            PointsPerSide = pointsPerSide;
            Spacing = spacing;
            Heights = new NativeArray<float>(pointsPerSide * pointsPerSide, allocator);
        }

        /// <summary>Distance from the centre to an edge, in metres.</summary>
        public float HalfSize => (PointsPerSide - 1) * Spacing * 0.5f;

        public float2 PointPosition(int x, int z) => new float2(x, z) * Spacing - HalfSize;

        /// <summary>Height at a position, on the same two triangles per square that the mesh draws.</summary>
        public float Height(float2 position)
        {
            float2 grid = math.clamp((position + HalfSize) / Spacing, 0f, PointsPerSide - 1.001f);
            int2 cell = (int2)grid;
            float2 t = grid - cell;
            int corner = cell.y * PointsPerSide + cell.x;

            float h00 = Heights[corner];
            float h10 = Heights[corner + 1];
            float h01 = Heights[corner + PointsPerSide];
            float h11 = Heights[corner + PointsPerSide + 1];

            return t.x + t.y <= 1f
                ? h00 + (h10 - h00) * t.x + (h01 - h00) * t.y
                : h11 + (h01 - h11) * (1f - t.x) + (h10 - h11) * (1f - t.y);
        }

        /// <summary>Uphill direction and steepness (rise over run), smoothed over one grid square.</summary>
        public float2 Gradient(float2 position)
        {
            float2 dx = new float2(Spacing, 0f);
            float2 dz = new float2(0f, Spacing);
            return new float2(
                Height(position + dx) - Height(position - dx),
                Height(position + dz) - Height(position - dz)) / (2f * Spacing);
        }

        public void Dispose() => Heights.Dispose();
    }
}
