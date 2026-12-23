using System;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.EditorTools
{
    /// <summary>Paints the big things that everything else is seen against: the lawn, the cliffs and the sky.</summary>
    internal static class LandArt
    {
        // The haze in the distance is the colour of the horizon, so the far bank melts into the sky.
        public static readonly Color Horizon = new Color32(0xD3, 0xEC, 0xEE, 255);

        /// <summary>
        /// A mown lawn: pale stripes, clumps of clover and dry patches. It is kept lighter and yellower than any
        /// vegetable, so that a green crowd stands out on it. One picture covers 32 metres.
        /// </summary>
        public static Material Lawn()
        {
            const int size = 1024, stripes = 8;
            Color pale = new Color32(0xB6, 0xCE, 0x63, 255), mown = new Color32(0x9C, 0xBC, 0x50, 255);
            Color clover = new Color32(0x85, 0xAB, 0x49, 255), dry = new Color32(0xCB, 0xD4, 0x74, 255);
            var paint = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float wobble = (Noise(u, v, 16, 1) - 0.5f) * 0.05f;
                    float across = Mathf.Repeat((u + wobble) * stripes, 2f);
                    float stripe = Edge(Mathf.Min(Mathf.Abs(across - 0.5f), Mathf.Abs(across - 2.5f)) - 0.5f, 0.02f);
                    float patch = Noise(u, v, 7, 2) * 0.65f + Noise(u, v, 19, 3) * 0.35f;
                    Color colour = Color.Lerp(mown, pale, stripe);
                    colour = Color.Lerp(colour, clover, Edge(patch - 0.31f, 0.006f) * 0.6f);
                    paint[y * size + x] = Color.Lerp(colour, dry, Edge(0.7f - patch, 0.006f) * 0.45f);
                }
            }

            // Small tufts, each two strokes in a V.
            var random = new System.Random(4);
            for (int i = 0; i < 1500; i++)
            {
                int x = random.Next(size), y = random.Next(size), tall = 7 + random.Next(6);
                Color ink = i % 3 == 0 ? dry : clover;
                foreach (int lean in new[] { -1, 1 })
                    for (int step = 0; step < tall; step++)
                        for (int wide = 0; wide < 2; wide++)
                        {
                            int at = ((y + step) & (size - 1)) * size + ((x + lean * (2 + step / 2) + wide) & (size - 1));
                            paint[at] = Color.Lerp(paint[at], ink, 0.8f);
                        }
            }

            Texture2D lawn = GardenArt.Draw("Grass", size, size, (x, y) => paint[y * size + x], false, TextureWrapMode.Repeat);
            return GardenArt.SaveMaterial("Grass", m => m.SetTexture("_BaseMap", lawn));
        }

        /// <summary>Layers of soil, 8 metres high and wide.</summary>
        public static Material Cliff()
        {
            const int size = 256;
            Color[] layers =
            {
                new Color32(0xB4, 0x7D, 0x56, 255), new Color32(0xCD, 0x97, 0x6A, 255), new Color32(0xBE, 0x88, 0x5F, 255), new Color32(0xDC, 0xAF, 0x7E, 255),
                new Color32(0xC6, 0x90, 0x65, 255), new Color32(0xB4, 0x7D, 0x56, 255), new Color32(0xD6, 0xA3, 0x73, 255)
            };
            Texture2D soil = GardenArt.Draw("Cliff", size, size, (x, y) =>
            {
                float u = x / (float)size, v = y / (float)size;
                float height = Mathf.Repeat(v + (Noise(u, v, 5, 5) - 0.5f) * 0.09f, 1f) * layers.Length;
                int layer = Mathf.Min((int)height, layers.Length - 1);
                return Color.Lerp(layers[(layer + layers.Length - 1) % layers.Length], layers[layer], Mathf.Clamp01((height - layer) * 8f));
            }, false, TextureWrapMode.Repeat);
            return GardenArt.SaveMaterial("Soil", m =>
            {
                m.SetTexture("_BaseMap", soil);
                m.SetColor("_BaseColor", Color.white);
            });
        }

        /// <summary>Blue above, hazy below, with far hills and flat-bottomed clouds.</summary>
        public static Material Sky()
        {
            const int width = 2048, height = 512;
            const float perDegree = width / 180f;
            var paint = new Color[width * height];
            for (int i = 0; i < paint.Length; i++) paint[i] = new Color(1f, 1f, 1f, 0f);

            var random = new System.Random(11);
            for (int i = 0; i < 11; i++)
            {
                float middle = (i + 0.2f + (float)random.NextDouble() * 0.6f) * width / 11f;
                float bottom = (i % 2 == 0 ? 10f : 21f) + (float)random.NextDouble() * 6f;
                PaintCloud(paint, width, height, middle, bottom * perDegree, (2f + (float)random.NextDouble() * 1.8f) * perDegree, random);
            }
            PaintHills(paint, width, new Color32(0xB4, 0xDC, 0xDC, 255), 5.6f * perDegree, 1.9f * perDegree, 3, 0.4f);
            PaintHills(paint, width, new Color32(0x98, 0xCB, 0xB9, 255), 3.4f * perDegree, 1.5f * perDegree, 5, 2.1f);

            Texture2D band = GardenArt.Draw("Sky", width, height, (x, y) => paint[y * width + x], true, TextureWrapMode.Repeat);
            // No smaller copies: the shader never asks for them.
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(band));
            importer.mipmapEnabled = false;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            string path = $"{GardenArt.Folder}/Sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Radish Rampage/Sky"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.SetTexture("_Band", band);
            sky.SetColor("_Horizon", Horizon);
            sky.SetColor("_Middle", new Color32(0x9A, 0xD6, 0xF2, 255));
            sky.SetColor("_Top", new Color32(0x4F, 0xA8, 0xE4, 255));
            EditorUtility.SetDirty(sky);
            return sky;
        }

        private static void PaintCloud(Color[] paint, int width, int height, float middle, float bottom, float size, System.Random random)
        {
            Color lit = new Color32(0xFF, 0xFD, 0xF4, 255), shade = new Color32(0xCF, 0xE3, 0xF1, 255);
            // Big in the middle and small at the ends.
            var puffs = new (float x, float y, float radius)[5];
            for (int i = 0; i < puffs.Length; i++)
            {
                float side = (i - 2) * 0.95f;
                float radius = size * (1.15f - Mathf.Abs(side) * 0.3f) * (0.85f + (float)random.NextDouble() * 0.3f);
                puffs[i] = (middle + side * size, bottom + radius * 0.35f, radius);
            }

            for (int y = Mathf.Max(0, (int)bottom - 1); y < Mathf.Min(height, bottom + size * 2.2f); y++)
            {
                for (int x = (int)(middle - size * 4f); x < middle + size * 4f; x++)
                {
                    float inside = float.MinValue, lower = float.MinValue;
                    foreach ((float px, float py, float radius) in puffs)
                    {
                        inside = Mathf.Max(inside, radius - Vector2.Distance(new Vector2(x, y), new Vector2(px, py)));
                        lower = Mathf.Max(lower, radius - Vector2.Distance(new Vector2(x, y), new Vector2(px - size * 0.12f, py + size * 0.42f)));
                    }
                    float cover = Mathf.Clamp01(Mathf.Min(inside, y - bottom) * 0.5f + 0.5f);
                    if (cover <= 0f) continue;
                    int at = y * width + (x + width) % width;
                    Color colour = Color.Lerp(shade, lit, Mathf.Clamp01(lower * 0.5f + 0.5f));
                    colour.a = Mathf.Max(paint[at].a, cover);
                    paint[at] = colour;
                }
            }
        }

        private static void PaintHills(Color[] paint, int width, Color colour, float tall, float swing, int waves, float start)
        {
            for (int x = 0; x < width; x++)
            {
                float round = x * Mathf.PI * 2f / width;
                float top = tall + swing * (Mathf.Sin(round * waves + start) * 0.6f + Mathf.Sin(round * (waves * 2 + 1) + start * 3f) * 0.4f);
                for (int y = 0; y <= top + 1f; y++)
                {
                    // Hazier towards the ground.
                    Color hill = Color.Lerp(Horizon, colour, 0.35f + 0.65f * Mathf.Clamp01(y / top));
                    float cover = Mathf.Clamp01(top - y);
                    int at = y * width + x;
                    hill = Color.Lerp(paint[at], hill, cover);
                    hill.a = Mathf.Max(paint[at].a, cover);
                    paint[at] = hill;
                }
            }
        }

        /// <summary>1 below nought and 0 above it, with a soft edge this wide.</summary>
        private static float Edge(float value, float softness) => Mathf.Clamp01(0.5f - value / softness);

        /// <summary>Smooth lumps from 0 to 1 that meet up at the edges of the picture.</summary>
        private static float Noise(float u, float v, int lumps, int seed)
        {
            float x = u * lumps, y = v * lumps;
            int left = Mathf.FloorToInt(x), low = Mathf.FloorToInt(y);
            float fx = Mathf.SmoothStep(0f, 1f, x - left), fy = Mathf.SmoothStep(0f, 1f, y - low);
            return Mathf.Lerp(Mathf.Lerp(Lump(left, low), Lump(left + 1, low), fx), Mathf.Lerp(Lump(left, low + 1), Lump(left + 1, low + 1), fx), fy);

            float Lump(int i, int j)
            {
                uint hash = (uint)(i % lumps) * 374761393u + (uint)(j % lumps) * 668265263u + (uint)seed * 2246822519u;
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                return ((hash ^ (hash >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
