using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>Draws the ground: the test hill to begin with, or the map of whichever run is on.</summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class HillWorld : MonoBehaviour
    {
        private const float WallSteepness = 1.3f;

        private HeightField _greyHill;
        private HeightField _ground;
        private Mesh _mesh;

        public ref readonly HeightField Ground => ref _ground;

        private void Awake()
        {
            _greyHill = GreyHill.Build(Allocator.Persistent);
            Show(_greyHill);
        }

        /// <param name="ground">Borrowed: show another before disposing it.</param>
        public void Show(in HeightField ground)
        {
            _ground = ground;
            Destroy(_mesh);
            _mesh = BuildMesh(_ground);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void OnDestroy()
        {
            _greyHill.Dispose();
            Destroy(_mesh);
        }

        private static Mesh BuildMesh(in HeightField ground)
        {
            int side = ground.PointsPerSide;
            var vertices = new Vector3[side * side];
            var uvs = new Vector2[side * side];
            // Ground too steep to climb is drawn in its own colour, so a wall never looks like a slope.
            var slopes = new List<int>((side - 1) * (side - 1) * 6);
            var walls = new List<int>();
            float steepest = WallSteepness * ground.Spacing;

            for (int z = 0, i = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++, i++)
                {
                    float2 p = ground.PointPosition(x, z);
                    vertices[i] = new Vector3(p.x, ground.Heights[i], p.y);
                    uvs[i] = new Vector2(p.x, p.y) * 0.25f;
                    if (x == side - 1 || z == side - 1) continue;

                    // Same diagonal as HeightField.Height.
                    float a = ground.Heights[i], b = ground.Heights[i + 1], c = ground.Heights[i + side], d = ground.Heights[i + side + 1];
                    AddTriangle(math.length(new float2(b - a, c - a)), i, i + side, i + 1);
                    AddTriangle(math.length(new float2(d - c, d - b)), i + 1, i + side, i + side + 1);
                }
            }

            var mesh = new Mesh { name = "Hill", indexFormat = IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(slopes, 0);
            mesh.SetTriangles(walls, 1);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;

            void AddTriangle(float steepness, int first, int second, int third)
            {
                List<int> into = steepness > steepest ? walls : slopes;
                into.Add(first);
                into.Add(second);
                into.Add(third);
            }
        }
    }
}
