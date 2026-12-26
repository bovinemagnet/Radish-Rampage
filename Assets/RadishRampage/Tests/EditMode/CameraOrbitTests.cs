using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class CameraOrbitTests
    {
        private const float Dt = 1f / 60f;

        private static CameraOrbit Drift(CameraOrbit orbit, float2 velocity, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) orbit.Drift(velocity, 7f, Dt);
            return orbit;
        }

        [Test]
        public void DriftsBehindRadishWithoutBeingTouched()
        {
            CameraOrbit orbit = Drift(CameraOrbit.Default, new float2(7f, 0f), 6f);

            Assert.AreEqual(1f, orbit.Forward.x, 0.05f);
        }

        [Test]
        public void HoldsStillWhenRadishRunsAtTheCamera()
        {
            CameraOrbit orbit = Drift(CameraOrbit.Default, new float2(0f, -7f), 3f);

            Assert.AreEqual(1f, orbit.Forward.y, 0.05f);
        }

        [Test]
        public void DoesNotDriftWhileRadishStands()
        {
            CameraOrbit orbit = Drift(CameraOrbit.Default, float2.zero, 3f);

            Assert.AreEqual(1f, orbit.Forward.y, 1e-4f);
        }

        [Test]
        public void TheCameraClimbsBeforeAWallIsInTheWay()
        {
            // A rock behind her and to one side.
            using HeightField ground = TestGround.From(p => p.x > 2f && p.y > -7f && p.y < -3f ? 6f : 0f);
            float3 focus = new float3(0f, 1.4f, 0f), eye = new float3(0f, 4.6f, -7.3f);

            Assert.AreEqual(0f, CameraOrbit.Climb(ground, focus, eye, float2.zero), 1e-3f, "nothing is in the way yet");
            Assert.AreEqual(0f, CameraOrbit.Climb(ground, focus, eye, new float2(-9f, 0f)), 1e-3f, "and she is running away from it");
            Assert.Greater(CameraOrbit.Climb(ground, focus, eye, new float2(9f, 0f)), 2f);
        }

        [TestCase(1f, 30f, 7f)]
        [TestCase(2f, 30f, 11f)]
        [TestCase(1f, 1f, 7f)]
        public void RunningAtAWallDoesNotMakeTheCameraHop(float away, float thick, float speed)
        {
            using HeightField ground = TestGround.From(p => p.y >= away && p.y < away + thick ? 6f : 0f);
            float3 focus = new float3(0f, 1.4f, 0f), eye = new float3(0f, 4.6f, -7.3f);

            Assert.AreEqual(0f, CameraOrbit.Climb(ground, focus, eye, new float2(0f, speed)), 1e-3f);
        }

        [Test]
        public void OnlyGroundThatCoversSomeOfHerCounts()
        {
            Assert.IsFalse(Hidden(p => 0f), "open ground");
            Assert.IsTrue(Hidden(p => p.y > -5f && p.y < -2f ? 6f : 0f), "a wall between them");
            Assert.IsFalse(Hidden(p => p.y > 2f ? 6f : 0f), "a wall behind her");
            Assert.IsTrue(Hidden(p => p.x > 0f && p.y > -5f && p.y < -2f ? 14f : 0f), "a wall that covers half of her");
            Assert.IsTrue(Hidden(p => math.distance(p, new float2(0f, -3f)) < 0.1f ? 2.7f : 0f), "the tip of a corner");
            Assert.IsFalse(Hidden(p => p.x), "a hillside that she runs along");
            Assert.IsFalse(Hidden(p => p.y * 0.4f), "running uphill");
            Assert.IsFalse(Hidden(p => p.y * -0.4f), "running downhill");

            static bool Hidden(System.Func<float2, float> height)
            {
                using HeightField ground = TestGround.From(height);
                return CameraOrbit.Hides(ground, float3.zero, new float3(0f, 4.6f, -7.3f));
            }
        }

        [Test]
        public void ABossCoversHerOnlyWhenHeStandsBetweenHerAndTheCamera()
        {
            Assert.IsTrue(Hidden(new Vector3(0f, 0f, -3f), 0f), "in front of her");
            Assert.IsFalse(Hidden(new Vector3(0f, 0f, 4f), 0f), "behind her");
            Assert.IsFalse(Hidden(new Vector3(4f, 0f, -3f), 0f), "to one side");
            Assert.IsFalse(Hidden(new Vector3(0f, 0f, -12f), 0f), "behind the camera");
            Assert.IsFalse(Hidden(new Vector3(2.4f, 0f, -3f), 0f), "just past his side");
            Assert.IsTrue(Hidden(new Vector3(2.4f, 0f, -3f), 90f), "but not past his nose, when he turns");

            // Half as wide as he is long, and twice as big as he was made.
            static bool Hidden(Vector3 place, float turned) => CameraOrbit.Hides(new Bounds(new Vector3(0f, 0.75f, 0f), new Vector3(1f, 1.5f, 3f)),
                Matrix4x4.TRS(place, Quaternion.Euler(0f, turned, 0f), Vector3.one * 2f), float3.zero, new float3(0f, 4.6f, -7.3f));
        }

        [Test]
        public void ZoomingBringsHerCloserAndStopsAtBothEnds()
        {
            CameraOrbit orbit = CameraOrbit.Default;
            Assert.AreEqual(CameraOrbit.Usual, orbit.Distance);
            orbit.Zoom(1.25f);
            Assert.AreEqual(CameraOrbit.Usual / 1.25f, orbit.Distance, 1e-3f, "fingers moving apart bring her closer");
            orbit.Zoom(100f);
            Assert.AreEqual(CameraOrbit.Nearest, orbit.Distance);
            orbit.Zoom(0.001f);
            Assert.AreEqual(CameraOrbit.Furthest, orbit.Distance);
        }

        [Test]
        public void ADragPausesTheDriftAndPitchStaysInRange()
        {
            CameraOrbit orbit = CameraOrbit.Default;
            orbit.Turn(new float2(0f, 50f));
            Assert.LessOrEqual(orbit.Pitch, CameraOrbit.MaxPitch);

            CameraOrbit later = Drift(orbit, new float2(7f, 0f), 0.5f);
            Assert.AreEqual(orbit.Yaw, later.Yaw, 1e-4f);
        }
    }
}
