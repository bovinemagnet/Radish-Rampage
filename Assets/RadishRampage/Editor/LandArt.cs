using System;
using System.Threading.Tasks;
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
                Ground = Lawn(), Walls = Soil(), Rough = 1f, Haze = horizon,
                Sky = SkyArt.Paint("Sky", new SkyArt.Weather
                {
                    Horizon = horizon, Middle = Hex(0x9AD6F2), Top = Hex(0x4FA8E4), CloudLit = Hex(0xFFFDF4), CloudShade = Hex(0xB9D3EA), Clouds = 11,
                    FarHills = Hex(0xA9D3DC), MiddleHills = Hex(0x93C7A9), Haze = 0.42f, Fields = new[] { Hex(0xA8D07C), Hex(0x93C478), Hex(0xBFDB93), Hex(0x86BC7F), Hex(0xCFE0A6) },
                    WoodsLit = Hex(0x7DB871), WoodsShade = Hex(0x4F9070), House = Hex(0xF6EAD6), Roof = Hex(0xCF8468)
                }),
                Sun = new Color(1f, 0.93f, 0.80f), SunStrength = 1.3f, SunPlace = new Vector2(48f, -35f),
                ShadeAbove = new Color(0.58f, 0.68f, 0.86f), ShadeAround = new Color(0.62f, 0.62f, 0.70f), ShadeBelow = new Color(0.42f, 0.40f, 0.36f),
                Dust = Hex(0xD9E0A0), Plants = Plants("Plants", "Grass", 0.13f), Stone = GardenArt.Stones("Stones", Swatch.Cream, Swatch.Timber, Swatch.TimberShade),
                Tuft = GardenArt.Tuft(), Tufts = 4200, Flowers = new[] { GardenArt.Daisy(), GardenArt.PinkFlower(), GardenArt.LilacFlower() },
                Behind = new[] { GardenArt.Shed(), GardenArt.BeanCanes(), GardenArt.WaterButt(), GardenArt.Hedge(), GardenArt.Hedge() },
                Tree = GardenArt.Tree(), OtherTree = GardenArt.BlossomTree(), Fence = GardenArt.FencePanel()
            };
        }

        /// <summary>The bottom of an enormous compost bin at sunset. The crowd is pale here, so the ground is dark and cool.</summary>
        public static MapLook Canyon()
        {
            Color horizon = Hex(0xF7CFA6);
            return new MapLook
            {
                Ground = Compost(), Walls = Layers("Rot", "Rot", "Compost", new Color(0.60f, 0.48f, 0.55f), new Color(0.62f, 0.50f, 0.66f), Hex(0x9A5F4C), Hex(0xC98A55), Hex(0x7C7A50), Hex(0xD8AE78), Hex(0x8E5658), Hex(0xB97A50), Hex(0xE0BE92)), Rough = 1f, Haze = horizon,
                Sky = SkyArt.Paint("Sunset", new SkyArt.Weather
                {
                    Horizon = horizon, Middle = Hex(0xEE9C93), Top = Hex(0x6E67B4), CloudLit = Hex(0xFFE3BE), CloudShade = Hex(0xC87F98), Clouds = 13,
                    FarHills = Hex(0xDB9C98), MiddleHills = Hex(0xB07F9A), Fields = new[] { Hex(0x9B6E8C), Hex(0xA87688), Hex(0x8E6788), Hex(0xB5807F) },
                    WoodsLit = Hex(0x96617C), WoodsShade = Hex(0x5F4471), House = Hex(0xC08C8E), Roof = Hex(0x7A5078), Window = Hex(0xFFE39A),
                    Disc = Hex(0xFFF0C2), DiscPlace = new Vector3(130f, 8.5f, 7f)
                }),
                Sun = new Color(1f, 0.80f, 0.56f), SunStrength = 1.45f, SunPlace = new Vector2(36f, -50f),
                ShadeAbove = new Color(0.66f, 0.62f, 0.86f), ShadeAround = new Color(0.68f, 0.58f, 0.68f), ShadeBelow = new Color(0.44f, 0.36f, 0.40f),
                Dust = Hex(0xB08E9C), Plants = Plants("Compost plants", "Compost", 0.05f), Stone = GardenArt.Stones("Clods", Swatch.Timber, Swatch.TimberShade, Swatch.Bark),
                Behind = new[] { GardenArt.GiantFork(), GardenArt.GiantSpade(), GardenArt.Wellington(), GardenArt.BeanTin(), GardenArt.PeelHeap() },
                Tuft = GardenArt.Straw(), Tufts = 1300, Flowers = new[] { GardenArt.EggShell(), GardenArt.Mushroom(), GardenArt.AppleCore() },
                Tree = GardenArt.Nettle(), OtherTree = GardenArt.SeedHead(), Fence = GardenArt.BinSlats()
            };
        }

        /// <summary>
        /// Moonlight through glass. It is a night, but nobody has to peer: the slabs are cool and still paler than the
        /// crowd, which is red, purple and green, and the moon lights that as brightly as the sun does elsewhere.
        /// </summary>
        public static MapLook Greenhouse()
        {
            Color horizon = Hex(0x7E9CC6);
            return new MapLook
            {
                Ground = Slabs(), Walls = Bricks(), Rough = 0f, Haze = horizon,
                Sky = SkyArt.Paint("Night", new SkyArt.Weather
                {
                    Horizon = horizon, Middle = Hex(0x3F5C9E), Top = Hex(0x18224F), CloudLit = Hex(0x9DB3DA), CloudShade = Hex(0x5670A8), Clouds = 7, Stars = 420,
                    FarHills = Hex(0x5876A6), MiddleHills = Hex(0x46639A), Fields = new[] { Hex(0x3D5A8C), Hex(0x425F8C), Hex(0x385382), Hex(0x4A6893) },
                    WoodsLit = Hex(0x3F6288), WoodsShade = Hex(0x243C68), House = Hex(0x6C83AE), Roof = Hex(0x33477A), Window = Hex(0xFFE39A),
                    Disc = Hex(0xF4F6EA), DiscPlace = new Vector3(208f, 15f, 6f), Ribs = Hex(0xC9D9EE)
                }),
                Sun = new Color(0.80f, 0.90f, 1f), SunStrength = 1.3f, SunPlace = new Vector2(50f, 28f),
                ShadeAbove = new Color(0.52f, 0.60f, 0.92f), ShadeAround = new Color(0.52f, 0.54f, 0.78f), ShadeBelow = new Color(0.34f, 0.36f, 0.50f),
                Dust = Hex(0x8494C4), Plants = Plants("Greenhouse plants", "Slabs", 0.05f), Stone = GardenArt.Stones("Rubble", Swatch.Cream, Swatch.Grey, Swatch.TimberShade),
                Behind = new[] { GardenArt.Staging(), GardenArt.TomatoPlant(), GardenArt.SeedPacket(), GardenArt.Trowel() },
                Tuft = GardenArt.Fern(), Tufts = 1300, Flowers = new[] { GardenArt.SeedlingPot(), GardenArt.PlantLabel(), GardenArt.Snail() },
                Tree = GardenArt.GiantPot(), OtherTree = GardenArt.GiantWateringCan(), Fence = GardenArt.GlassFrame()
            };
        }

        /// <summary>For whatever grows on this ground, and must be made after it.</summary>
        private static Material Plants(string name, string ground, float breeze)
        {
            GardenArt.GardenMaterial();
            var land = AssetDatabase.LoadAssetAtPath<Material>($"{GardenArt.Folder}/{ground}.mat");
            return GardenArt.SaveMaterial(name, m =>
            {
                m.shader = Shader.Find("Radish Rampage/Plant");
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{GardenArt.Folder}/GardenPalette.png"));
                m.SetTexture("_Lawn", land.GetTexture("_BaseMap"));
                m.SetColor("_Tip", new Color(1.10f, 1.13f, 1.04f));
                m.SetColor("_Deep", land.GetColor("_Deep"));
                m.SetFloat("_Breeze", breeze);
                m.enableInstancing = true;
            });
        }


        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>Damp and dry patches with a dusting of peelings and shells. One picture covers 32 metres.</summary>
        private static Material Compost()
        {
            const int size = 2048;
            Color damp = Hex(0x6B5468), dry = Hex(0x80667A), mould = Hex(0x5B4B66);
            Color[] scraps = { Hex(0xA98B86), Hex(0x97917A), Hex(0x4F3F58), Hex(0xC4A79A) };
            var paint = new Color[size * size];
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float patch = Noise(u, v, 6, 21) * 0.65f + Noise(u, v, 17, 22) * 0.35f + (Noise(u, v, 90, 23) - 0.5f) * 0.03f;
                    Color colour = Color.Lerp(damp, dry, Edge(0.5f - patch, 0.02f));
                    paint[y * size + x] = Color.Lerp(colour, mould, Edge(patch - 0.3f, 0.02f) * 0.7f);
                }
            });
            // Little curls of peel.
            var random = new System.Random(8);
            for (int i = 0; i < 1700; i++)
            {
                Color scrap = scraps[i % scraps.Length];
                Stroke(size, new Vector2(random.Next(size), random.Next(size)), (float)random.NextDouble() * Mathf.PI * 2f, 14f + random.Next(24), 6f + random.Next(4), ((float)random.NextDouble() - 0.5f) * 0.16f,
                    (index, cover) => paint[index] = Color.Lerp(paint[index], scrap, cover * 0.6f));
            }
            Texture2D compost = GardenArt.Draw("Compost", size, size, (x, y) => paint[y * size + x], false, TextureWrapMode.Repeat);
            return Land("Compost", m =>
            {
                Ground(m, compost, 0.22f, Hex(0x96705E), new Color(0.56f, 0.50f, 0.68f));
                m.SetColor("_Cap", Dry(0xAFA3AC, 0.45f));
            });
        }

        private static void Ground(Material m, Texture2D picture, float detail, Color worn, Color deep)
        {
            m.SetTexture("_BaseMap", picture);
            m.SetTexture("_Detail", Grit());
            m.SetFloat("_DetailSize", 4f);
            m.SetFloat("_DetailStrength", detail);
            m.SetColor("_Worn", worn);
            m.SetColor("_Deep", deep);
        }

        /// <summary>
        /// Crazy paving with moss and pale grit between the stones. No two edges line up, so none of them looks bent where
        /// the ground is. One picture covers 32 metres.
        /// </summary>
        private static Material Slabs()
        {
            const int size = 2048, across = 21;
            const float cell = size / (float)across, gap = 4.5f, rounded = 7f;
            Color[] stone = { Hex(0xAEBBC6), Hex(0xB9C4CC), Hex(0xA3B2C0), Hex(0xB1BAC9) };
            Color grit = Hex(0x93A3B2), moss = Hex(0x84AB9E);
            var random = new System.Random(31);
            var middles = new Vector2[across * across];
            var tones = new Color[across * across];
            for (int i = 0; i < middles.Length; i++)
            {
                middles[i] = new Vector2(i % across + 0.5f + ((float)random.NextDouble() - 0.5f) * 0.8f, i / across + 0.5f + ((float)random.NextDouble() - 0.5f) * 0.8f) * cell;
                // Here and there one is missing.
                tones[i] = random.Next(17) == 0 ? Color.clear : stone[random.Next(stone.Length)] * (0.95f + (float)random.NextDouble() * 0.1f);
            }
            var inside = new float[size * size];
            var stones = new int[size * size];
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++) inside[y * size + x] = Inside(x, y, out stones[y * size + x]) - gap;
            });
            Texture2D paving = GardenArt.Draw("Slabs", size, size, (x, y) =>
            {
                float u = x / (float)size, v = y / (float)size, within = inside[y * size + x];
                Color tone = tones[stones[y * size + x]];
                Color between = Color.Lerp(grit, moss, Edge(0.55f - Noise(u, v, 9, 32), 0.1f)) * (0.93f + Noise(u, v, 200, 34) * 0.14f);
                if (tone.a == 0f) return Solid(between);
                // The stones are a little higher than what is between them, and worn round the edges.
                if (within <= 0f) return Solid(between * Mathf.Lerp(0.9f, 0.8f, Mathf.Clamp01((within + gap) / gap)));
                float slope = inside[(y + 2 & (size - 1)) * size + x] - inside[(y - 2 & (size - 1)) * size + x];
                float bevel = Mathf.Clamp01(1f - within / rounded) * Mathf.Clamp(-slope * 0.4f, -1f, 1f);
                return Solid(Color.Lerp(between * 0.8f, tone * (0.97f + Noise(u, v, 60, 33) * 0.06f + bevel * 0.1f), within));
            }, false, TextureWrapMode.Repeat);
            return Land("Slabs", m =>
            {
                Ground(m, paving, 0.12f, Hex(0x6C9088), new Color(0.46f, 0.48f, 0.76f));
                m.SetColor("_BaseColor", new Color(0.74f, 0.76f, 0.84f));
                m.SetColor("_Mound", Hex(0x6B5450));
                // None of the joints show, or the wall would look like glass over the paving.
                m.SetColor("_Cap", Hex(0x93A0B4));
            });

            // How far it is, in dots, to the edge of the stone.
            float Inside(int x, int y, out int nearest)
            {
                var at = new Vector2(x, y);
                int column = Mathf.FloorToInt(x / cell), row = Mathf.FloorToInt(y / cell);
                Vector2 closest = default;
                float first = float.MaxValue, edge = float.MaxValue;
                nearest = 0;
                for (int i = 0; i < 25; i++)
                {
                    Vector2 middle = Middle(column + i % 5 - 2, row + i / 5 - 2, out int which);
                    float far = (middle - at).sqrMagnitude;
                    if (far < first) (first, closest, nearest) = (far, middle, which);
                }
                for (int i = 0; i < 25; i++)
                {
                    Vector2 middle = Middle(column + i % 5 - 2, row + i / 5 - 2, out _), between = middle - closest;
                    if (between.sqrMagnitude > 0.01f) edge = Mathf.Min(edge, Vector2.Dot((middle + closest) * 0.5f - at, between.normalized));
                }
                return edge;
            }

            Vector2 Middle(int column, int row, out int which)
            {
                int c = (column + across) % across, r = (row + across) % across;
                which = r * across + c;
                return middles[which] + new Vector2(column - c, row - r) * cell;
            }
        }

        private static Color Solid(Color colour) => new Color(colour.r, colour.g, colour.b, 1f);

        /// <summary>The sides of the raised beds, 8 metres high and wide. Each brick has a light top edge and a dark lower one.</summary>
        private static Material Bricks()
        {
            const int size = 1024, tall = 64, wide = 128, mortar = 5;
            Color[] bricks = { Hex(0xB8705C), Hex(0xC98068), Hex(0xA96456), Hex(0xBF7862), Hex(0xB46A5E) };
            Color between = Hex(0xBFA9A6);
            var random = new System.Random(41);
            var tones = new Color[size / tall * (size / wide)];
            for (int i = 0; i < tones.Length; i++) tones[i] = bricks[random.Next(bricks.Length)] * (random.Next(9) == 0 ? 0.82f : 0.95f + (float)random.NextDouble() * 0.1f);
            Texture2D wall = GardenArt.Draw("Bricks", size, size, (x, y) =>
            {
                float u = x / (float)size, v = y / (float)size;
                float worn = (Noise(u, v, 48, 42) - 0.5f) * 5f;
                int row = y / tall, across = (x + row % 2 * wide / 2) & (size - 1);
                float side = Mathf.Min(across % wide, wide - 1 - across % wide) + worn, low = y % tall + worn, high = tall - 1 - y % tall + worn;
                float inside = Mathf.Min(side, Mathf.Min(low, high)) - mortar;
                Color brick = tones[row * (size / wide) + across / wide] * (0.95f + Noise(u, v, 90, 43) * 0.1f);
                if (inside < 4f) brick *= high - mortar < 4f ? 1.16f : low - mortar < 4f ? 0.84f : 1f;
                return Solid(Color.Lerp(between * (0.9f + Noise(u, v, 110, 44) * 0.2f) * (high < mortar ? 0.8f : 1f), brick, Mathf.Clamp01(inside + 0.5f)));
            }, false, TextureWrapMode.Repeat);
            return Land("Bricks", m => Wall(m, wall, new Color(0.62f, 0.60f, 0.72f), new Color(0.55f, 0.55f, 0.75f), 0.08f));
        }

        /// <summary>
        /// A mown lawn: pale stripes, clumps of clover and dry patches, with ragged edges as grass has. It is kept lighter
        /// and yellower than any vegetable, so that a green crowd stands out on it. One picture covers 32 metres.
        /// </summary>
        public static Material Lawn()
        {
            const int size = 1024, stripes = 8;
            Color pale = Hex(0xB9D062), mown = Hex(0xA3C254), clover = Hex(0x8DB24C), dry = Hex(0xCDD672);
            Texture2D lawn = GardenArt.Draw("Grass", size, size, (x, y) =>
            {
                float u = x / (float)size, v = y / (float)size;
                float ragged = (Noise(u, v, 64, 6) - 0.5f) * 0.5f + (Noise(u, v, 170, 7) - 0.5f) * 0.5f;
                float across = Mathf.Repeat((u + (Noise(u, v, 8, 1) - 0.5f) * 0.05f + ragged * 0.012f) * stripes, 2f);
                Color colour = Color.Lerp(mown, pale, Edge(Mathf.Min(Mathf.Abs(across - 0.5f), Mathf.Abs(across - 2.5f)) - 0.5f, 0.06f));
                float patch = Noise(u, v, 7, 2) * 0.65f + Noise(u, v, 19, 3) * 0.35f + ragged * 0.11f;
                colour = Color.Lerp(colour, clover, Edge(patch - 0.34f, 0.03f) * 0.45f);
                return Color.Lerp(colour, dry, Edge(0.68f - patch, 0.03f) * 0.5f);
            }, false, TextureWrapMode.Repeat);
            return Land("Grass", m =>
            {
                m.SetTexture("_BaseMap", lawn);
                m.SetTexture("_Detail", Blades());
                m.SetFloat("_DetailSize", 4.6f);
                m.SetFloat("_DetailStrength", 0.2f);
                m.SetColor("_Worn", Hex(0xC79A62));
                m.SetColor("_Deep", new Color(0.50f, 0.58f, 0.66f));
                m.SetColor("_Cap", Dry(0xD2C884, 0.5f));
            });
        }

        /// <summary>
        /// What grows on top of a rock has dried in the sun. In the colour of the ground, seen from above, the top and
        /// the ground at its foot would be one flat field.
        /// </summary>
        private static Color Dry(int colour, float strength)
        {
            Color dry = Hex(colour);
            dry.a = strength;
            return dry;
        }

        /// <summary>Short strokes every way, light and dark, which only show close up. Mid grey changes nothing.</summary>
        private static Texture2D Blades()
        {
            const int size = 1024;
            float[] paint = Grey(size);
            var random = new System.Random(4);
            for (int i = 0; i < 5200; i++)
            {
                float tone = i % 2 == 0 ? 0.30f + (float)random.NextDouble() * 0.12f : 0.60f + (float)random.NextDouble() * 0.16f;
                Stroke(size, new Vector2(random.Next(size), random.Next(size)), (float)random.NextDouble() * Mathf.PI * 2f, 18f + random.Next(26), 4.2f, (float)random.NextDouble() * 0.06f - 0.03f,
                    (index, cover) => paint[index] = Mathf.Lerp(paint[index], tone, cover * 0.8f));
            }
            return Greys("Blades", size, paint);
        }

        /// <summary>Earth and grit: little stones, each with a light side and a dark one.</summary>
        private static Texture2D Grit()
        {
            const int size = 512;
            float[] paint = Grey(size);
            var random = new System.Random(14);
            for (int i = 0; i < 420; i++)
            {
                var at = new Vector2(random.Next(size), random.Next(size));
                float radius = 2f + (float)(random.NextDouble() * random.NextDouble()) * 11f, tone = 0.42f + (float)random.NextDouble() * 0.16f;
                Pebble(paint, size, at, radius, random, tone);
            }
            for (int i = 0; i < 500; i++)
            {
                float tone = i % 2 == 0 ? 0.36f : 0.62f;
                Stroke(size, new Vector2(random.Next(size), random.Next(size)), (float)random.NextDouble() * 6.3f, 4f + random.Next(8), 1.6f, 0.1f, (index, cover) => paint[index] = Mathf.Lerp(paint[index], tone, cover * 0.7f));
            }
            return Greys("Grit", size, paint);
        }

        private static float[] Grey(int size)
        {
            var paint = new float[size * size];
            for (int i = 0; i < paint.Length; i++) paint[i] = 0.5f;
            return paint;
        }

        private static Texture2D Greys(string name, int size, float[] paint) =>
            GardenArt.Draw(name, size, size, (x, y) => new Color(paint[y * size + x], paint[y * size + x], paint[y * size + x]), false, TextureWrapMode.Repeat, false);

        /// <summary>A tapering, bent stroke with clean edges, which goes on at the other side of the picture.</summary>
        /// <param name="dab">Gets a dot, and how much of it is covered.</param>
        private static void Stroke(int size, Vector2 from, float turn, float length, float wide, float bend, Action<int, float> dab)
        {
            Vector2 at = from;
            for (float gone = 0f; gone < length; gone += 0.5f, turn += bend * 0.5f)
            {
                at += new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 0.5f;
                float radius = wide * 0.5f * (1f - gone / length) + 0.35f;
                for (int y = Mathf.FloorToInt(at.y - radius - 1f); y <= at.y + radius + 1f; y++)
                    for (int x = Mathf.FloorToInt(at.x - radius - 1f); x <= at.x + radius + 1f; x++)
                    {
                        float cover = Mathf.Clamp01(radius + 0.5f - Vector2.Distance(at, new Vector2(x, y)));
                        if (cover > 0f) dab((y & (size - 1)) * size + (x & (size - 1)), cover);
                    }
            }
        }

        /// <summary>A stone with corners, light above and dark below.</summary>
        private static void Pebble(float[] paint, int size, Vector2 at, float radius, System.Random random, float tone)
        {
            int corners = 5 + random.Next(3);
            float turn = (float)random.NextDouble() * 6.3f, flat = 0.6f + (float)random.NextDouble() * 0.35f;
            for (int y = Mathf.FloorToInt(-radius - 2f); y <= radius + 2f; y++)
                for (int x = Mathf.FloorToInt(-radius - 2f); x <= radius + 2f; x++)
                {
                    var off = new Vector2(x, y / flat);
                    float round = Mathf.Repeat(Mathf.Atan2(off.y, off.x) + turn, Mathf.PI * 2f / corners) - Mathf.PI / corners;
                    float inside = radius * Mathf.Cos(Mathf.PI / corners) / Mathf.Cos(round) - off.magnitude;
                    float cover = Mathf.Clamp01(inside + 0.5f), under = Mathf.Clamp01(inside + 2f);
                    if (under <= 0f) continue;
                    int index = (Mathf.FloorToInt(at.y) + y & (size - 1)) * size + (Mathf.FloorToInt(at.x) + x & (size - 1));
                    float lit = tone + (off.y > -off.x * 0.4f + radius * 0.1f ? 0.18f : -0.04f);
                    paint[index] = Mathf.Lerp(Mathf.Lerp(paint[index], 0.3f, under * 0.8f), lit, cover);
                }
        }

        public static Material Soil() => Layers("Cliff", "Soil", "Grass", new Color(0.62f, 0.55f, 0.50f), new Color(0.62f, 0.55f, 0.66f), Hex(0xB47D56), Hex(0xCD976A), Hex(0xBE885F), Hex(0xDCAF7E), Hex(0xC69065), Hex(0xB47D56), Hex(0xD6A373));

        /// <summary>A material for ground or walls, which fades where it would hide Radish.</summary>
        private static Material Land(string name, Action<Material> set) => GardenArt.SaveMaterial(name, m =>
        {
            m.shader = Shader.Find(LandShader);
            set(m);
        });

        /// <summary>
        /// Layers of soil with clean, wavering edges, each a little darker where the next one hangs over it. 8 metres high
        /// and wide.
        /// </summary>
        private static Material Layers(string picture, string name, string ground, Color topsoil, Color deep, params Color[] layers)
        {
            const int size = 512;
            Texture2D soil = GardenArt.Draw(picture, size, size, (x, y) =>
            {
                float u = x / (float)size, v = y / (float)size;
                float height = Mathf.Repeat(v + (Noise(u, v, 4, 5) - 0.5f) * 0.10f + (Noise(u, v, 14, 6) - 0.5f) * 0.025f, 1f) * layers.Length;
                int layer = Mathf.Min((int)height, layers.Length - 1);
                float up = height - layer;
                Color colour = Color.Lerp(layers[(layer + layers.Length - 1) % layers.Length], layers[layer], Mathf.Clamp01(up * 26f));
                // The one above hangs over a little, and its shade is ragged.
                colour *= Mathf.Lerp(0.86f, 1f, Edge(up - 0.86f + (Noise(u, v, 40, 8) - 0.5f) * 0.12f, 0.03f));
                colour.a = 1f;
                return colour;
            }, false, TextureWrapMode.Repeat);
            var land = AssetDatabase.LoadAssetAtPath<Material>($"{GardenArt.Folder}/{ground}.mat");
            return Land(name, m =>
            {
                Wall(m, soil, topsoil, deep, 0.22f);
                m.SetTexture("_Foot", land.GetTexture("_BaseMap"));
                m.SetColor("_FootWorn", land.GetColor("_Worn"));
            });
        }

        private static void Wall(Material m, Texture2D picture, Color top, Color deep, float detail)
        {
            m.SetTexture("_BaseMap", picture);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_Detail", Grit());
            m.SetFloat("_DetailSize", 4f);
            m.SetFloat("_DetailStrength", detail);
            m.SetColor("_Worn", top);
            m.SetColor("_Deep", deep);
            m.SetFloat("_Wall", 1f);
            m.EnableKeyword("_WALL");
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
