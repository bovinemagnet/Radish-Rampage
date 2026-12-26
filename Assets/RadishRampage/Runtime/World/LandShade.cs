using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// One small picture of a whole garden from above, with all that makes the ground look solid: where rocks and
    /// hills keep the sun off, the dimness at the foot of a cliff, and where the grass is worn. It is worked out once,
    /// when the map is made, so the phone has no shadow of the land to draw.
    /// </summary>
    public static class LandShade
    {
        private const int Side = 512;
        // How far round a pot or a flower the ground is dimmed, and how much light is left right under it.
        private const float ThingRadius = 0.62f;
        private const float ThingLight = 0.35f;
        private static readonly int Picture = Shader.PropertyToID("_LandShade");
        private static readonly int Place = Shader.PropertyToID("_LandShadePlace");

        /// <param name="toSun">Which way the sun is.</param>
        public static Texture2D Paint(in HeightField ground, Vector3 toSun)
        {
            var picture = new Texture2D(Side, Side, TextureFormat.RGBA32, false, true) { name = "Land shade", wrapMode = TextureWrapMode.Clamp };
            new PaintJob { Ground = ground, ToSun = toSun, Pixels = picture.GetRawTextureData<Color32>() }.Schedule(Side, 8).Complete();
            picture.Apply(false, false);
            Shader.SetGlobalTexture(Picture, picture);
            Shader.SetGlobalVector(Place, new Vector4(0.5f / ground.HalfSize, 0f, 0f, 0f));
            return picture;
        }

        /// <summary>Dims the ground round things too small to cast a shadow of their own, so that they stand on it instead of over it.</summary>
        public static void Dim(Texture2D picture, in HeightField ground, IEnumerable<Matrix4x4> things)
        {
            NativeArray<Color32> pixels = picture.GetRawTextureData<Color32>();
            float dotsPerMetre = Side * 0.5f / ground.HalfSize, radius = ThingRadius * dotsPerMetre;
            foreach (Matrix4x4 thing in things)
            {
                float2 at = (new float2(thing.m03, thing.m23) + ground.HalfSize) * dotsPerMetre - 0.5f;
                int2 from = math.max(0, (int2)math.ceil(at - radius)), to = math.min(Side - 1, (int2)math.floor(at + radius));
                for (int y = from.y; y <= to.y; y++)
                    for (int x = from.x; x <= to.x; x++)
                    {
                        float light = math.lerp(ThingLight, 1f, math.saturate(math.distance(new float2(x, y), at) / radius));
                        Color32 pixel = pixels[y * Side + x];
                        pixel.g = (byte)(pixel.g * light);
                        pixels[y * Side + x] = pixel;
                    }
            }
            picture.Apply(false, false);
        }

        [BurstCompile]
        private struct PaintJob : IJobParallelFor
        {
            private const float SunReach = 14f;
            private const float SunStep = 0.35f;
            private const int Ways = 12;

            [ReadOnly] public HeightField Ground;
            public float3 ToSun;
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<Color32> Pixels;

            public void Execute(int row)
            {
                for (int column = 0; column < Side; column++)
                {
                    float2 at = ((new float2(column, row) + 0.5f) / Side - 0.5f) * 2f * Ground.HalfSize;
                    float height = Ground.Height(at);
                    float open = Openness(at, height, out float nearWall);
                    // Bare earth along the foot of the cliffs and here and there, where everybody walks.
                    float lumps = noise.snoise(at * 0.09f) * 0.5f + noise.snoise(at * 0.31f + 40f) * 0.3f;
                    float worn = math.saturate(nearWall * (0.62f + lumps * 0.5f) + math.max(0f, lumps - 0.42f) * 1.1f);
                    float tone = 0.5f + 0.32f * noise.snoise(at * 0.045f + 90f) + 0.18f * noise.snoise(at * 0.14f - 30f);
                    Pixels[row * Side + column] = new Color32(Byte(Sunlit(at)), Byte(open), Byte(worn), Byte(tone));
                }
            }

            private static byte Byte(float share) => (byte)math.round(math.saturate(share) * 255f);

            /// <summary>The middle of four places in the same dot, or the edges of the shade would have teeth.</summary>
            private float Sunlit(float2 at)
            {
                float quarter = Ground.HalfSize * 0.5f / Side, lit = 0f;
                for (int i = 0; i < 4; i++)
                {
                    // Turned a little, so that no two are in line.
                    float2 place = at + new float2(i % 2 * 2 - 1, i / 2 * 2 - 1) * quarter + new float2(i / 2 * 2 - 1, 1 - i % 2 * 2) * (quarter * 0.4f);
                    lit += Sunlit(place, Ground.Height(place));
                }
                return lit * 0.25f;
            }

            /// <summary>1 in the sun, 0 in the shade of the land, with an edge that gets softer further from what casts it.</summary>
            private float Sunlit(float2 at, float height)
            {
                float2 way = math.normalize(ToSun.xz);
                float climb = ToSun.y / math.length(ToSun.xz), light = 1f;
                for (float far = SunStep; far < SunReach; far += SunStep)
                    light = math.min(light, 0.5f + (height + 0.1f + far * climb - Ground.Height(at + way * far)) / (0.35f + far * 0.12f));
                return math.smoothstep(0f, 1f, light);
            }

            /// <summary>How much of the sky can be seen from here.</summary>
            private float Openness(float2 at, float height, out float nearWall)
            {
                float hidden = 0f;
                nearWall = 0f;
                for (int way = 0; way < Ways; way++)
                {
                    math.sincos(way * math.PI2 / Ways, out float s, out float c);
                    float steepest = 0f;
                    for (float far = 0.5f; far < 6f; far *= 1.7f)
                    {
                        float up = Ground.Height(at + new float2(s, c) * far) - height;
                        steepest = math.max(steepest, up / far);
                        if (far < 1.6f && up > 1.6f) nearWall = math.max(nearWall, 1.7f - far);
                    }
                    hidden += steepest / math.sqrt(1f + steepest * steepest);
                }
                return 1f - hidden / Ways;
            }
        }
    }
}
