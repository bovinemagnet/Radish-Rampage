using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.EditorTools
{
    /// <summary>Colours every garden mesh shares, so everything can be drawn with one material.</summary>
    public enum Swatch
    {
        Pea, White, Black, Leaf, LeekWhite, LeekGreen, Marrow, MarrowStripe,
        Carrot, Water, Mud, Gold, Wood, Red, Grey, Cream,
        Pink, Blossom, Lilac, Radish, Spud, Terracotta, Aubergine
    }

    /// <summary>Builds chunky flat-shaded meshes from balls, cones and boxes.</summary>
    public sealed class Sculptor
    {
        public static readonly Color[] Palette =
        {
            Hex(0x5CAE40), Hex(0xF7F7EE), Hex(0x1A1F1A), Hex(0x38732E), Hex(0xEDF2D8), Hex(0x4C9A4A), Hex(0x3F7F3A), Hex(0xA9CC5B),
            Hex(0xF2832B), Hex(0x5BB9EE), Hex(0x7A5233), Hex(0xFFC93C), Hex(0xA9743F), Hex(0xE0443E), Hex(0x9AA3A8), Hex(0xF3E3C0),
            Hex(0xF2738C), Hex(0xF9C9D2), Hex(0xB59BE8), Hex(0xE23D68), Hex(0xE9BE74), Hex(0xCB7350), Hex(0x6A4391)
        };

        /// <summary>Room for new colours. Changing this moves every colour, so every mesh must be made again.</summary>
        public const int PaletteSlots = 32;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private Matrix4x4 _place = Matrix4x4.identity;

        public Sculptor At(Vector3 position, Vector3 euler = default)
        {
            _place = Matrix4x4.TRS(position, Quaternion.Euler(euler), Vector3.one);
            return this;
        }

        public Sculptor Ball(Vector3 centre, Vector3 radius, Swatch colour, int divisions = 1)
        {
            foreach (Vector3 corner in Sphere(divisions)) Add(centre + Vector3.Scale(corner, radius), colour);
            return this;
        }

        public Sculptor Ball(Vector3 centre, float radius, Swatch colour, int divisions = 1) => Ball(centre, Vector3.one * radius, colour, divisions);

        /// <summary>A tube or cone standing on its base.</summary>
        public Sculptor Cone(Vector3 foot, float bottom, float top, float height, Swatch colour, int sides = 7)
        {
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(i, sides), b = Ring(i + 1, sides);
                Vector3 low = foot, high = foot + Vector3.up * height;
                Triangle(low + a * bottom, low + b * bottom, high + a * top, colour);
                if (top > 0f) Triangle(low + b * bottom, high + b * top, high + a * top, colour);
                Triangle(low, low + b * bottom, low + a * bottom, colour);
                if (top > 0f) Triangle(high, high + a * top, high + b * top, colour);
            }
            return this;
        }

        public Sculptor Box(Vector3 centre, Vector3 size, Swatch colour)
        {
            Vector3 h = size * 0.5f;
            foreach (Vector3 n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(n, u);
                Vector3 a = centre + Vector3.Scale(n + u + v, h), b = centre + Vector3.Scale(n + u - v, h);
                Vector3 c = centre + Vector3.Scale(n - u - v, h), d = centre + Vector3.Scale(n - u + v, h);
                Triangle(a, c, b, colour);
                Triangle(a, d, c, colour);
            }
            return this;
        }

        /// <summary>Two cross eyes, the sign of a furious vegetable. The face looks along +Z.</summary>
        public Sculptor AngryFace(Vector3 centre, float size)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Ball(centre + new Vector3(side * 0.36f, 0f, 0f) * size, new Vector3(0.25f, 0.28f, 0.16f) * size, Swatch.White);
                Ball(centre + new Vector3(side * 0.30f, -0.03f, 0.13f) * size, new Vector3(0.11f, 0.13f, 0.08f) * size, Swatch.Black, 0);
                Matrix4x4 before = _place;
                _place *= Matrix4x4.TRS(centre + new Vector3(side * 0.36f, 0.27f, 0.1f) * size, Quaternion.Euler(0f, 0f, side * 24f), Vector3.one);
                Box(Vector3.zero, new Vector3(0.58f, 0.13f, 0.18f) * size, Swatch.Black);
                _place = before;
            }
            return this;
        }

        /// <summary>
        /// Gives everything so far a dark edge: a slightly bigger copy, turned inside out, so that only the far
        /// side of it shows. Being part of the mesh, it needs no shader of its own and nothing extra to draw.
        /// </summary>
        public Sculptor Outline(float width)
        {
            var outwards = new Dictionary<Vector3Int, Vector3>();
            int count = _vertices.Count;
            for (int i = 0; i < count; i += 3)
            {
                Vector3 normal = Vector3.Cross(_vertices[i + 1] - _vertices[i], _vertices[i + 2] - _vertices[i]).normalized;
                for (int j = i; j < i + 3; j++)
                {
                    outwards.TryGetValue(Corner(j), out Vector3 sum);
                    outwards[Corner(j)] = sum + normal;
                }
            }

            _place = Matrix4x4.identity;
            for (int i = 0; i < count; i += 3) Triangle(Moved(i), Moved(i + 2), Moved(i + 1), Swatch.Black);
            return this;

            // The faces share no corners, so corners in the same place are taken to be one.
            Vector3Int Corner(int i) => Vector3Int.RoundToInt(_vertices[i] * 1000f);
            Vector3 Moved(int i) => _vertices[i] + outwards[Corner(i)].normalized * width;
        }

        public Mesh Save(string path)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            Fill(mesh);
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public void Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetUVs(0, _uvs);
            var triangles = new int[_vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Swatch colour)
        {
            Add(a, colour);
            Add(b, colour);
            Add(c, colour);
        }

        private void Add(Vector3 position, Swatch colour)
        {
            _vertices.Add(_place.MultiplyPoint3x4(position));
            _uvs.Add(new Vector2(((int)colour + 0.5f) / PaletteSlots, 0.5f));
        }

        private static Vector3 Ring(int i, int sides)
        {
            float angle = i * Mathf.PI * 2f / sides;
            return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        }

        /// <summary>Unit sphere as loose triangles, split from an octahedron.</summary>
        private static List<Vector3> Sphere(int divisions)
        {
            Vector3[] ring = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            var corners = new List<Vector3>();
            for (int i = 0; i < 4; i++)
            {
                corners.AddRange(new[] { Vector3.up, ring[i], ring[(i + 1) % 4] });
                corners.AddRange(new[] { Vector3.down, ring[(i + 1) % 4], ring[i] });
            }

            for (; divisions > 0; divisions--)
            {
                var finer = new List<Vector3>();
                for (int i = 0; i < corners.Count; i += 3)
                {
                    Vector3 a = corners[i], b = corners[i + 1], c = corners[i + 2];
                    Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                    finer.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }
                corners = finer;
            }
            return corners;
        }

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
