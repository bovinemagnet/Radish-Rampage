using NUnit.Framework;
using Unity.Mathematics;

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
