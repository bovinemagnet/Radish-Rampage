using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>
    /// One shared map of which way to run to reach Radish. Every enemy reads it, so the cost of finding
    /// a way round obstacles does not grow with the size of the crowd.
    /// </summary>
    public struct FlowField : IDisposable
    {
        public const float CellSize = 2f;
        private const int Unreached = int.MaxValue;

        public readonly int Side;
        private readonly float _halfSize;

        [ReadOnly] private NativeArray<bool> _blocked;
        [ReadOnly] private NativeArray<int> _cost;
        [ReadOnly] private NativeArray<bool> _seesTarget;
        [ReadOnly] private NativeArray<float2> _direction;

        public FlowField(in HeightField ground, float maxClimb, Allocator allocator)
        {
            _halfSize = ground.HalfSize;
            Side = (int)math.ceil(_halfSize * 2f / CellSize);
            int count = Side * Side;
            _blocked = new NativeArray<bool>(count, allocator);
            _cost = new NativeArray<int>(count, allocator);
            _seesTarget = new NativeArray<bool>(count, allocator);
            _direction = new NativeArray<float2>(count, allocator);

            for (int cell = 0; cell < count; cell++) _blocked[cell] = HasSteepGround(ground, Centre(cell), maxClimb);
        }

        public int CellCount => Side * Side;

        public int CellAt(float2 position)
        {
            int2 cell = math.clamp((int2)math.floor((position + _halfSize) / CellSize), 0, Side - 1);
            return cell.y * Side + cell.x;
        }

        public float2 Centre(int cell) => (new float2(cell % Side, cell / Side) + 0.5f) * CellSize - _halfSize;

        public bool IsBlocked(int cell) => _blocked[cell];

        public bool IsReachable(int cell) => _cost[cell] != Unreached;

        /// <summary>True when nothing steep stands between a position and Radish.</summary>
        public bool SeesTarget(float2 position) => _seesTarget[CellAt(position)];

        /// <summary>Which way to run from a position. Straight at the target whenever nothing is in the way.</summary>
        public float2 DirectionFrom(float2 position, float2 target)
        {
            int cell = CellAt(position);
            return _seesTarget[cell] ? math.normalizesafe(target - position) : _direction[cell];
        }

        /// <summary>Creates the job that re-aims the field. Needed only when Radish changes cell.</summary>
        public AimJob Aim(float2 target) => new AimJob
        {
            Side = Side,
            Target = CellAt(target),
            Blocked = _blocked,
            Cost = _cost,
            SeesTarget = _seesTarget,
            Direction = _direction
        };

        public void Dispose()
        {
            _blocked.Dispose();
            _cost.Dispose();
            _seesTarget.Dispose();
            _direction.Dispose();
        }

        private static bool HasSteepGround(in HeightField ground, float2 centre, float maxClimb)
        {
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                    if (math.length(ground.Gradient(centre + new float2(x, z) * CellSize * 0.4f)) > maxClimb) return true;
            return false;
        }

        [BurstCompile]
        public struct AimJob : IJob
        {
            private const int Straight = 10;
            private const int Diagonal = 14;

            public int Side;
            public int Target;
            [ReadOnly] public NativeArray<bool> Blocked;
            public NativeArray<int> Cost;
            [WriteOnly] public NativeArray<bool> SeesTarget;
            [WriteOnly] public NativeArray<float2> Direction;

            public void Execute()
            {
                Spread();
                for (int cell = 0; cell < Cost.Length; cell++)
                {
                    SeesTarget[cell] = HasClearLine(cell);
                    Direction[cell] = Downhill(cell);
                }
            }

            private void Spread()
            {
                for (int i = 0; i < Cost.Length; i++) Cost[i] = Unreached;
                var queue = new NativeQueue<int>(Allocator.Temp);
                Cost[Target] = 0;
                queue.Enqueue(Target);

                while (queue.TryDequeue(out int cell))
                {
                    int2 at = new int2(cell % Side, cell / Side);
                    for (int z = -1; z <= 1; z++)
                    {
                        for (int x = -1; x <= 1; x++)
                        {
                            if (!CanStep(at, new int2(x, z), out int next)) continue;
                            int cost = Cost[cell] + (x != 0 && z != 0 ? Diagonal : Straight);
                            if (cost >= Cost[next]) continue;
                            Cost[next] = cost;
                            queue.Enqueue(next);
                        }
                    }
                }
                queue.Dispose();
            }

            private bool CanStep(int2 at, int2 step, out int next)
            {
                int2 to = at + step;
                next = to.y * Side + to.x;
                if (math.all(step == 0) || math.any(to < 0) || math.any(to >= Side) || Blocked[next]) return false;
                // No squeezing diagonally past a corner.
                return step.x == 0 || step.y == 0 || (!Blocked[at.y * Side + to.x] && !Blocked[to.y * Side + at.x]);
            }

            private float2 Downhill(int cell)
            {
                int2 at = new int2(cell % Side, cell / Side);
                int best = Cost[cell];
                int2 step = 0;
                for (int z = -1; z <= 1; z++)
                {
                    for (int x = -1; x <= 1; x++)
                    {
                        var candidate = new int2(x, z);
                        if (!CanStep(at, candidate, out int next) || Cost[next] >= best) continue;
                        best = Cost[next];
                        step = candidate;
                    }
                }
                return math.normalizesafe(step);
            }

            private bool HasClearLine(int cell)
            {
                float2 from = new float2(cell % Side, cell / Side);
                float2 to = new float2(Target % Side, Target / Side);
                int steps = (int)math.ceil(math.distance(from, to) * 2f);
                for (int i = 1; i < steps; i++)
                {
                    int2 at = (int2)math.round(math.lerp(from, to, (float)i / steps));
                    int along = at.y * Side + at.x;
                    if (along != cell && along != Target && Blocked[along]) return false;
                }
                return true;
            }
        }
    }
}
