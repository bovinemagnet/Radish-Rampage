using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace RadishRampage
{
    /// <summary>Owns the ground for a scene, and draws it.</summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class HillWorld : MonoBehaviour
    {
        private HeightField _ground;
        private Mesh _mesh;

        public ref readonly HeightField Ground => ref _ground;

        private void Awake()
        {
            _ground = GreyHill.Build(Allocator.Persistent);
            _mesh = BuildMesh(_ground);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void OnDestroy()
        {
            _ground.Dispose();
            Destroy(_mesh);
        }

        private static Mesh BuildMesh(in HeightField ground)
        {
            int side = ground.PointsPerSide;
            var vertices = new Vector3[side * side];
            var uvs = new Vector2[side * side];
            var triangles = new int[(side - 1) * (side - 1) * 6];

            for (int z = 0, i = 0, t = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++, i++)
                {
                    float2 p = ground.PointPosition(x, z);
                    vertices[i] = new Vector3(p.x, ground.Heights[i], p.y);
                    uvs[i] = new Vector2(p.x, p.y) * 0.25f;
                    if (x == side - 1 || z == side - 1) continue;

                    // Same diagonal as HeightField.Height.
                    triangles[t++] = i;
                    triangles[t++] = i + side;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + side;
                    triangles[t++] = i + side + 1;
                }
            }

            var mesh = new Mesh { name = "Hill", indexFormat = IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
