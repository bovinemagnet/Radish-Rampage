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
        Pink, Blossom, Lilac, Radish, Spud, Terracotta, Aubergine,
        LeafLit, LeafShade, BlossomShade, Bark, Timber, TimberShade, Denim, Pong
    }

    /// <summary>Builds chunky flat-shaded meshes from balls, cones and boxes.</summary>
    public sealed class Sculptor
    {
        public static readonly Color[] Palette =
        {
            Hex(0x5CAE40), Hex(0xF7F7EE), Hex(0x1A1F1A), Hex(0x38732E), Hex(0xEDF2D8), Hex(0x4C9A4A), Hex(0x3F7F3A), Hex(0xA9CC5B),
            Hex(0xF2832B), Hex(0x5BB9EE), Hex(0x7A5233), Hex(0xFFC93C), Hex(0xA9743F), Hex(0xE0443E), Hex(0x9AA3A8), Hex(0xF3E3C0),
            Hex(0xF2738C), Hex(0xF9C9D2), Hex(0xB59BE8), Hex(0xE23D68), Hex(0xE9BE74), Hex(0xCB7350), Hex(0x6A4391),
            Hex(0x8CC152), Hex(0x3F8059), Hex(0xE096B4), Hex(0x6E4C38), Hex(0xD9BC93), Hex(0xB08A63), Hex(0x4F78A8), Hex(0x86B04A)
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

        /// <summary>The round lid of a chest, lying along x. Its flat side is underneath.</summary>
        public Sculptor Lid(Vector3 centre, float radius, float length, Swatch colour, Swatch inside)
        {
            const int sides = 6;
            Vector3 left = centre + Vector3.left * length * 0.5f, right = centre + Vector3.right * length * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Round(i), b = Round(i + 1);
                Triangle(left + a, right + a, left + b, colour);
                Triangle(right + a, right + b, left + b, colour);
                Triangle(right, right + b, right + a, colour);
                Triangle(left, left + a, left + b, colour);
            }
            Vector3 front = Vector3.forward * radius;
            Triangle(left + front, left - front, right + front, inside);
            Triangle(right + front, left - front, right - front, inside);
            return this;

            Vector3 Round(int i) => new Vector3(0f, Mathf.Sin(i * Mathf.PI / sides), Mathf.Cos(i * Mathf.PI / sides)) * radius;
        }

        /// <summary>The pointed top of a picket.</summary>
        public Sculptor Point(Vector3 foot, float wide, float thick, float tall, Swatch colour)
        {
            Vector3 x = Vector3.right * wide, z = Vector3.forward * thick, tip = foot + Vector3.up * tall;
            Triangle(foot + x + z, tip + z, foot - x + z, colour);
            Triangle(foot - x - z, tip - z, foot + x - z, colour);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 front = foot + x * side + z * side, back = foot + x * side - z * side;
                Triangle(front, back, tip - z * side, colour);
                Triangle(front, tip - z * side, tip + z * side, colour);
            }
            return this;
        }

        /// <summary>
        /// A lump of leaves: a rough ball, light where the sky falls on it and dark underneath, so that it looks round even
        /// far off. No two seeds give the same lump.
        /// </summary>
        public Sculptor Leaves(Vector3 centre, Vector3 radius, Swatch lit, Swatch body, Swatch shade, int seed)
        {
            var random = new System.Random(seed);
            Quaternion turn = Quaternion.Euler(random.Next(360), random.Next(360), random.Next(360));
            var dents = new Dictionary<Vector3Int, float>();
            List<Vector3> corners = Sphere(1);
            for (int i = 0; i < corners.Count; i += 3)
            {
                Vector3 a = Rough(corners[i]), b = Rough(corners[i + 1]), c = Rough(corners[i + 2]);
                float up = Vector3.Cross(b - a, c - a).normalized.y;
                Triangle(a, b, c, up > 0.45f ? lit : up < -0.3f ? shade : body);
            }
            return this;

            Vector3 Rough(Vector3 corner)
            {
                Vector3Int key = Vector3Int.RoundToInt(corner * 100f);
                if (!dents.TryGetValue(key, out float dent)) dents[key] = dent = 0.84f + (float)random.NextDouble() * 0.3f;
                return centre + Vector3.Scale(turn * corner * dent, radius);
            }
        }

        /// <summary>One leaf, petal or plank end: a flat kite. It has only one side, for the shader that draws both.</summary>
        public Sculptor Kite(Vector3 foot, Vector3 left, Vector3 tip, Vector3 right, Swatch colour)
        {
            Triangle(foot, left, tip, colour);
            Triangle(foot, tip, right, colour);
            return this;
        }

        /// <summary>A blade of grass. It has no colour of its own: the shader gives it the colour of the lawn it grows from.</summary>
        public Sculptor Blade(Vector3 foot, float turn, float wide, float tall, float lean)
        {
            Vector3 across = Quaternion.Euler(0f, turn, 0f) * Vector3.right * wide * 0.5f, over = Quaternion.Euler(0f, turn, 0f) * Vector3.forward * lean;
            Vector3 left = foot - across, right = foot + across, bend = foot + Vector3.up * tall * 0.55f + over * 0.35f, tip = foot + Vector3.up * tall + over;
            BladeCorner(left, 0f); BladeCorner(bend - across * 0.7f, 0.55f); BladeCorner(right, 0f);
            BladeCorner(right, 0f); BladeCorner(bend - across * 0.7f, 0.55f); BladeCorner(bend + across * 0.7f, 0.55f);
            BladeCorner(bend - across * 0.7f, 0.55f); BladeCorner(tip, 1f); BladeCorner(bend + across * 0.7f, 0.55f);
            return this;
        }

        private void BladeCorner(Vector3 at, float up)
        {
            _vertices.Add(_place.MultiplyPoint3x4(at));
            _uvs.Add(new Vector2(up, 2f));
        }

        /// <summary>Lets everything so far move in the breeze: nothing up to one height, and more and more up to the other.</summary>
        public Sculptor Sway(float from, float to, float most = 1f)
        {
            for (int i = 0; i < _uvs.Count; i++)
                if (_uvs[i].y < 1.5f) _uvs[i] = new Vector2(_uvs[i].x, 0.5f + 0.5f * most * Mathf.InverseLerp(from, to, _vertices[i].y));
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
