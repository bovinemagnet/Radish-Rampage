using NUnit.Framework;
using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage.Tests
{
    public class HeightFieldTests
    {
        [Test]
        public void HeightAndGradientFollowAPlane()
        {
            using HeightField ground = TestGround.Plane(new float2(0.5f, -0.25f));

            Assert.AreEqual(0.5f * 3.3f - 0.25f * -4.7f, ground.Height(new float2(3.3f, -4.7f)), 1e-4f);
            float2 gradient = ground.Gradient(new float2(3.3f, -4.7f));
            Assert.AreEqual(0.5f, gradient.x, 1e-4f);
            Assert.AreEqual(-0.25f, gradient.y, 1e-4f);
        }

        [Test]
        public void HeightMatchesGridPointsExactly()
        {
            using HeightField ground = TestGround.From((p) => math.sin(p.x) * math.cos(p.y));

            Assert.AreEqual(ground.Heights[5 * ground.PointsPerSide + 9],
                ground.Height(ground.PointPosition(9, 5)), 1e-4f);
        }

        [Test]
        public void PositionsBeyondTheEdgeAreSafe()
        {
            using HeightField ground = TestGround.Plane(float2.zero);

            Assert.DoesNotThrow(() => ground.Height(new float2(1000f, -1000f)));
        }
    }

    internal static class TestGround
    {
        public const int Points = 65;

        public static HeightField Plane(float2 slope) => From(p => math.dot(p, slope));

        public static HeightField From(System.Func<float2, float> height)
        {
            var ground = new HeightField(Points, 1f, Allocator.Persistent);
            NativeArray<float> heights = ground.Heights;
            for (int z = 0; z < Points; z++)
                for (int x = 0; x < Points; x++)
                    heights[z * Points + x] = height(ground.PointPosition(x, z));
            return ground;
        }
    }
}
