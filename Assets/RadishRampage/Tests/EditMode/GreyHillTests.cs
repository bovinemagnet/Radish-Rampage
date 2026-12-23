using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage.Tests
{
    public class GreyHillTests
    {
        [Test]
        public void RadishCanWalkToTheTopAndSlideDownFast()
        {
            using HeightField ground = GreyHill.Build(Allocator.Persistent);
            RabbitState state = RabbitMotor.Spawn(ground, GreyHill.Start);
            float2 summit = new float2(0f, 6f);

            for (int i = 0; i < 60 * 15 && math.distance(state.Position.xz, summit) > 1f; i++)
                Step(ref state, ground, math.normalize(summit - state.Position.xz), false);
            Assert.Less(math.distance(state.Position.xz, summit), 1f);

            float fastest = 0f;
            for (int i = 0; i < 60 * 6; i++)
            {
                Step(ref state, ground, new float2(0f, 1f), true);
                fastest = math.max(fastest, math.length(state.Velocity.xz));
            }
            Assert.Greater(fastest, RabbitTuning.Default.WalkSpeed * 1.5f);
        }

        private static void Step(ref RabbitState state, in HeightField ground, float2 move, bool held) =>
            RabbitMotor.Step(ref state, new RabbitInput { Move = move, ButtonHeld = held }, RabbitTuning.Default, ground, 1f / 60f);
    }
}
