using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>How anything that is not Radish crosses the ground.</summary>
    public static class GroundWalk
    {
        private const float EdgeMargin = 1.5f;

        /// <summary>Moves a step, sliding along ground that is too steep to climb.</summary>
        public static float2 Step(in HeightField ground, float2 from, ref float2 velocity, float maxClimb, float dt)
        {
            float limit = ground.HalfSize - EdgeMargin;
            float2 to = math.clamp(from + velocity * dt, -limit, limit);
            float2 gradient = ground.Gradient(to);
            float steepness = math.length(gradient);
            if (steepness <= maxClimb || math.dot(gradient, velocity) <= 0f) return to;

            float2 uphill = gradient / steepness;
            velocity -= uphill * math.dot(velocity, uphill);
            return math.clamp(from + velocity * dt, -limit, limit);
        }
    }
}
