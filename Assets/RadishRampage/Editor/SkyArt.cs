using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.EditorTools
{
    /// <summary>
    /// Paints what lies beyond the fence: hills with fields, woods and a village, and clouds over them. All of it is cut in
    /// flat faces, like everything nearer. The country and the clouds are two pictures, so that the clouds can drift.
    /// </summary>
    public static class SkyArt
    {
        public struct Weather
        {
            public Color Horizon, Middle, Top;
            public Color CloudLit, CloudShade;
            public Color FarHills, MiddleHills;
            /// <summary>How far the near hills are lost in the haze, from 0 to 1.</summary>
            public float Haze;
            /// <summary>The near hills are patched with these.</summary>
            public Color[] Fields;
            public Color WoodsLit, WoodsShade, House, Roof;
            /// <summary>Clear when nobody has put a light on.</summary>
            public Color Window;
            /// <summary>The sun or the moon, low in the sky. Clear when it is too high to be seen.</summary>
            public Color Disc;
            /// <summary>Degrees round and up, and how far it is across.</summary>
            public Vector3 DiscPlace;
            public int Clouds, Stars;
            /// <summary>Seen through the ribs of a greenhouse. Clear for the open air.</summary>
            public Color Ribs;
        }

        private const float CountryHigh = 22.5f, CountryLow = -6f, CloudsHigh = 45f;
        private static readonly Vector3 Light = new Vector3(-0.42f, 0.78f, 0.46f).normalized;

        public static Material Paint(string name, Weather weather)
        {
            Texture2D country = Country(weather).Save($"{name}Country"), clouds = Clouds(weather).Save($"{name}Clouds");
            string path = $"{GardenArt.Folder}/{name}.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Radish Rampage/Sky"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.SetTexture("_Country", country);
            sky.SetTexture("_Clouds", clouds);
            sky.SetColor("_Horizon", weather.Horizon);
            sky.SetColor("_Middle", weather.Middle);
            sky.SetColor("_Top", weather.Top);
            sky.SetColor("_Ribs", weather.Ribs);
            sky.SetFloat("_Glass", weather.Ribs.a);
            if (weather.Ribs.a > 0f) sky.EnableKeyword("_GLASS");
            else sky.DisableKeyword("_GLASS");
            EditorUtility.SetDirty(sky);
            return sky;
        }

        private static Paper Clouds(Weather weather)
        {
            var paper = new Paper(180f, 0f, CloudsHigh, 2048, weather.CloudLit);
            var random = new System.Random(11);
            for (int i = 0; i < weather.Stars; i++)
            {
                float high = 4f + (float)random.NextDouble() * (CloudsHigh - 5f), size = i % 7 == 0 ? 0.2f : 0.1f + (float)random.NextDouble() * 0.05f;
                paper.Glow(new Vector2((float)random.NextDouble() * 180f, high), size, new Color(1f, 0.98f, 0.92f, 0.35f + 0.6f * (float)random.NextDouble()), 0.5f);
            }
            // The camera never looks up far, so most of them are low.
            for (int i = 0; i < weather.Clouds; i++)
            {
                float round = (i + 0.15f + (float)random.NextDouble() * 0.7f) * 180f / weather.Clouds;
                float up = i % 3 == 0 ? 7f : i % 3 == 1 ? 13.5f : 24f;
                up += (float)random.NextDouble() * 3f;
                // Further away, so smaller, and paler with the haze.
                float haze = Mathf.InverseLerp(24f, 4f, up) * 0.55f;
                Cloud(paper, new Vector2(round, up), Mathf.Lerp(5f, 13f, up / 26f) * (0.75f + (float)random.NextDouble() * 0.6f), Color.Lerp(weather.CloudLit, weather.Horizon, haze), Color.Lerp(weather.CloudShade, weather.Horizon, haze), random);
            }
            return paper;
        }

        /// <summary>A heap of lumps, tall in the middle, on a base that is nearly flat.</summary>
        private static void Cloud(Paper paper, Vector2 at, float wide, Color lit, Color shade, System.Random random)
        {
            var lumps = new List<Lump>();
            int along = 6 + random.Next(4);
            float lean = (float)random.NextDouble() * 0.5f - 0.25f;
            for (int i = 0; i < along; i++)
            {
                float u = (i + 0.5f) / along * 2f - 1f, tall = Mathf.Pow(Mathf.Max(0f, 1f - (u - lean) * (u - lean)), 0.8f);
                float radius = wide * (0.105f + 0.15f * tall) * (0.8f + (float)random.NextDouble() * 0.4f);
                lumps.Add(new Lump(at + new Vector2(u * wide, radius * 0.3f), new Vector2(radius * 1.3f, radius), (float)random.NextDouble() * 0.3f * wide * 0.1f, random));
                if (tall < 0.55f) continue;
                float upper = radius * (0.62f + (float)random.NextDouble() * 0.3f);
                lumps.Add(new Lump(at + new Vector2(u * wide + ((float)random.NextDouble() - 0.5f) * radius, radius * (0.95f + 0.45f * (float)random.NextDouble())), new Vector2(upper * 1.2f, upper), -radius * 0.2f, random));
            }
            paper.Lumps(lumps, 0.42f, lit, shade);
        }

        private static Paper Country(Weather weather)
        {
            var paper = new Paper(360f, CountryLow, CountryHigh, 4096, weather.Horizon);
            var random = new System.Random(5);
            if (weather.Disc.a > 0f)
            {
                var at = new Vector2(weather.DiscPlace.x, weather.DiscPlace.y);
                Color halo = weather.Disc;
                halo.a *= 0.5f;
                paper.Glow(at, weather.DiscPlace.z * 1.9f, halo, 0f);
                paper.Glow(at, weather.DiscPlace.z * 0.5f, weather.Disc, 0.94f);
            }

            Hills(paper, 40, 7.4f, 2.3f, 3, 0.4f, new[] { weather.FarHills }, 0.10f, random);
            paper.Mist(weather.Horizon, 8f, 0.95f);
            float[] middle = Hills(paper, 60, 4.6f, 1.7f, 5, 2.1f, new[] { weather.MiddleHills }, 0.16f, random);
            Woods(paper, middle, 30, 0.24f, Color.Lerp(weather.WoodsLit, weather.MiddleHills, 0.7f), Color.Lerp(weather.WoodsShade, weather.MiddleHills, 0.62f), random);
            paper.Mist(weather.Horizon, 5f, 0.9f);
            float[] near = Hills(paper, 90, 2.5f, 0.8f, 7, 4.4f, weather.Fields, 0.2f, random);
            Village(paper, near, 63f, weather, random);
            Village(paper, near, 171f, weather, random);
            Village(paper, near, 296f, weather, random);
            Woods(paper, near, 64, 0.4f, weather.WoodsLit, Color.Lerp(weather.WoodsShade, weather.WoodsLit, 0.35f), random);
            paper.Mist(weather.Horizon, 2.6f, 0.85f);
            paper.Mist(weather.Horizon, 40f, weather.Haze);
            return paper;
        }

        /// <summary>A row of hills all the way round, in facets. Gives back how high the top is at each corner.</summary>
        private static float[] Hills(Paper paper, int corners, float tall, float swing, int waves, float start, Color[] colours, float relief, System.Random random)
        {
            const int rows = 4;
            float apart = 360f / corners;
            var points = new Vector3[(corners + 1) * rows];
            var tops = new float[corners + 1];
            for (int i = 0; i < corners; i++)
            {
                float round = i * Mathf.PI * 2f / corners;
                float top = tall + swing * (Mathf.Sin(round * waves + start) * 0.6f + Mathf.Sin(round * (waves * 2 + 1) + start * 3f) * 0.4f) + ((float)random.NextDouble() - 0.5f) * swing * 0.35f;
                tops[i] = top;
                for (int row = 0; row < rows; row++)
                {
                    float level = row == 0 ? top : row == 1 ? top * 0.62f : row == 2 ? top * 0.62f + (CountryLow - top * 0.62f) * 0.45f : CountryLow - 1f;
                    float aside = row == 0 || row == rows - 1 ? 0f : ((float)random.NextDouble() - 0.5f) * apart * 0.7f, dent = row == 0 ? 0f : ((float)random.NextDouble() - 0.5f) * tall * 0.2f;
                    points[i * rows + row] = new Vector3(i * apart + aside, level + (row == rows - 1 ? 0f : dent), row * tall * 0.55f + ((float)random.NextDouble() - 0.5f) * tall * 0.4f);
                }
            }
            tops[corners] = tops[0];
            for (int row = 0; row < rows; row++) points[corners * rows + row] = points[row] + Vector3.right * 360f;

            for (int row = 0; row < rows - 1; row++)
                for (int i = 0; i < corners; i++)
                {
                    Color colour = colours[random.Next(colours.Length)];
                    Vector3 a = points[i * rows + row], b = points[(i + 1) * rows + row], c = points[i * rows + row + 1], d = points[(i + 1) * rows + row + 1];
                    Facet(a, b, c, colour);
                    Facet(b, d, c, colour);
                }
            return tops;

            void Facet(Vector3 a, Vector3 b, Vector3 c, Color colour)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (normal.z < 0f) normal = -normal;
                paper.Shape(Toned(colour, 1f + (Vector3.Dot(normal, Light) - 0.6f) * relief * 2f), a, b, c);
            }
        }

        private static float TopAt(float[] tops, float round)
        {
            float at = Mathf.Repeat(round, 360f) / 360f * (tops.Length - 1);
            int i = Mathf.Min((int)at, tops.Length - 2);
            return Mathf.Lerp(tops[i], tops[i + 1], at - i);
        }

        /// <summary>Trees along the tops, and in lines down the slopes where a hedge would be.</summary>
        private static void Woods(Paper paper, float[] tops, int count, float size, Color lit, Color shade, System.Random random)
        {
            for (int wood = 0; wood < count; wood++)
            {
                float round = (wood + (float)random.NextDouble()) * 360f / count, down = wood % 3 == 0 ? 0f : 0.15f + (float)random.NextDouble() * 0.6f, slope = ((float)random.NextDouble() - 0.5f) * 0.5f;
                int trees = 3 + random.Next(9);
                var lumps = new List<Lump>();
                for (int i = 0; i < trees; i++)
                {
                    float x = round + (i - trees * 0.5f + (float)random.NextDouble()) * size * 1.5f, radius = size * (0.45f + (float)random.NextDouble() * 1.0f);
                    lumps.Add(new Lump(new Vector2(x, TopAt(tops, x) * (1f - down) + slope * (x - round) + radius * 0.45f), new Vector2(radius, radius * (0.85f + (float)random.NextDouble() * 0.5f)), (float)random.NextDouble() * size, random));
                }
                paper.Lumps(lumps, 1f, lit, shade);
            }
        }

        private static void Village(Paper paper, float[] tops, float round, Weather weather, System.Random random)
        {
            // A church first, so that the houses stand in front of it.
            float ground = TopAt(tops, round) - 0.3f;
            Color wall = weather.House, side = Toned(wall, 0.84f);
            paper.Box(new Vector2(round - 0.35f, ground), new Vector2(0.45f, 2.1f), wall);
            paper.Box(new Vector2(round + 0.1f, ground), new Vector2(0.25f, 2.1f), side);
            paper.Shape(weather.Roof, new Vector2(round - 0.42f, ground + 2.1f), new Vector2(round + 0.1f, ground + 2.1f), new Vector2(round, ground + 3.7f));
            paper.Shape(Toned(weather.Roof, 0.8f), new Vector2(round + 0.1f, ground + 2.1f), new Vector2(round + 0.42f, ground + 2.1f), new Vector2(round, ground + 3.7f));
            for (int i = 0; i < 9; i++)
            {
                float x = round + (i - 4f) * 1.25f + ((float)random.NextDouble() - 0.5f) * 0.5f, wide = 0.95f + (float)random.NextDouble() * 0.5f, tall = 0.5f + (float)random.NextDouble() * 0.25f;
                float foot = TopAt(tops, x) - 0.25f - (i % 2) * 0.45f, end = wide * 0.36f;
                Color roof = Toned(weather.Roof, 0.92f + (float)random.NextDouble() * 0.2f);
                // The gable end in the light, and the long side with the roof sloping back from it.
                paper.Box(new Vector2(x, foot), new Vector2(end, tall), wall);
                paper.Shape(wall, new Vector2(x, foot + tall), new Vector2(x + end, foot + tall), new Vector2(x + end * 0.5f, foot + tall + 0.42f));
                paper.Box(new Vector2(x + end, foot), new Vector2(wide - end, tall), side);
                paper.Shape(roof, new Vector2(x + end, foot + tall - 0.04f), new Vector2(x + wide + 0.05f, foot + tall - 0.04f), new Vector2(x + wide - end * 0.5f, foot + tall + 0.44f), new Vector2(x + end * 0.5f, foot + tall + 0.44f));
                if (i % 2 == 0) paper.Box(new Vector2(x + wide * 0.62f, foot + tall + 0.3f), new Vector2(0.13f, 0.32f), Toned(roof, 0.85f));
                Color window = weather.Window.a > 0f && i % 4 != 3 ? weather.Window : Toned(side, 0.7f);
                paper.Box(new Vector2(x + end + (wide - end) * 0.2f, foot + tall * 0.4f), new Vector2(0.13f, 0.18f), window);
                paper.Box(new Vector2(x + end + (wide - end) * 0.6f, foot + tall * 0.4f), new Vector2(0.13f, 0.18f), window);
            }
        }

        private static Color Toned(Color colour, float tone) => new Color(colour.r * tone, colour.g * tone, colour.b * tone, colour.a);

        /// <summary>A rough ball. Its faces are planes, so the middle and the way round are all there is to it.</summary>
        private readonly struct Lump
        {
            private const int Faces = 24;
            public readonly Vector2 At, Radius;
            private readonly float _nearer;
            private readonly Vector4[] _faces;

            public Lump(Vector2 at, Vector2 radius, float nearer, System.Random random)
            {
                (At, Radius, _nearer, _faces) = (at, radius, nearer, new Vector4[Faces]);
                Quaternion turn = Quaternion.Euler(random.Next(360), random.Next(360), random.Next(360));
                for (int i = 0; i < Faces; i++)
                {
                    float up = 1f - (i + 0.5f) * 2f / Faces, across = Mathf.Sqrt(1f - up * up), round = i * 2.399963f;
                    Vector3 face = turn * new Vector3(Mathf.Cos(round) * across, up, Mathf.Sin(round) * across);
                    _faces[i] = new Vector4(face.x, face.y, face.z, 0.86f + (float)random.NextDouble() * 0.1f);
                }
            }

            /// <summary>How near its front is at this place, and which way the face there looks. False beside it.</summary>
            public bool Front(Vector2 at, float below, out float near, out Vector3 facing)
            {
                float x = (at.x - At.x) / Radius.x, y = (at.y - At.y) / Radius.y, front = float.MaxValue, back = float.MinValue;
                if (y < 0f) y /= below;
                facing = default;
                near = 0f;
                if (x * x + y * y > 1.4f) return false;
                foreach (Vector4 face in _faces)
                {
                    float over = face.w - face.x * x - face.y * y;
                    if (Mathf.Abs(face.z) < 1e-4f)
                    {
                        if (over < 0f) return false;
                        continue;
                    }
                    float depth = over / face.z;
                    if (face.z > 0f && depth < front) (front, facing) = (depth, face);
                    else if (face.z < 0f) back = Mathf.Max(back, depth);
                }
                near = front * Radius.y + _nearer;
                return front > back;
            }
        }

        /// <summary>A strip of the sky, measured in degrees. Its left end meets its right end.</summary>
        private sealed class Paper
        {
            // Painted this many times finer than it is kept, for smooth edges.
            private const int Fine = 2;
            private readonly int _wide, _high;
            private readonly float _perDegree, _low;
            private readonly Color _empty;
            private readonly Color[] _dots;

            /// <param name="empty">Where nothing is painted, so that a soft edge fades out in a colour like its own.</param>
            public Paper(float round, float low, float up, int wide, Color empty)
            {
                _perDegree = wide * Fine / round;
                (_wide, _high, _low, _empty) = (wide * Fine, Mathf.RoundToInt((up - low) * _perDegree), low, empty);
                _dots = new Color[_wide * _high];
            }

            private void Over(int x, int y, Color colour)
            {
                int at = y * _wide + (x % _wide + _wide) % _wide;
                Color under = _dots[at];
                float shows = under.a * (1f - colour.a), all = colour.a + shows;
                if (all <= 0f) return;
                _dots[at] = new Color((colour.r * colour.a + under.r * shows) / all, (colour.g * colour.a + under.g * shows) / all, (colour.b * colour.a + under.b * shows) / all, all);
            }

            private void Each(float left, float bottom, float right, float top, Action<int, int, Vector2> dot)
            {
                for (int y = Mathf.Max(0, Mathf.FloorToInt((bottom - _low) * _perDegree)); y < Mathf.Min(_high, Mathf.CeilToInt((top - _low) * _perDegree)); y++)
                    for (int x = Mathf.FloorToInt(left * _perDegree); x < Mathf.CeilToInt(right * _perDegree); x++)
                        dot(x, y, new Vector2((x + 0.5f) / _perDegree, _low + (y + 0.5f) / _perDegree));
            }

            public void Box(Vector2 corner, Vector2 size, Color colour) => Shape(colour, corner, corner + new Vector2(size.x, 0f), corner + size, corner + new Vector2(0f, size.y));

            /// <summary>Any shape without a dent in it.</summary>
            public void Shape(Color colour, params Vector2[] corners)
            {
                Vector2 low = corners[0], high = corners[0];
                foreach (Vector2 corner in corners) (low, high) = (Vector2.Min(low, corner), Vector2.Max(high, corner));
                Each(low.x, low.y, high.x, high.y, (x, y, at) =>
                {
                    bool left = false, right = false;
                    for (int i = 0; i < corners.Length; i++)
                    {
                        Vector2 a = corners[i], b = corners[(i + 1) % corners.Length];
                        float side = (b.x - a.x) * (at.y - a.y) - (b.y - a.y) * (at.x - a.x);
                        // A hair too big, so that no gap is left between two that touch.
                        left |= side > 1e-4f;
                        right |= side < -1e-4f;
                    }
                    if (!left || !right) Over(x, y, colour);
                });
            }

            /// <summary>A round light. Solid out to this share of its radius, and fading from there.</summary>
            public void Glow(Vector2 middle, float radius, Color colour, float solid) =>
                Each(middle.x - radius, middle.y - radius, middle.x + radius, middle.y + radius, (x, y, at) =>
                {
                    float fade = Mathf.InverseLerp(1f, solid, Vector2.Distance(at, middle) / radius);
                    Over(x, y, new Color(colour.r, colour.g, colour.b, colour.a * fade * fade));
                });

            /// <param name="below">How much of the lower half there is: 1 for a ball, and less for something with a flat base.</param>
            public void Lumps(List<Lump> lumps, float below, Color lit, Color shade)
            {
                Vector2 low = Vector2.one * 1000f, high = -low;
                foreach (Lump lump in lumps) (low, high) = (Vector2.Min(low, lump.At - lump.Radius * 1.2f), Vector2.Max(high, lump.At + lump.Radius * 1.2f));
                Each(low.x, low.y, high.x, high.y, (x, y, at) =>
                {
                    float nearest = float.MinValue;
                    Vector3 facing = default;
                    foreach (Lump lump in lumps)
                        if (lump.Front(at, below, out float near, out Vector3 face) && near > nearest) (nearest, facing) = (near, face);
                    if (nearest > float.MinValue) Over(x, y, Color.Lerp(shade, lit, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.35f, 0.75f, Vector3.Dot(facing, Light)))));
                });
            }

            /// <summary>Haze that lies over everything painted so far, thickest at the bottom and gone this far above the horizon.</summary>
            public void Mist(Color colour, float up, float strength)
            {
                for (int i = 0; i < _dots.Length; i++)
                {
                    float thick = strength * Mathf.Clamp01(1f - i / _wide / ((up - _low) * _perDegree)), solid = _dots[i].a;
                    if (thick <= 0f || solid <= 0f) continue;
                    _dots[i] = Color.Lerp(_dots[i], colour, thick);
                    _dots[i].a = solid;
                }
            }

            public Texture2D Save(string name)
            {
                Texture2D picture = GardenArt.Draw(name, _wide / Fine, _high / Fine, (x, y) =>
                {
                    Color sum = Color.clear;
                    for (int i = 0; i < Fine * Fine; i++)
                    {
                        Color dot = _dots[(y * Fine + i / Fine) * _wide + x * Fine + i % Fine];
                        sum += new Color(dot.r * dot.a, dot.g * dot.a, dot.b * dot.a, dot.a);
                    }
                    if (sum.a <= 0f) return new Color(_empty.r, _empty.g, _empty.b, 0f);
                    return new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a / (Fine * Fine));
                }, true, TextureWrapMode.Repeat);
                // No smaller copies: the shader never asks for them.
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(picture));
                importer.maxTextureSize = 4096;
                importer.mipmapEnabled = false;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
                return picture;
            }
        }
    }
}
