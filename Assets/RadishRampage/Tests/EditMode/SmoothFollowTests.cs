using NUnit.Framework;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage.Tests
{
    /// <summary>A bunny from another phone, whose moves arrive in lumps, has to be seen running smoothly.</summary>
    public class SmoothFollowTests
    {
        private const float Dt = 1f / 60f;
        private HeightField _hill;

        [SetUp]
        public void MakeHill()
        {
            _hill = new HeightField(65, 1f, Allocator.Persistent);
            for (int z = 0; z < 65; z++)
                for (int x = 0; x < 65; x++) _hill.Heights[z * 65 + x] = 2f * math.sin(x * 0.4f) * math.cos(z * 0.3f);
        }

        [TearDown]
        public void Dispose() => _hill.Dispose();

        /// <summary>Where she really is after so many steps: a wide circle at a run, which goes over the hill.</summary>
        private RabbitState At(int step)
        {
            math.sincos(step * Dt * 7f / 10f, out float s, out float c);
            var state = new RabbitState { Grounded = true, Position = new float3(10f * c, 0f, 10f * s), Velocity = new float3(-7f * s, 0f, 7f * c) };
            state.Position.y = _hill.Height(state.Position.xz);
            return state;
        }

        [Test]
        public void MovesThatArriveInLumpsAreSeenAsOneSmoothRun()
        {
            var random = new SeededRandom(4, 0);
            var follow = new SmoothFollow(At(0));
            int heard = 0;
            float worst = 0f, furthest = 0f;
            float3 last = follow.Position, lastSpeed = default;
            for (int step = 1; step < 600; step++)
            {
                // Two to four steps in one go, and in between nothing.
                if (step - heard >= 2 + random.NextInt(3)) heard = step;
                follow.Step(At(heard), _hill, Dt);
                float3 speed = (follow.Position - last) / Dt;
                if (step > 30)
                {
                    worst = math.max(worst, math.distance(speed.xz, lastSpeed.xz));
                    furthest = math.max(furthest, math.distance(follow.Position.xz, At(step).Position.xz));
                    Assert.AreEqual(_hill.Height(follow.Position.xz), follow.Position.y, 1e-3f, "her feet stay on the hill");
                }
                (last, lastSpeed) = (follow.Position, speed);
            }
            TestContext.WriteLine($"worst change {worst:0.00} m/s in a step, furthest off {furthest:0.00} m");
            Assert.Less(worst, 1f);
            Assert.Less(furthest, 0.6f);
        }

        [Test]
        public void AHopIsAHop()
        {
            RabbitState state = At(0);
            state.Velocity = default;
            var follow = new SmoothFollow(state);
            state.Velocity.y = 9f;
            state.Grounded = false;
            float highest = 0f;
            for (int step = 0; step < 90; step++)
            {
                state.Velocity.y -= 26f * Dt;
                state.Position.y += state.Velocity.y * Dt;
                float ground = _hill.Height(state.Position.xz);
                if (state.Position.y <= ground) (state.Position.y, state.Velocity.y, state.Grounded) = (ground, 0f, true);
                follow.Step(state, _hill, Dt);
                highest = math.max(highest, follow.Position.y - ground);
                Assert.GreaterOrEqual(follow.Position.y, ground - 1e-3f);
            }
            Assert.AreEqual(9f * 9f / 52f, highest, 0.3f);
            Assert.AreEqual(_hill.Height(state.Position.xz), follow.Position.y, 0.02f, "and she is down again");
        }

        [Test]
        public void WhoeverPopsUpElsewhereDoesNotSlideThere()
        {
            var follow = new SmoothFollow(At(0));
            RabbitState there = At(0);
            there.Position = new float3(-10f, _hill.Height(new float2(-10f, 0f)), 0f);
            follow.Step(there, _hill, Dt);
            Assert.AreEqual(there.Position.x, follow.Position.x, 1e-4f);
        }
    }
}
