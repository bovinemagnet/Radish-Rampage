using System;
using RadishRampage.Rules;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    [Serializable]
    public struct SwarmTuning
    {
        /// <summary>Distance enemies try to keep from each other.</summary>
        public float Spacing;
        public float PushSpeed;
        /// <summary>How close enemies come to Radish before they stop.</summary>
        public float Reach;
        public float MaxClimb;

        public static SwarmTuning Default => new SwarmTuning { Spacing = 1.1f, PushSpeed = 5f, Reach = 0.9f, MaxClimb = 1.2f };
    }

    /// <summary>A bunny, as far as the crowd can tell.</summary>
    public struct Prey
    {
        public float2 Position;
        /// <summary>Her height above the ground, so she can jump over the crowd.</summary>
        public float Air;
        /// <summary>Where the crowd heads for when she herself stands somewhere too tight to aim at.</summary>
        public float2 MeetAt;
        /// <summary>How near her enemies slow down to look at her, in metres.</summary>
        public float GazeWithin;
        /// <summary>How much of their speed they lose there.</summary>
        public float GazeSlows;
        /// <summary>Flopped, or not playing any more. Nobody runs after her.</summary>
        public bool IsGone;
    }

    /// <summary>
    /// The whole crowd as arrays. No enemy is a GameObject. Add, remove and read only while no step is
    /// running: after the handle from <see cref="Schedule"/> completes and before the next call.
    /// </summary>
    public sealed partial class Swarm : IDisposable
    {
        public const float SpawnDistance = 22f;
        /// <summary>How long an enemy takes to grow out of the ground. Only for looks: it walks and can be hit from the start.</summary>
        public const float SproutSeconds = 0.45f;
        /// <summary>How many weapons and moves of one bunny can hit independently.</summary>
        public const int Sources = 8;
        private const int BatchSize = 32;
        // Not a cell, and not nowhere either, so that the first step always aims.
        private const int NoCell = -2;

        private readonly SwarmTuning _tuning;
        private FlowField _flow;
        private NativeArray<EnemyStats> _stats;
        private NativeArray<float2> _positions;
        private NativeArray<float2> _nextPositions;
        private NativeArray<float2> _velocities;
        private NativeArray<byte> _kinds;
        private NativeArray<float> _health;
        private NativeArray<float> _stun;
        private NativeArray<float> _hurt;
        // Which way each is drawn, in radians, or not a number for one that has only just come.
        private NativeArray<float> _headings;
        // Seconds since each began to grow out of the ground. Only for looks.
        private NativeArray<float> _ages;
        private NativeArray<EnemyMood> _moods;
        private NativeArray<float> _moodLeft;
        private NativeArray<float2> _chargeDirections;
        private NativeArray<int> _lastSerials;
        // The ones after the last enemy are free, so together they are always every number there is, once.
        private NativeArray<ushort> _names;
        // Only on a friend's phone: how far from its true place each one is still drawn. See Swarm.Telling.
        private NativeArray<float2> _slips;
        private NativeArray<Matrix4x4> _poses;
        private NativeArray<Matrix4x4> _byKind;
        private NativeArray<int> _kindStarts;
        private NativeArray<int> _cellStarts;
        private NativeArray<int> _byCell;
        private NativeArray<Prey> _prey;
        private NativeArray<bool> _touches;
        private NativeArray<bool> _clanged;
        private readonly int _allSources;
        private int4 _aimedAt = NoCell;
        private float _time;

        /// <param name="bunnies">How many there are to run after.</param>
        public Swarm(in HeightField ground, SwarmTuning tuning, EnemyStats[] kinds, int capacity, int bunnies = 1)
        {
            const Allocator keep = Allocator.Persistent;
            _allSources = Sources * bunnies;
            _tuning = tuning;
            _flow = new FlowField(ground, tuning.MaxClimb, keep);
            _stats = new NativeArray<EnemyStats>(kinds, keep);
            _positions = new NativeArray<float2>(capacity, keep);
            _nextPositions = new NativeArray<float2>(capacity, keep);
            _velocities = new NativeArray<float2>(capacity, keep);
            _kinds = new NativeArray<byte>(capacity, keep);
            _health = new NativeArray<float>(capacity, keep);
            _stun = new NativeArray<float>(capacity, keep);
            _hurt = new NativeArray<float>(capacity, keep);
            _headings = new NativeArray<float>(capacity, keep);
            _ages = new NativeArray<float>(capacity, keep);
            _moods = new NativeArray<EnemyMood>(capacity, keep);
            _moodLeft = new NativeArray<float>(capacity, keep);
            _chargeDirections = new NativeArray<float2>(capacity, keep);
            _lastSerials = new NativeArray<int>(capacity * _allSources, keep);
            _names = new NativeArray<ushort>(capacity, keep);
            for (int i = 0; i < capacity; i++) _names[i] = (ushort)i;
            _slips = new NativeArray<float2>(capacity, keep);
            _poses = new NativeArray<Matrix4x4>(capacity, keep);
            _byKind = new NativeArray<Matrix4x4>(capacity, keep);
            _kindStarts = new NativeArray<int>(kinds.Length + 1, keep);
            _byCell = new NativeArray<int>(capacity, keep);
            _cellStarts = new NativeArray<int>(_flow.CellCount + 1, keep);
            _prey = new NativeArray<Prey>(bunnies, keep);
            _touches = new NativeArray<bool>(bunnies, keep);
            _clanged = new NativeArray<bool>(1, keep);
            Hits = new NativeList<HitCircle>(64, keep);
            HitCounts = new NativeList<int>(64, keep);
            Defeated = new NativeList<Defeat>(64, keep);
            DamageBySource = new NativeArray<float>(_allSources, keep);
        }

        public int Count { get; private set; }
        public int Capacity => _positions.Length;
        public NativeArray<float2> Positions => _positions;
        public NativeArray<byte> Kinds => _kinds;
        public NativeArray<float> Health => _health;
        public NativeArray<EnemyMood> Moods => _moods;
        /// <summary>A number that stays with an enemy for as long as it lives, wherever it is in the arrays. Looks go by this.</summary>
        public NativeArray<ushort> Names => _names;
        /// <summary>One matrix per enemy, in enemy order.</summary>
        public NativeArray<Matrix4x4> Poses => _poses;
        /// <summary>The same matrices grouped by kind, ready to draw. See <see cref="RangeOf"/>.</summary>
        public NativeArray<Matrix4x4> PosesByKind => _byKind;
        /// <summary>Fill this before each step. The caller clears it.</summary>
        public NativeList<HitCircle> Hits { get; }
        /// <summary>How many enemies each entry of <see cref="Hits"/> struck in the last step.</summary>
        public NativeList<int> HitCounts { get; }
        /// <summary>Enemies that ran out of health in the last step.</summary>
        public NativeList<Defeat> Defeated { get; }
        /// <summary>Total damage dealt by each source since the start, one bunny after another.</summary>
        public NativeArray<float> DamageBySource { get; }
        public bool TouchesRadish => _touches[0];
        /// <summary>Whether anybody touched this bunny in the last step.</summary>
        public bool Touches(int bunny) => _touches[bunny];
        /// <summary>True when a shield stopped something in the last step.</summary>
        public bool Clanged => _clanged[0];

        public (int start, int count) RangeOf(int kind) => (_kindStarts[kind], _kindStarts[kind + 1] - _kindStarts[kind]);

        /// <summary>Points the flow field at Radish straight away. Steps keep it up to date after that.</summary>
        public void Aim(float2 target)
        {
            FlowField.AimJob aim = _flow.Aim(target);
            aim.Run();
            _aimedAt = aim.Targets;
        }

        public bool CanStandAt(float2 position)
        {
            int cell = _flow.CellAt(position);
            return !_flow.IsBlocked(cell) && _flow.IsReachable(cell);
        }

        /// <param name="velocity">How it is thrown, if it arrives in the air.</param>
        /// <param name="stun">Seconds before it finds its feet.</param>
        /// <param name="grown">True for one that was there already, and does not come out of the ground now.</param>
        public void Add(int kind, float2 position, float healthScale, float2 velocity = default, float stun = 0f, bool grown = false)
        {
            if (Count == Capacity) throw new InvalidOperationException("The swarm is full");
            int index = Count++;
            _kinds[index] = (byte)kind;
            _positions[index] = position;
            _velocities[index] = velocity;
            _health[index] = _stats[kind].Health * healthScale;
            _stun[index] = stun;
            _hurt[index] = 0f;
            _headings[index] = float.NaN;
            _ages[index] = grown || stun > 0f ? SproutSeconds : 0f;
            _moods[index] = EnemyMood.Chase;
            _moodLeft[index] = 0f;
            for (int source = 0; source < _allSources; source++) _lastSerials[index * _allSources + source] = 0;
        }

        public void MoveTo(int index, float2 position)
        {
            _positions[index] = position;
            _velocities[index] = float2.zero;
            _ages[index] = 0f;
        }

        /// <summary>Scatters a crowd of the first kind over open ground, away from Radish.</summary>
        public void Scatter(in HeightField ground, float2 target, int count, ulong seed)
        {
            Aim(target);
            var random = new SeededRandom(seed, 0);
            while (count-- > 0)
            {
                int cell;
                do cell = random.NextInt(_flow.CellCount);
                while (_flow.IsBlocked(cell) || !_flow.IsReachable(cell) || math.distance(_flow.Centre(cell), target) < SpawnDistance);
                Add(0, _flow.Centre(cell) + new float2(random.NextInt(100), random.NextInt(100)) / 100f - 0.5f, 1f);
            }
        }

        /// <summary>Takes defeated enemies out, filling each gap with the last enemy.</summary>
        public void RemoveDefeated()
        {
            // Highest index first, so a gap is never filled by an enemy that is itself leaving.
            NativeArray<Defeat> leaving = Defeated.AsArray();
            leaving.Sort(new HighestIndexFirst());
            foreach (Defeat defeat in leaving) RemoveAt(defeat.Index);
            Defeated.Clear();
        }

        private void RemoveAt(int index)
        {
            int last = --Count;
            _kinds[index] = _kinds[last];
            _positions[index] = _positions[last];
            _velocities[index] = _velocities[last];
            _health[index] = _health[last];
            _stun[index] = _stun[last];
            _hurt[index] = _hurt[last];
            _headings[index] = _headings[last];
            _ages[index] = _ages[last];
            _moods[index] = _moods[last];
            _moodLeft[index] = _moodLeft[last];
            _chargeDirections[index] = _chargeDirections[last];
            (_names[index], _names[last]) = (_names[last], _names[index]);
            for (int source = 0; source < _allSources; source++)
                _lastSerials[index * _allSources + source] = _lastSerials[last * _allSources + source];
        }

        /// <summary>Starts one step with a single bunny. See <see cref="Prey"/> for what each number is.</summary>
        public JobHandle Schedule(in HeightField ground, float3 radish, float radishAir, float speedScale, float dt, float2? meetAt = null, float gazeWithin = 0f, float gazeSlows = 0f)
        {
            Watch(0, new Prey { Position = radish.xz, Air = radishAir, MeetAt = meetAt ?? radish.xz, GazeWithin = gazeWithin, GazeSlows = gazeSlows });
            return Schedule(ground, speedScale, dt);
        }

        /// <summary>Says where a bunny is. Do this for each of them before every step.</summary>
        public void Watch(int bunny, in Prey prey) => _prey[bunny] = prey;

        /// <summary>Starts one step. Complete the handle before touching anything else here.</summary>
        public JobHandle Schedule(in HeightField ground, float speedScale, float dt)
        {
            _time += dt;
            JobHandle ready = default;
            int4 cells = FlowField.Nowhere;
            for (int i = 0; i < _prey.Length; i++)
                if (!_prey[i].IsGone) cells[i] = _flow.CellAt(_prey[i].MeetAt);
            if (math.any(cells != _aimedAt))
            {
                ready = _flow.Aim(cells).Schedule();
                _aimedAt = cells;
            }

            Defeated.Clear();
            HitCounts.Clear();
            HitCounts.Resize(Hits.Length, NativeArrayOptions.ClearMemory);

            JobHandle sorted = new SortJob
            {
                Count = Count,
                Flow = _flow,
                Positions = _positions,
                CellStarts = _cellStarts,
                ByCell = _byCell
            }.Schedule(ready);

            JobHandle hit = new HitJob
            {
                Flow = _flow,
                Stats = _stats,
                Kinds = _kinds,
                Positions = _positions,
                CellStarts = _cellStarts,
                ByCell = _byCell,
                Prey = _prey,
                Reach = _tuning.Reach,
                AllSources = _allSources,
                Hits = Hits.AsArray(),
                HitCounts = HitCounts.AsArray(),
                Velocities = _velocities,
                Health = _health,
                Stun = _stun,
                Hurt = _hurt,
                LastSerials = _lastSerials,
                DamageBySource = DamageBySource,
                Defeated = Defeated,
                Touches = _touches,
                Clanged = _clanged
            }.Schedule(sorted);

            JobHandle moved = new MoveJob
            {
                Ground = ground,
                Flow = _flow,
                Tuning = _tuning,
                Stats = _stats,
                Prey = _prey,
                SpeedScale = speedScale,
                Dt = dt,
                Time = _time,
                Kinds = _kinds,
                Positions = _positions,
                CellStarts = _cellStarts,
                ByCell = _byCell,
                NextPositions = _nextPositions,
                Velocities = _velocities,
                Stun = _stun,
                Hurt = _hurt,
                Moods = _moods,
                MoodLeft = _moodLeft,
                ChargeDirections = _chargeDirections,
                Names = _names,
                Slips = _slips,
                Headings = _headings,
                Ages = _ages,
                Poses = _poses
            }.Schedule(Count, BatchSize, hit);

            (_positions, _nextPositions) = (_nextPositions, _positions);
            return new GroupJob { Count = Count, Kinds = _kinds, Poses = _poses, KindStarts = _kindStarts, ByKind = _byKind }.Schedule(moved);
        }

        public void Dispose()
        {
            _flow.Dispose();
            _stats.Dispose();
            _positions.Dispose();
            _nextPositions.Dispose();
            _velocities.Dispose();
            _kinds.Dispose();
            _health.Dispose();
            _stun.Dispose();
            _hurt.Dispose();
            _headings.Dispose();
            _ages.Dispose();
            _moods.Dispose();
            _moodLeft.Dispose();
            _chargeDirections.Dispose();
            _lastSerials.Dispose();
            _names.Dispose();
            _slips.Dispose();
            _poses.Dispose();
            _byKind.Dispose();
            _kindStarts.Dispose();
            _cellStarts.Dispose();
            _byCell.Dispose();
            _prey.Dispose();
            _touches.Dispose();
            _clanged.Dispose();
            Hits.Dispose();
            HitCounts.Dispose();
            Defeated.Dispose();
            DamageBySource.Dispose();
        }

        /// <summary>An enemy looks where it is going, or at Radish if it is standing still.</summary>
        private static float2 Facing(float2 velocity, float2 toRadish) => math.lengthsq(velocity) > 0.25f ? velocity : toRadish;

        private struct HighestIndexFirst : System.Collections.Generic.IComparer<Defeat>
        {
            public int Compare(Defeat a, Defeat b) => b.Index.CompareTo(a.Index);
        }

        /// <summary>Groups enemies by flow cell, so each one only looks at its neighbours.</summary>
        [BurstCompile]
        private struct SortJob : IJob
        {
            public int Count;
            [ReadOnly] public FlowField Flow;
            [ReadOnly] public NativeArray<float2> Positions;
            public NativeArray<int> CellStarts;
            [WriteOnly] public NativeArray<int> ByCell;

            public void Execute()
            {
                for (int i = 0; i < CellStarts.Length; i++) CellStarts[i] = 0;
                for (int i = 0; i < Count; i++) CellStarts[Flow.CellAt(Positions[i])]++;

                int total = 0;
                for (int i = 0; i < CellStarts.Length; i++)
                {
                    total += CellStarts[i];
                    CellStarts[i] = total;
                }
                for (int i = Count - 1; i >= 0; i--)
                {
                    int cell = Flow.CellAt(Positions[i]);
                    int slot = CellStarts[cell] - 1;
                    CellStarts[cell] = slot;
                    ByCell[slot] = i;
                }
            }
        }

        /// <summary>Applies every hit circle to the crowd, then checks whether anyone is touching Radish.</summary>
        [BurstCompile]
        private struct HitJob : IJob
        {
            private const float BodyRadius = 0.45f;
            private const float TouchMargin = 0.12f;
            private const float JumpClearance = 0.9f;
            private const float HurtSeconds = 0.18f;

            [ReadOnly] public FlowField Flow;
            [ReadOnly] public NativeArray<EnemyStats> Stats;
            [ReadOnly] public NativeArray<byte> Kinds;
            [ReadOnly] public NativeArray<float2> Positions;
            [ReadOnly] public NativeArray<int> CellStarts;
            [ReadOnly] public NativeArray<int> ByCell;
            [ReadOnly] public NativeArray<Prey> Prey;
            public float Reach;
            public int AllSources;
            [ReadOnly] public NativeArray<HitCircle> Hits;
            public NativeArray<int> HitCounts;
            public NativeArray<float2> Velocities;
            public NativeArray<float> Health;
            public NativeArray<float> Stun;
            public NativeArray<float> Hurt;
            public NativeArray<int> LastSerials;
            public NativeArray<float> DamageBySource;
            public NativeList<Defeat> Defeated;
            public NativeArray<bool> Touches;
            public NativeArray<bool> Clanged;

            public void Execute()
            {
                Clanged[0] = false;
                for (int i = 0; i < Hits.Length; i++) Strike(i);
                for (int i = 0; i < Prey.Length; i++) Touches[i] = !Prey[i].IsGone && Prey[i].Air < JumpClearance && AnyoneTouching(Prey[i].Position);
            }

            private void Strike(int hitIndex)
            {
                HitCircle hit = Hits[hitIndex];
                Cells(hit.Centre, hit.Radius + BodyRadius, out int2 low, out int2 high);
                for (int z = low.y; z <= high.y; z++)
                {
                    int end = CellStarts[z * Flow.Side + high.x + 1];
                    for (int slot = CellStarts[z * Flow.Side + low.x]; slot < end; slot++)
                    {
                        if (hit.MaxHits > 0 && HitCounts[hitIndex] >= hit.MaxHits) return;
                        StrikeOne(hitIndex, hit, ByCell[slot]);
                    }
                }
            }

            private void StrikeOne(int hitIndex, in HitCircle hit, int enemy)
            {
                float2 away = Positions[enemy] - hit.Centre;
                float distance = math.length(away);
                int memory = enemy * AllSources + hit.Source;
                EnemyStats stats = Stats[Kinds[enemy]];
                if (Health[enemy] <= 0f || LastSerials[memory] >= hit.Serial || distance > hit.Radius + BodyRadius * stats.Size) return;

                LastSerials[memory] = hit.Serial;
                HitCounts[hitIndex]++;
                bool clang = hit.FromWeapon && stats.Shield > 0f && Stun[enemy] <= 0f && math.dot(-away, Facing(Velocities[enemy], Prey[Flow.WhoseIs(Positions[enemy])].Position - Positions[enemy])) > 0f;
                float damage = clang ? hit.Damage * (1f - stats.Shield) : hit.Damage;
                DamageBySource[hit.Source] += math.min(damage, Health[enemy]);
                Health[enemy] -= damage;
                if (clang) Clanged[0] = true;
                // A shield is no help against a shove. If it were, a row of them would walk through everything Radish throws.
                Hurt[enemy] = HurtSeconds;
                Stun[enemy] = math.max(Stun[enemy], math.max(hit.Stun, hit.Push > 0f ? HurtSeconds : 0f));
                if (hit.Push > 0f)
                {
                    float2 direction = math.lengthsq(hit.PushDirection) > 0f ? hit.PushDirection : math.normalizesafe(away, new float2(0f, 1f));
                    Velocities[enemy] = direction * hit.Push;
                }
                if (Health[enemy] <= 0f)
                    Defeated.Add(new Defeat { Index = enemy, Kind = Kinds[enemy], Source = hit.Source, Position = Positions[enemy] });
            }

            private bool AnyoneTouching(float2 radish)
            {
                float reach = Reach + TouchMargin;
                Cells(radish, reach, out int2 low, out int2 high);
                for (int z = low.y; z <= high.y; z++)
                {
                    int end = CellStarts[z * Flow.Side + high.x + 1];
                    for (int slot = CellStarts[z * Flow.Side + low.x]; slot < end; slot++)
                    {
                        int enemy = ByCell[slot];
                        if (Stun[enemy] <= 0f && Health[enemy] > 0f && math.distance(Positions[enemy], radish) < reach) return true;
                    }
                }
                return false;
            }

            private void Cells(float2 centre, float radius, out int2 low, out int2 high)
            {
                int first = Flow.CellAt(centre - radius);
                int last = Flow.CellAt(centre + radius);
                low = new int2(first % Flow.Side, first / Flow.Side);
                high = new int2(last % Flow.Side, last / Flow.Side);
            }
        }

        [BurstCompile]
        private struct MoveJob : IJobParallelFor
        {
            private const float Agility = 8f;
            private const float KnockFade = 4f;
            private const float ChargeCooldown = 1.5f;
            private const float RollAgility = 2.2f;
            private const float SlowestRoll = 0.55f;
            private const float FastestRoll = 2.6f;
            // The height of the middle of a rolling enemy, for one of size 1.
            private const float RollRadius = 0.45f;
            private const float SlipFade = 7f;
            // Radians a second. Half-way round takes about a sixth of a second.
            private const float TurnSpeed = 20f;

            [ReadOnly] public HeightField Ground;
            [ReadOnly] public FlowField Flow;
            public SwarmTuning Tuning;
            [ReadOnly] public NativeArray<EnemyStats> Stats;
            [ReadOnly] public NativeArray<Prey> Prey;
            public float SpeedScale;
            public float Dt;
            public float Time;
            [ReadOnly] public NativeArray<byte> Kinds;
            [ReadOnly] public NativeArray<float2> Positions;
            [ReadOnly] public NativeArray<int> CellStarts;
            [ReadOnly] public NativeArray<int> ByCell;
            [WriteOnly] public NativeArray<float2> NextPositions;
            public NativeArray<float2> Velocities;
            public NativeArray<float> Stun;
            public NativeArray<float> Hurt;
            public NativeArray<EnemyMood> Moods;
            public NativeArray<float> MoodLeft;
            public NativeArray<float2> ChargeDirections;
            [ReadOnly] public NativeArray<ushort> Names;
            public NativeArray<float2> Slips;
            public NativeArray<float> Headings;
            public NativeArray<float> Ages;
            [WriteOnly] public NativeArray<Matrix4x4> Poses;

            public void Execute(int index)
            {
                EnemyStats stats = Stats[Kinds[index]];
                float2 position = Positions[index];
                float2 velocity = Velocities[index];
                Prey after = Prey[Flow.WhoseIs(position)];

                if (Stun[index] > 0f)
                {
                    Stun[index] -= Dt;
                    velocity *= math.exp(-KnockFade * Dt);
                    if (Moods[index] != EnemyMood.Chase) Enter(index, EnemyMood.Rest, stats.RestSeconds);
                }
                else
                {
                    float agility = stats.Trick == EnemyTrick.Roll ? RollAgility : Agility;
                    velocity = math.lerp(velocity, WantedVelocity(index, position, after, stats), 1f - math.exp(-agility * Dt));
                    if (Moods[index] == EnemyMood.Charge) velocity = ChargeDirections[index] * stats.ChargeSpeed;
                }

                float2 next = GroundWalk.Step(Ground, position, ref velocity, Tuning.MaxClimb, Dt);
                Hurt[index] = math.max(0f, Hurt[index] - Dt);
                Velocities[index] = velocity;
                NextPositions[index] = next;
                // Rollers have no moods, so this holds how far round they have turned instead.
                if (stats.Trick == EnemyTrick.Roll) MoodLeft[index] += math.length(velocity) * Dt / (RollRadius * stats.Size);
                Slips[index] *= math.exp(-SlipFade * Dt);
                Ages[index] = math.min(Ages[index] + Dt, SproutSeconds);
                Poses[index] = Pose(index, next + Slips[index], velocity, after.Position, stats);
            }

            private float2 WantedVelocity(int index, float2 position, in Prey after, in EnemyStats stats)
            {
                float2 target = after.Position;
                float distance = math.distance(position, target);
                if (stats.Trick == EnemyTrick.Charge) UpdateCharge(index, position, target, distance, stats);

                bool walking = Moods[index] == EnemyMood.Chase && distance > Tuning.Reach;
                float2 ahead = walking ? Flow.DirectionFrom(position, target) : float2.zero;
                float2 push = Push(index, position, ahead, out float queue);
                // Queue behind whoever is in front. Without this the back rows crush the front ones.
                float speed = stats.Speed * SpeedScale * (distance < after.GazeWithin ? 1f - after.GazeSlows : 1f);
                if (stats.Trick == EnemyTrick.Roll) speed *= math.clamp(1f - math.dot(Ground.Gradient(position), ahead) * stats.RollGain, SlowestRoll, FastestRoll);
                return ahead * speed * (1f - queue) + push * Tuning.PushSpeed;
            }

            private void UpdateCharge(int index, float2 position, float2 target, float distance, in EnemyStats stats)
            {
                MoodLeft[index] -= Dt;
                if (MoodLeft[index] > 0f) return;

                switch (Moods[index])
                {
                    case EnemyMood.Chase:
                        if (distance < stats.ChargeRange && Flow.SeesTarget(position)) Enter(index, EnemyMood.WindUp, stats.WindUpSeconds);
                        break;
                    case EnemyMood.WindUp:
                        ChargeDirections[index] = math.normalizesafe(target - position, new float2(0f, 1f));
                        Enter(index, EnemyMood.Charge, stats.ChargeSeconds);
                        break;
                    case EnemyMood.Charge:
                        Enter(index, EnemyMood.Rest, stats.RestSeconds);
                        break;
                    case EnemyMood.Rest:
                        Enter(index, EnemyMood.Chase, ChargeCooldown);
                        break;
                }
            }

            private void Enter(int index, EnemyMood mood, float seconds)
            {
                Moods[index] = mood;
                MoodLeft[index] = seconds;
            }

            private float2 Push(int index, float2 position, float2 ahead, out float queue)
            {
                queue = 0f;
                int cell = Flow.CellAt(position);
                int2 at = new int2(cell % Flow.Side, cell / Flow.Side);
                int2 low = math.max(at - 1, 0);
                int2 high = math.min(at + 1, Flow.Side - 1);

                float2 push = float2.zero;
                for (int z = low.y; z <= high.y; z++)
                {
                    int end = CellStarts[z * Flow.Side + high.x + 1];
                    for (int slot = CellStarts[z * Flow.Side + low.x]; slot < end; slot++)
                    {
                        int other = ByCell[slot];
                        if (other == index) continue;
                        float2 away = position - Positions[other];
                        float distance = math.length(away);
                        if (distance >= Tuning.Spacing) continue;

                        // Two enemies on the same spot part along a direction of their own.
                        if (distance < 1e-3f) math.sincos(index * 2.4f, out away.x, out away.y);
                        else away /= distance;
                        float closeness = 1f - distance / Tuning.Spacing;
                        push += away * closeness;
                        queue = math.max(queue, math.saturate(-math.dot(away, ahead)) * math.min(1f, closeness * 4f));
                    }
                }
                return push;
            }

            private Matrix4x4 Pose(int index, float2 position, float2 velocity, float2 target, in EnemyStats stats)
            {
                int name = Names[index];
                float hop = math.abs(math.sin(Time * 9f + name * 1.7f));
                float lean = 0f;
                float roll = 0f;
                float2 facing = Facing(velocity, target - position);

                if (Stun[index] > 0f)
                {
                    hop = 0f;
                    roll = math.sin(Time * 14f + name) * 0.45f;
                    facing = target - position;
                }
                else if (Moods[index] == EnemyMood.WindUp)
                {
                    // Lean back and shiver: the player's cue to get out of the way.
                    hop = 0f;
                    lean = -0.5f;
                    roll = math.sin(Time * 55f) * 0.12f;
                    facing = target - position;
                }
                else if (Moods[index] == EnemyMood.Charge)
                {
                    hop = 0f;
                    lean = 1.1f;
                }
                else if (Moods[index] == EnemyMood.Rest)
                {
                    hop = 0f;
                    lean = 0.35f;
                }
                else if (stats.Trick == EnemyTrick.Roll)
                {
                    hop = 1f;
                    lean = MoodLeft[index];
                }

                float2 sprout = Sprout(Ages[index] / SproutSeconds);
                float squash = 1f - 0.18f * (1f - hop);
                float puff = 1f + Hurt[index] * 2.2f;
                float size = stats.Size * (0.92f + 0.16f * math.frac(name * 0.618f)) * puff;
                if (stats.Trick == EnemyTrick.Roll)
                {
                    // It is turning already, so it can only swell.
                    size *= sprout.y;
                    sprout = 1f;
                }
                float heading = math.atan2(facing.x, facing.y), before = Headings[index];
                if (!math.isnan(before))
                {
                    float round = heading - before;
                    round -= math.PI2 * math.round(round / math.PI2);
                    heading = before + math.clamp(round, -TurnSpeed * Dt, TurnSpeed * Dt);
                }
                Headings[index] = heading;
                quaternion turn = math.mul(quaternion.RotateY(heading), quaternion.EulerXYZ(lean, 0f, roll));
                float3 place = new float3(position.x, Ground.Height(position) + hop * 0.25f, position.y);
                if (stats.Trick == EnemyTrick.Roll)
                {
                    // Turns about its middle, not its feet.
                    float3 middle = new float3(0f, RollRadius * size, 0f);
                    place += middle - math.rotate(turn, middle);
                    place.y -= hop * 0.25f;
                }
                return float4x4.TRS(
                    place,
                    turn,
                    new float3(sprout.x / math.sqrt(squash), squash * sprout.y, sprout.x / math.sqrt(squash)) * size);
            }

            /// <summary>How wide and how tall it is while it grows, as shares of its size: up like a shoot, a little too far, and then it fills out.</summary>
            private static float2 Sprout(float t)
            {
                const float spring = 1.7f;
                float left = t - 1f;
                return new float2(math.lerp(0.4f, 1f, math.smoothstep(0f, 1f, t)), 1f + left * left * ((spring + 1f) * left + spring));
            }
        }

        /// <summary>Puts each kind's matrices side by side, because each kind is drawn with its own mesh.</summary>
        [BurstCompile]
        private struct GroupJob : IJob
        {
            public int Count;
            [ReadOnly] public NativeArray<byte> Kinds;
            [ReadOnly] public NativeArray<Matrix4x4> Poses;
            public NativeArray<int> KindStarts;
            [WriteOnly] public NativeArray<Matrix4x4> ByKind;

            public void Execute()
            {
                int slot = 0;
                for (int kind = 0; kind < KindStarts.Length - 1; kind++)
                {
                    KindStarts[kind] = slot;
                    for (int i = 0; i < Count; i++)
                        if (Kinds[i] == kind) ByKind[slot++] = Poses[i];
                }
                KindStarts[KindStarts.Length - 1] = slot;
            }
        }
    }
}
