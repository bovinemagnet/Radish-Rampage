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
        public void AFriendWhoRunsStraightThroughYouIsSeenGoingRoundYou()
        {
            var you = new RabbitState { Grounded = true, Position = new float3(0f, _hill.Height(float2.zero), 0f) };
            RabbitState friend = Running(-5f);
            var follow = new SmoothFollow(friend);
            float nearest = float.MaxValue, fastest = 0f, slowest = float.MaxValue;
            float3 last = follow.Position;
            for (int step = 1; step <= 120; step++)
            {
                friend = Running(-5f + 7f * step * Dt);
                follow.Step(friend, _hill, Dt);
                follow.KeepOff(friend, you, _hill, Dt);
                nearest = math.min(nearest, math.distance(follow.Position.xz, you.Position.xz));
                float speed = math.distance(follow.Position.xz, last.xz) / Dt;
                (fastest, slowest) = (math.max(fastest, speed), math.min(slowest, speed));
                Assert.AreEqual(_hill.Height(follow.Position.xz), follow.Position.y, 1e-3f, "her feet stay on the hill");
                last = follow.Position;
            }
            TestContext.WriteLine($"nearest {nearest:0.00} m, {slowest:0.0} to {fastest:0.0} m/s");
            Assert.AreEqual(SmoothFollow.Elbows, nearest, 1e-3f);
            Assert.Greater(slowest, 6f, "she does not wait there");
            Assert.Less(fastest, 11f, "and does not have to catch up in a rush");
            Assert.Less(math.distance(follow.Position.xz, friend.Position.xz), 0.1f, "and then she is where she really is");

            // Very nearly at the middle of the other bunny, as nobody ever aims exactly.
            RabbitState Running(float x) => new RabbitState { Grounded = true, Velocity = new float3(7f, 0f, 0f), Position = new float3(x, _hill.Height(new float2(x, 0.03f)), 0.03f) };
        }

        [Test]
        public void AFriendWhoIsRunIntoHopsAsideAndComesBack()
        {
            var friend = new RabbitState { Grounded = true, Position = new float3(0f, _hill.Height(float2.zero), 0f) };
            var follow = new SmoothFollow(friend);
            float quickest = 0f;
            for (int step = 0; step <= 120; step++)
            {
                float x = -5f + 7f * step * Dt;
                var you = new RabbitState { Grounded = true, Velocity = new float3(7f, 0f, 0f), Position = new float3(x, _hill.Height(new float2(x, 0.03f)), 0.03f) };
                follow.Step(friend, _hill, Dt);
                follow.KeepOff(friend, you, _hill, Dt);
                Assert.GreaterOrEqual(math.distance(follow.Position.xz, you.Position.xz), SmoothFollow.Elbows - 1e-3f);
                quickest = math.max(quickest, math.length(follow.Velocity.xz));
            }
            Assert.Greater(quickest, 2f, "she moves her legs");
            Assert.Less(math.distance(follow.Position.xz, friend.Position.xz), 0.1f);
        }

        [Test]
        public void AFriendWhoComesUpWhereYouStandGlidesOutAndThenStands()
        {
            var both = new RabbitState { Grounded = true, Position = new float3(0f, _hill.Height(float2.zero), 0f) };
            var follow = new SmoothFollow(both);
            for (int step = 0; step < 60; step++)
            {
                float3 last = follow.Position;
                follow.Step(both, _hill, Dt);
                follow.KeepOff(both, both, _hill, Dt);
                Assert.Less(math.distance(follow.Position.xz, last.xz) / Dt, 8f);
            }
            Assert.AreEqual(SmoothFollow.Elbows, math.distance(follow.Position.xz, both.Position.xz), 1e-3f);
            Assert.Less(math.length(follow.Velocity.xz), 0.1f);
        }

        /// <summary>As when everybody comes to help the same friend. You stand still, and so do they.</summary>
        [Test]
        public void FourInOnePlaceStandStillSideBySide([Values(0f, 0.3f, 0.8f)] float spread)
        {
            var real = new RabbitState[4];
            for (int i = 0; i < 4; i++)
            {
                math.sincos(i * 2.1f, out float s, out float c);
                var at = spread * new float2(c, s);
                real[i] = new RabbitState { Grounded = true, Position = new float3(at.x, _hill.Height(at), at.y) };
            }
            RabbitState[] shown = (RabbitState[])real.Clone();
            SmoothFollow[] follow = System.Array.ConvertAll(real, state => new SmoothFollow(state));
            float moved = 0f;
            for (int step = 0; step < 180; step++)
                for (int i = 1; i < 4; i++)
                {
                    follow[i].Step(real[i], _hill, Dt);
                    for (int other = 0; other < i; other++) follow[i].KeepOff(real[i], shown[other], _hill, Dt);
                    if (step >= 120) moved = math.max(moved, math.distance(shown[i].Position, follow[i].Position) / Dt);
                    (shown[i].Position, shown[i].Velocity) = (follow[i].Position, follow[i].Velocity);
                }
            float nearest = float.MaxValue;
            for (int i = 0; i < 4; i++)
                for (int other = 0; other < i; other++) nearest = math.min(nearest, math.distance(shown[i].Position.xz, shown[other].Position.xz));
            TestContext.WriteLine($"spread {spread}: nearest {nearest:0.00} m, still moving at {moved:0.00} m/s");
            Assert.Greater(nearest, 0.6f * SmoothFollow.Elbows);
            Assert.Less(moved, 0.1f, "nobody trembles");
        }

        [Test]
        public void AFriendWhoIsOverYourHeadIsNotPushedAside()
        {
            var you = new RabbitState { Grounded = true, Position = new float3(0f, _hill.Height(float2.zero), 0f) };
            RabbitState friend = you;
            friend.Grounded = false;
            friend.Position.y += 3f;
            var follow = new SmoothFollow(friend);
            for (int step = 0; step < 30; step++) follow.Step(friend, _hill, Dt);
            follow.KeepOff(friend, you, _hill, Dt);
            Assert.Less(math.distance(follow.Position.xz, you.Position.xz), 1e-3f);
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
