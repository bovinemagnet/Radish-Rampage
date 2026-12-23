using System;
using UnityEditor;
using UnityEngine;

namespace RadishRampage.EditorTools
{
    /// <summary>Paints the big things that everything else is seen against: the ground, the cliffs and the sky of each map.</summary>
    internal static class LandArt
    {
        public const string LandShader = "Radish Rampage/Land";

        /// <summary>A sunny morning: warm sun and cool shade.</summary>
        public static MapLook Allotment()
        {
            // The haze in the distance is the colour of the horizon, so the far bank melts into the sky.
            Color horizon = Hex(0xD3ECEE);
            return new MapLook
            {
                Ground = Lawn(), Walls = Soil(), Haze = horizon,
                Sky = Sky("Sky", horizon, Hex(0x9AD6F2), Hex(0x4FA8E4), Hex(0xB4DCDC), Hex(0x98CBB9), Hex(0xFFFDF4), Hex(0xCFE3F1)),
                Sun = new Color(1f, 0.93f, 0.80f), SunStrength = 1.3f, SunPlace = new Vector2(48f, -35f),
                ShadeAbove = new Color(0.58f, 0.68f, 0.86f), ShadeAround = new Color(0.62f, 0.62f, 0.70f), ShadeBelow = new Color(0.42f, 0.40f, 0.36f),
                Tuft = GardenArt.Tuft(), Flowers = new[] { GardenArt.Daisy(), GardenArt.PinkFlower(), GardenArt.LilacFlower() },
                Tree = GardenArt.Tree(), OtherTree = GardenArt.BlossomTree(), Fence = GardenArt.FencePanel()
            };
        }

        /// <summary>The bottom of an enormous compost bin at sunset. The crowd is pale here, so the ground is dark and cool.</summary>
        public static MapLook Canyon()
        {
            Color horizon = Hex(0xF7CFA6);
            return new MapLook
            {
                Ground = Compost(), Walls = Layers("Rot", "Rot", Hex(0x9A5F4C), Hex(0xC98A55), Hex(0x7C7A50), Hex(0xD8AE78), Hex(0x8E5658), Hex(0xB97A50), Hex(0xE0BE92)), Haze = horizon,
                Sky = Sky("Sunset", horizon, Hex(0xEE9C93), Hex(0x6E67B4), Hex(0xE3A894), Hex(0xB98397), Hex(0xFFE9C9), Hex(0xDE93A0)),
                Sun = new Color(1f, 0.80f, 0.56f), SunStrength = 1.45f, SunPlace = new Vector2(36f, -50f),
                ShadeAbove = new Color(0.66f, 0.62f, 0.86f), ShadeAround = new Color(0.68f, 0.58f, 0.68f), ShadeBelow = new Color(0.44f, 0.36f, 0.40f),
                Tuft = GardenArt.Straw(), Flowers = new[] { GardenArt.EggShell(), GardenArt.Mushroom(), GardenArt.AppleCore() },
                Tree = GardenArt.GiantFork(), OtherTree = GardenArt.GiantSpade(), Fence = GardenArt.BinSlats()
            };
        }

        /// <summary>
        /// Moonlight through glass. It is a night with no darkness in it: the slabs are pale and cool, because the crowd
        /// here is red, purple and green, and the moon lights it as brightly as the sun does elsewhere.
        /// </summary>
        public static MapLook Greenhouse()
        {
            Color horizon = Hex(0x7E9CC6);
            return new MapLook
            {
                Ground = Slabs(), Walls = Bricks(), Haze = horizon,
                Sky = Sky("Night", horizon, Hex(0x3F5C9E), Hex(0x18224F), Hex(0x5876A6), Hex(0x3D5789), Hex(0x9DB3DA), Hex(0x6E87B8), 260),
                Sun = new Color(0.80f, 0.90f, 1f), SunStrength = 1.3f, SunPlace = new Vector2(50f, 28f),
                ShadeAbove = new Color(0.52f, 0.60f, 0.92f), ShadeAround = new Color(0.52f, 0.54f, 0.78f), ShadeBelow = new Color(0.34f, 0.36f, 0.50f),
                Tuft = GardenArt.Fern(), Flowers = new[] { GardenArt.SeedlingPot(), GardenArt.PlantLabel(), GardenArt.Snail() },
                Tree = GardenArt.GiantPot(), OtherTree = GardenArt.GiantWateringCan(), Fence = GardenArt.GlassFrame()
            };
        }

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>Damp and dry patches with a dusting of peelings and shells. One picture covers 32 metres.</summary>
        private static Material Compost()
        {
            const int size = 1024;
            Color damp = Hex(0x6B5468), dry = Hex(0x80667A), mould = Hex(0x5B4B66);
            Color[] scraps = { Hex(0xA98B86), Hex(0x97917A), Hex(0x4F3F58), Hex(0xC4A79A) };
            var paint = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float patch = Noise(u, v, 6, 21) * 0.65f + Noise(u, v, 17, 22) * 0.35f;
                    Color colour = Color.Lerp(damp, dry, Edge(0.5f - patch, 0.006f));
                    colour = Color.Lerp(colour, mould, Edge(patch - 0.3f, 0.006f) * 0.8f);
                    paint[y * size + x] = colour;
                }
            }

            // Little curls of peel, each a short bent stroke.
            var random = new System.Random(8);
            for (int i = 0; i < 1700; i++)
            {
                int x = random.Next(size), y = random.Next(size), length = 5 + random.Next(9);
                float turn = (float)random.NextDouble() * Mathf.PI * 2f, bend = ((float)random.NextDouble() - 0.5f) * 0.25f;
                float px = x, py = y;
                for (int step = 0; step < length; step++, turn += bend)
                {
                    px += Mathf.Cos(turn);
                    py += Mathf.Sin(turn);
                    for (int wide = 0; wide < 3; wide++)
                    {
                        int at = (((int)py + wide) & (size - 1)) * size + ((int)px & (size - 1));
                        paint[at] = Color.Lerp(paint[at], scraps[i % scraps.Length], 0.75f);
                    }
                }
            }

            Texture2D compost = GardenArt.Draw("Compost", size, size, (x, y) => paint[y * size + x], false, TextureWrapMode.Repeat);
            return Land("Compost", m => m.SetTexture("_BaseMap", compost));
        }

        /// <summary>Paving, two metres a slab, with moss in the cracks. One picture covers 32 metres.</summary>
        private static Material Slabs()
        {
            const int size = 1024, slab = 64, crack = 2;
            Color[] stone = { Hex(0x8FB0C4), Hex(0x9ABACB), Hex(0x86A7BD), Hex(0x93B4C2) };
            Color gap = Hex(0x5F7F98), moss = Hex(0x6FA08E);
            var random = new System.Random(31);
            var tones = new int[size / slab * (size / slab)];
            for (int i = 0; i < tones.Length; i++) tones[i] = random.Next(stone.Length);
            Texture2D paving = GardenArt.Draw("Slabs", size, size, (x, y) =>
            {
                int row = y / slab, across = (x + row % 2 * slab / 2) & (size - 1);
                float u = x / (float)size, v = y / (float)size, mossy = Noise(u, v, 9, 32);
                int edge = Mathf.Min(Mathf.Min(across % slab, slab - 1 - across % slab), Mathf.Min(y % slab, slab - 1 - y % slab));
                if (edge < crack + (mossy > 0.6f ? 2 : 0)) return mossy > 0.55f ? moss : gap;
                return Color.Lerp(stone[tones[row * (size / slab) + across / slab]], gap, Edge(Noise(u, v, 40, 33) - 0.2f, 0.02f) * 0.35f);
            }, false, TextureWrapMode.Repeat);
            return Land("Slabs", m => m.SetTexture("_BaseMap", paving));
        }

        /// <summary>The sides of the raised beds, 8 metres high and wide.</summary>
        private static Material Bricks()
        {
            const int size = 256, tall = 32, wide = 64;
            Color[] bricks = { Hex(0xB8705C), Hex(0xC98068), Hex(0xA96456), Hex(0xBF7862) };
            Color mortar = Hex(0xDCC4BC);
            var random = new System.Random(41);
            var tones = new int[size / tall * (size / wide)];
            for (int i = 0; i < tones.Length; i++) tones[i] = random.Next(bricks.Length);
            Texture2D wall = GardenArt.Draw("Bricks", size, size, (x, y) =>
            {
                int row = y / tall, across = (x + row % 2 * wide / 2) & (size - 1);
                return y % tall < 3 || across % wide < 3 ? mortar : bricks[tones[row * (size / wide) + across / wide]];
            }, false, TextureWrapMode.Repeat);
            return Land("Bricks", m =>
            {
                m.SetTexture("_BaseMap", wall);
                m.SetColor("_BaseColor", Color.white);
            });
        }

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
            return Land("Grass", m => m.SetTexture("_BaseMap", lawn));
        }

        public static Material Soil() => Layers("Cliff", "Soil", Hex(0xB47D56), Hex(0xCD976A), Hex(0xBE885F), Hex(0xDCAF7E), Hex(0xC69065), Hex(0xB47D56), Hex(0xD6A373));

        /// <summary>A material for ground or walls, which fades where it would hide Radish.</summary>
        private static Material Land(string name, Action<Material> set) => GardenArt.SaveMaterial(name, m =>
        {
            m.shader = Shader.Find(LandShader);
            set(m);
        });

        /// <summary>Layers of soil, 8 metres high and wide.</summary>
        private static Material Layers(string picture, string name, params Color[] layers)
        {
            const int size = 256;
            Texture2D soil = GardenArt.Draw(picture, size, size, (x, y) =>
            {
                float u = x / (float)size, v = y / (float)size;
                float height = Mathf.Repeat(v + (Noise(u, v, 5, 5) - 0.5f) * 0.09f, 1f) * layers.Length;
                int layer = Mathf.Min((int)height, layers.Length - 1);
                return Color.Lerp(layers[(layer + layers.Length - 1) % layers.Length], layers[layer], Mathf.Clamp01((height - layer) * 8f));
            }, false, TextureWrapMode.Repeat);
            return Land(name, m =>
            {
                m.SetTexture("_BaseMap", soil);
                m.SetColor("_BaseColor", Color.white);
            });
        }

        /// <summary>One colour above, hazy below, with far hills and flat-bottomed clouds.</summary>
        private static Material Sky(string name, Color horizon, Color middle, Color top, Color farHills, Color nearHills, Color cloud, Color cloudShade, int stars = 0)
        {
            const int width = 2048, height = 512;
            const float perDegree = width / 180f;
            var paint = new Color[width * height];
            for (int i = 0; i < paint.Length; i++) paint[i] = new Color(1f, 1f, 1f, 0f);

            var twinkles = new System.Random(23);
            for (int i = 0; i < stars; i++)
            {
                int x = twinkles.Next(width - 3), y = height / 5 + twinkles.Next(height * 4 / 5 - 3), big = i % 5 == 0 ? 3 : 2;
                for (int at = 0; at < big * big; at++) paint[(y + at / big) * width + x + at % big] = new Color(1f, 0.98f, 0.9f, 0.9f);
            }

            var random = new System.Random(11);
            for (int i = 0; i < 11; i++)
            {
                float across = (i + 0.2f + (float)random.NextDouble() * 0.6f) * width / 11f;
                float bottom = (i % 2 == 0 ? 10f : 21f) + (float)random.NextDouble() * 6f;
                PaintCloud(paint, width, height, across, bottom * perDegree, (2f + (float)random.NextDouble() * 1.8f) * perDegree, random, cloud, cloudShade);
            }
            PaintHills(paint, width, horizon, farHills, 5.6f * perDegree, 1.9f * perDegree, 3, 0.4f);
            PaintHills(paint, width, horizon, nearHills, 3.4f * perDegree, 1.5f * perDegree, 5, 2.1f);

            Texture2D band = GardenArt.Draw(name, width, height, (x, y) => paint[y * width + x], true, TextureWrapMode.Repeat);
            // No smaller copies: the shader never asks for them.
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(band));
            importer.mipmapEnabled = false;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            string path = $"{GardenArt.Folder}/{name}.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Radish Rampage/Sky"));
                AssetDatabase.CreateAsset(sky, path);
            }
            sky.SetTexture("_Band", band);
            sky.SetColor("_Horizon", horizon);
            sky.SetColor("_Middle", middle);
            sky.SetColor("_Top", top);
            EditorUtility.SetDirty(sky);
            return sky;
        }

        private static void PaintCloud(Color[] paint, int width, int height, float middle, float bottom, float size, System.Random random, Color lit, Color shade)
        {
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

        private static void PaintHills(Color[] paint, int width, Color horizon, Color colour, float tall, float swing, int waves, float start)
        {
            for (int x = 0; x < width; x++)
            {
                float round = x * Mathf.PI * 2f / width;
                float top = tall + swing * (Mathf.Sin(round * waves + start) * 0.6f + Mathf.Sin(round * (waves * 2 + 1) + start * 3f) * 0.4f);
                for (int y = 0; y <= top + 1f; y++)
                {
                    // Hazier towards the ground.
                    Color hill = Color.Lerp(horizon, colour, 0.35f + 0.65f * Mathf.Clamp01(y / top));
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
