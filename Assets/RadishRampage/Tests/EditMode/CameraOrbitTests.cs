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
