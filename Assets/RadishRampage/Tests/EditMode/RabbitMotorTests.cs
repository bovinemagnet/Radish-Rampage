using System;
using NUnit.Framework;
using Unity.Mathematics;

namespace RadishRampage.Tests
{
    public class RabbitMotorTests
    {
        private const float Dt = 1f / 60f;
        private static readonly float2 East = new float2(1f, 0f);

        private static RabbitState Run(RabbitState state, HeightField ground, float seconds, float2 move, bool held,
            Action<RabbitState> eachStep = null)
        {
            int steps = (int)math.round(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                RabbitMotor.Step(ref state, new RabbitInput { Move = move, ButtonHeld = held }, RabbitTuning.Default, ground, Dt);
                eachStep?.Invoke(state);
            }
            return state;
        }

        private static RabbitState Tap(RabbitState state, HeightField ground, float2 move = default)
        {
            state = Run(state, ground, 0.05f, move, true);
            return Run(state, ground, Dt, move, false);
        }

        private static float Speed(RabbitState state) => math.length(state.Velocity.xz);

        [Test]
        public void StickAloneReachesWalkingSpeedAndStops()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            RabbitState state = Run(RabbitMotor.Spawn(ground, float2.zero), ground, 1f, East, false);
            Assert.AreEqual(RabbitTuning.Default.WalkSpeed, state.Velocity.x, 0.01f);

            state = Run(state, ground, 1f, float2.zero, false);
            Assert.AreEqual(0f, Speed(state), 0.01f);
        }

        [Test]
        public void TapOnTheGroundIsABinkyThatLandsAgain()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            RabbitState state = Tap(RabbitMotor.Spawn(ground, float2.zero), ground);
            Assert.IsFalse(state.Grounded);
            Assert.IsTrue((state.Events & RabbitEvents.Binky) != 0);

            float peak = 0f;
            state = Run(state, ground, 2f, float2.zero, false, s => peak = math.max(peak, s.Position.y));
            Assert.That(peak, Is.InRange(1.2f, 3.5f));
            Assert.IsTrue(state.Grounded);
        }

        [Test]
        public void HoldingOnTheGroundSlidesAndReleasingLateDoesNotJump()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            RabbitState state = Run(RabbitMotor.Spawn(ground, float2.zero), ground, 0.5f, East, true);
            Assert.IsTrue(state.Sliding);

            state = Run(state, ground, Dt, East, false);
            Assert.IsFalse(state.Sliding);
            Assert.IsTrue(state.Grounded);
        }

        [Test]
        public void SecondTapInTheAirTwistsOnlyOnce()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            RabbitState state = Tap(RabbitMotor.Spawn(ground, float2.zero), ground);
            state = Run(state, ground, 0.2f, float2.zero, false);

            state.Events = RabbitEvents.None;
            state = Tap(state, ground);
            Assert.IsTrue((state.Events & RabbitEvents.Twist) != 0);

            state.Events = RabbitEvents.None;
            state = Tap(state, ground);
            Assert.IsTrue((state.Events & RabbitEvents.Twist) == 0);
        }

        [Test]
        public void SlidingDownhillBuildsSpeedPastWalking()
        {
            using HeightField ground = TestGround.Plane(new float2(-0.4f, 0f));
            RabbitState state = Run(RabbitMotor.Spawn(ground, new float2(-25f, 0f)), ground, 2f, East, true);

            Assert.Greater(Speed(state), RabbitTuning.Default.WalkSpeed * 1.5f);
            Assert.LessOrEqual(Speed(state), RabbitTuning.Default.MaxSlideSpeed + 0.01f);
        }

        [Test]
        public void SlideSpeedCarriesIntoAJump()
        {
            using HeightField ground = TestGround.Plane(new float2(-0.4f, 0f));
            RabbitState state = Run(RabbitMotor.Spawn(ground, new float2(-25f, 0f)), ground, 1.5f, East, true);
            float slideSpeed = Speed(state);

            state = Run(state, ground, 0.1f, East, false);
            state = Tap(state, ground, East);

            Assert.IsFalse(state.Grounded);
            Assert.Greater(Speed(state), slideSpeed * 0.85f);
        }

        [Test]
        public void HoldingThroughALandingGoesStraightIntoASlide()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            RabbitState state = Tap(RabbitMotor.Spawn(ground, float2.zero), ground, East);
            state = Run(state, ground, 2f, East, true);

            Assert.IsTrue(state.Sliding);
        }

        [Test]
        public void TapJustBeforeLandingStillJumps()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            RabbitState state = Tap(RabbitMotor.Spawn(ground, float2.zero), ground);
            state = Tap(state, ground); // Use up the twist.
            while (state.Velocity.y > 0f || state.Position.y > 0.6f) state = Run(state, ground, Dt, float2.zero, false);

            state.Events = RabbitEvents.None;
            state = Tap(state, ground);
            state = Run(state, ground, 0.1f, float2.zero, false);

            Assert.IsTrue((state.Events & RabbitEvents.Binky) != 0);
        }

        [Test]
        public void SteepGroundBlocksWalkingAndNeverTrapsRadish()
        {
            // A 6 m cliff facing west, with flat ground either side.
            using HeightField ground = TestGround.From(p => math.saturate((p.x - 5f) / 2f) * 6f);
            RabbitState state = Run(RabbitMotor.Spawn(ground, float2.zero), ground, 3f, East, false);
            Assert.Less(state.Position.y, 1.5f);

            float x = state.Position.x;
            state = Run(state, ground, 1f, -East, false);
            Assert.Less(state.Position.x, x - 4f);
        }

        [Test]
        public void SlidingOverACrestTakesOff()
        {
            using HeightField ground = TestGround.From(p => p.x < 0f ? math.max(-p.x * 0.45f, 0f) : math.max(0f, 2f - math.abs(p.x - 6f) * 0.5f));
            bool flew = false;
            Run(RabbitMotor.Spawn(ground, new float2(-28f, 0f)), ground, 4f, East, true, s => flew |= !s.Grounded);

            Assert.IsTrue(flew);
        }

        [Test]
        public void NeverSinksBelowTheGroundOrLeavesTheMap()
        {
            using HeightField ground = TestGround.From(p => math.sin(p.x * 0.3f) * 2f + math.cos(p.y * 0.4f) * 2f);
            var random = new Rules.SeededRandom(3, 3);
            RabbitState state = RabbitMotor.Spawn(ground, float2.zero);

            for (int i = 0; i < 200; i++)
            {
                math.sincos(random.NextInt(628) / 100f, out float s, out float c);
                state = Run(state, ground, 0.25f, new float2(c, s), random.NextInt(2) == 0, r =>
                {
                    Assert.GreaterOrEqual(r.Position.y, ground.Height(r.Position.xz) - 1e-3f);
                    Assert.LessOrEqual(math.cmax(math.abs(r.Position.xz)), ground.HalfSize);
                    Assert.IsTrue(math.all(math.isfinite(r.Position)));
                });
            }
        }
    }
}
