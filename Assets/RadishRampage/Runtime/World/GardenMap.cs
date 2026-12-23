using System;
using System.Collections.Generic;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>A laid-out map as the game uses it: metres, with the middle of the map at the origin.</summary>
    public sealed class GardenMap : IDisposable
    {
        // How far above safe ground counts as perched. A normal binky reaches about 2 metres.
        private const float Perched = 1.5f;
        // The bank behind the fence starts this far in from the edge of the map.
        private const float Bank = 4.5f;

        private HeightField _ground;
        private readonly int[] _wayOff;
        private int _cellsPerSide;

        public GardenMap(MapLayout layout)
        {
            _ground = new HeightField(MapLayout.PointsPerSide, 1f, Allocator.Persistent);
            NativeArray<float> heights = _ground.Heights;
            for (int i = 0; i < heights.Length; i++) heights[i] = layout.Heights[i] * 0.001f;

            Fingerprint = layout.Fingerprint();
            Start = Place(layout.Start);
            Gate = Place(layout.Gate);
            Chests = Array.ConvertAll(layout.Chests, Place);
            Shrines = Array.ConvertAll(layout.Shrines, Place);
            _wayOff = FindWaysOff();
        }

        public ref readonly HeightField Ground => ref _ground;
        /// <summary>Differs if anything at all about two maps differs.</summary>
        public ulong Fingerprint { get; }
        public float2 Start { get; }
        public float2 Gate { get; }
        public float2[] Chests { get; }
        public float2[] Shrines { get; }

        /// <summary>True when a place cannot be walked to from the start.</summary>
        public bool IsOutOfReach(float2 place) => _wayOff[CellAt(place)] != CellAt(place);

        /// <summary>The nearest place the crowd can walk to. In a tight corner, that is just beside it.</summary>
        public float2 NearestReachable(float2 place) => IsOutOfReach(place) ? Centre(_wayOff[CellAt(place)]) : place;

        public void Dispose() => _ground.Dispose();

        /// <summary>
        /// True when Radish stands somewhere no enemy can walk to, like the top of a rock or a pit, and
        /// gives the nearest ground where she can be reached. Nowhere is a safe place to wait.
        /// </summary>
        public bool TryFindWayOff(float3 position, out float2 to)
        {
            int cell = CellAt(position.xz);
            int off = _wayOff[cell];
            to = Centre(off);
            if (off == cell) return false;
            bool behindFence = math.cmax(math.abs(position.xz)) > _ground.HalfSize - Bank;
            // Beside a rock, the edge of the walkable ground is at her own feet: that is fine.
            return behindFence || math.abs(position.y - _ground.Height(to)) > Perched;
        }

        /// <summary>For each square of ground, the nearest one that can be walked to from the start.</summary>
        private int[] FindWaysOff()
        {
            using var flow = new FlowField(_ground, SwarmTuning.Default.MaxClimb, Allocator.Persistent);
            flow.Aim(Start).Run();
            var nearest = new int[flow.CellCount];
            var next = new Queue<int>();
            for (int cell = 0; cell < nearest.Length; cell++)
            {
                bool open = !flow.IsBlocked(cell) && flow.IsReachable(cell);
                nearest[cell] = open ? cell : -1;
                if (open) next.Enqueue(cell);
            }

            _cellsPerSide = flow.Side;
            while (next.Count > 0)
            {
                int cell = next.Dequeue();
                int x = cell % flow.Side, z = cell / flow.Side;
                Spread(x - 1, z);
                Spread(x + 1, z);
                Spread(x, z - 1);
                Spread(x, z + 1);

                void Spread(int toX, int toZ)
                {
                    if (toX < 0 || toZ < 0 || toX >= _cellsPerSide || toZ >= _cellsPerSide) return;
                    int to = toZ * _cellsPerSide + toX;
                    if (nearest[to] >= 0) return;
                    nearest[to] = nearest[cell];
                    next.Enqueue(to);
                }
            }
            return nearest;
        }

        private int CellAt(float2 position)
        {
            int2 at = math.clamp((int2)((position + _ground.HalfSize) / FlowField.CellSize), 0, _cellsPerSide - 1);
            return at.y * _cellsPerSide + at.x;
        }

        private float2 Centre(int cell) => (new float2(cell % _cellsPerSide, cell / _cellsPerSide) + 0.5f) * FlowField.CellSize - _ground.HalfSize;

        private float2 Place(MapPoint point) => new float2(point.X, point.Z) - _ground.HalfSize;
    }
}
