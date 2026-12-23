using NUnit.Framework;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace RadishRampage.Tests
{
    public class FlowFieldTests
    {
        private const float MaxClimb = 1.2f;

        // A north-south wall at x = 4 with its only gap at the far north.
        private static HeightField Walled() => TestGround.From(p => p.y < 20f ? math.max(0f, 8f - math.abs(p.x - 4f) * 4f) : 0f);

        [Test]
        public void OpenGroundPointsStraightAtTheTarget()
        {
            using HeightField ground = TestGround.Plane(float2.zero);
            using var flow = new FlowField(ground, MaxClimb, Allocator.Persistent);
            var target = new float2(10f, -7f);
            flow.Aim(target).Run();

            var from = new float2(-20f, 13f);
            Assert.Greater(math.dot(flow.DirectionFrom(from, target), math.normalize(target - from)), 0.9999f);
        }

        [Test]
        public void FollowingTheFieldGoesRoundAWall()
        {
            using HeightField ground = Walled();
            using var flow = new FlowField(ground, MaxClimb, Allocator.Persistent);
            var target = new float2(14f, -10f);
            flow.Aim(target).Run();

            var position = new float2(-10f, -10f);
            float furthestNorth = position.y;
            for (int i = 0; i < 2000 && math.distance(position, target) > 1f; i++)
            {
                position += flow.DirectionFrom(position, target) * 0.1f;
                furthestNorth = math.max(furthestNorth, position.y);
            }

            Assert.Less(math.distance(position, target), 1f);
            Assert.Greater(furthestNorth, 18f);
        }

        [Test]
        public void EveryOpenCellOfTheGreyHillCanReachRadish()
        {
            using HeightField ground = GreyHill.Build(Allocator.Persistent);
            using var flow = new FlowField(ground, MaxClimb, Allocator.Persistent);
            flow.Aim(GreyHill.Start).Run();

            int open = 0, stranded = 0;
            for (int cell = 0; cell < flow.CellCount; cell++)
            {
                if (flow.IsBlocked(cell)) continue;
                open++;
                if (!flow.IsReachable(cell)) stranded++;
            }

            Assert.Greater(open, flow.CellCount / 2);
            // Only the flat tops of the rocks may be cut off.
            Assert.LessOrEqual(stranded, 20);
        }
    }
}
