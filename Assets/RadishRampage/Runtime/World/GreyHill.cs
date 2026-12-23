using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>The test ground for milestones 1 and 2: one big hill, ramps, dips and a few steep rocks.</summary>
    public static class GreyHill
    {
        private const int PointsPerSide = 129;
        private const float Spacing = 1f;
        private const float RimWidth = 10f;

        /// <summary>Where Radish starts: on the flat, facing the hill.</summary>
        public static readonly float2 Start = new float2(0f, -42f);

        // Centre x, centre z, radius, height. Wide and low makes a slope to slide down.
        private static readonly float4[] Mounds =
        {
            new float4(0f, 6f, 38f, 13f),
            new float4(-40f, -30f, 14f, 3.5f),
            new float4(38f, -34f, 16f, 4.5f),
            new float4(-44f, 36f, 15f, 5f),
            new float4(44f, 34f, 13f, 4f),
            new float4(18f, -38f, 7f, 1.8f),
            new float4(-16f, -36f, 6f, 1.5f),
            new float4(-30f, 2f, 9f, -2.5f),
            new float4(30f, 8f, 10f, -2.5f)
        };

        // Flat-topped rocks, too steep to climb. Centre x, centre z, radius, height.
        private static readonly float4[] Rocks =
        {
            new float4(-26f, -20f, 3f, 5f),
            new float4(24f, -18f, 3.5f, 6f),
            new float4(8f, 44f, 4f, 6f),
            new float4(-20f, 42f, 3f, 5f),
            new float4(50f, 2f, 3.5f, 6f)
        };

        public static HeightField Build(Allocator allocator)
        {
            var ground = new HeightField(PointsPerSide, Spacing, allocator);
            NativeArray<float> heights = ground.Heights;
            for (int z = 0; z < PointsPerSide; z++)
                for (int x = 0; x < PointsPerSide; x++)
                    heights[z * PointsPerSide + x] = HeightAt(ground.PointPosition(x, z), ground.HalfSize);
            return ground;
        }

        private static float HeightAt(float2 p, float halfSize)
        {
            float height = 0f;
            foreach (float4 mound in Mounds)
            {
                float t = math.saturate(1f - math.distance(p, mound.xy) / mound.z);
                height += mound.w * math.smoothstep(0f, 1f, t);
            }
            foreach (float4 rock in Rocks)
                height += rock.w * math.smoothstep(rock.z + 1.5f, rock.z, math.distance(p, rock.xy));

            float rim = math.saturate((math.cmax(math.abs(p)) - (halfSize - RimWidth)) / RimWidth);
            return height + rim * rim * 14f;
        }
    }
}
