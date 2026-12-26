using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage
{
    public enum BossMood
    {
        Stalk,
        WindUp,
        Act,
        Dizzy,
        Defeated
    }

    /// <summary>
    /// Whatever is behind the gate. It goes round and round its list of moves, and always warns first. After
    /// each move it is dizzy for a moment.
    /// </summary>
    public sealed partial class Boss
    {
        private const float MaxClimb = 1.2f;
        private const float JumpHeight = 5f;
        private const float RingThickness = 0.7f;
        private const float RingClearance = 0.5f;
        private const float FarAway = 30f;
        /// <summary>A burrower stops dead for this long before it comes up, so there is time to run from the spot.</summary>
        public const float SurfaceWarning = 0.6f;
        // It stops turning this long before a rush, so a sidestep works.
        private const float RushAim = 0.2f;

        private readonly BossStats _stats;
        private readonly int[] _lastSerials = new int[Swarm.Sources * Run.MostPlayers];
        private float2 _jumpFrom;
        private float2 _jumpTo;
        private float2 _skid;
        private float _skidLeft;
        private int _move;
        // A bit for each bunny that this ring has already reached.
        private int _ringSpent;

        public Boss(in BossStats stats, float2 position, float maxHealth, float health)
        {
            _stats = stats;
            Position = position;
            MaxHealth = maxHealth;
            Health = health;
            Enter(health > 0f ? BossMood.Stalk : BossMood.Defeated, stats.StalkSeconds);
        }

        public float2 Position { get; private set; }
        /// <summary>Height above the ground, during a leap.</summary>
        public float Air { get; private set; }
        public float2 Heading { get; private set; } = new float2(0f, -1f);
        public float Health { get; private set; }
        public float MaxHealth { get; }
        public BossMood Mood { get; private set; } = BossMood.Stalk;
        public float MoodLeft { get; private set; }
        /// <summary>The move it is on, or the next one while it stalks.</summary>
        public BossMove Move => _stats.Moves[_move];
        /// <summary>How many times it has done this move already, this time round.</summary>
        public int Done { get; private set; }
        /// <summary>About to rush, or rushing.</summary>
        public bool IsRushing => (Mood == BossMood.WindUp || Mood == BossMood.Act) && Move.Trick == BossTrick.Rush;
        /// <summary>Burrowing. Nothing reaches it down there, and it touches nobody.</summary>
        public bool IsUnder => Mood == BossMood.Act && Move.Trick == BossTrick.Burrow;
        /// <summary>About to come up, right where it is.</summary>
        public bool IsSurfacing => IsUnder && MoodLeft <= SurfaceWarning;
        /// <summary>How near is too near when it comes up.</summary>
        public float SurfaceReach => _stats.Radius + RingThickness + 0.3f;
        public float2 RingCentre { get; private set; }
        /// <summary>Radius of the shock ring, or 0 when there is none.</summary>
        public float RingRadius { get; private set; }
        public float Radius => _stats.Radius;

        /// <summary>Applies the frame's hits. Works like the swarm: one hit for each new serial.</summary>
        public void TakeHits(NativeArray<HitCircle> hits, NativeArray<int> hitCounts, float[] damageBySource)
        {
            if (Mood == BossMood.Defeated || IsUnder) return;
            for (int i = 0; i < hits.Length; i++)
            {
                HitCircle hit = hits[i];
                if (hit.MaxHits > 0 && hitCounts[i] >= hit.MaxHits) continue;
                if (_lastSerials[hit.Source] >= hit.Serial || math.distance(hit.Centre, Position) > hit.Radius + _stats.Radius) continue;
                _lastSerials[hit.Source] = hit.Serial;
                hitCounts[i]++;
                damageBySource[hit.Source] += math.min(hit.Damage, Health);
                Health -= hit.Damage;
                if (Health > 0f) continue;
                Health = 0f;
                RingRadius = 0f;
                Mood = BossMood.Defeated;
                return;
            }
        }

        /// <summary>Moves the boss and returns true when it hurts Radish, with nobody else about.</summary>
        public bool Step(in HeightField ground, float2 radish, float radishAir, float speedScale, float dt)
        {
            GoAfter(ground, radish, speedScale, dt);
            return Hurts(0, radish, radishAir);
        }

        /// <summary>Goes after a bunny. Ask <see cref="Hurts"/> about each of them afterwards.</summary>
        public void GoAfter(in HeightField ground, float2 radish, float speedScale, float dt)
        {
            if (Mood == BossMood.Defeated) return;

            MoodLeft -= dt;
            float2 toRadish = math.normalizesafe(radish - Position, Heading);
            Skid(ground, dt);
            switch (Mood)
            {
                case BossMood.Stalk:
                    float hurry = math.distance(radish, Position) > FarAway ? 2.5f : 1f;
                    Turn(toRadish, dt);
                    Walk(ground, Heading * _stats.Speed * speedScale * hurry, dt);
                    if (MoodLeft <= 0f) Enter(BossMood.WindUp, Move.WindUpSeconds);
                    break;

                case BossMood.WindUp:
                    if (Move.Trick != BossTrick.Rush || MoodLeft > RushAim) Turn(Aim(toRadish), dt);
                    if (MoodLeft <= 0f) Begin(radish);
                    break;

                case BossMood.Act:
                    Act(ground, radish, dt);
                    if (MoodLeft <= 0f) End();
                    break;

                case BossMood.Dizzy:
                    if (MoodLeft > 0f) break;
                    _move = (_move + 1) % _stats.Moves.Length;
                    Done = 0;
                    _skidLeft = 0f;
                    Enter(BossMood.Stalk, _stats.StalkSeconds);
                    break;
            }

            if (RingRadius <= 0f) return;
            RingRadius += _stats.RingSpeed * dt;
            if (RingRadius > _stats.RingReach) RingRadius = 0f;
        }

        /// <summary>True when it touches a bunny, or its ring does. A ring hurts each of them only once.</summary>
        public bool Hurts(int player, float2 radish, float radishAir)
        {
            if (Mood == BossMood.Defeated) return false;
            bool touched = !IsUnder && Air < 1f && radishAir < _stats.Radius && math.distance(radish, Position) < _stats.Radius + 0.4f;
            bool ringed = RingRadius > 0f && !IsRingSpent(player) && radishAir <= RingClearance && math.abs(math.distance(radish, RingCentre) - RingRadius) <= RingThickness;
            if (ringed) _ringSpent |= 1 << player;
            return touched || ringed;
        }

        private bool IsRingSpent(int player) => (_ringSpent & 1 << player) != 0;

        /// <summary>True when the ring is about to reach Radish.</summary>
        public bool RingArrivesWithin(float seconds, int player, float2 radish, float2 velocity, float pace)
        {
            if (RingRadius <= 0f || IsRingSpent(player)) return false;
            float2 outwards = radish - RingCentre;
            float gap = math.length(outwards) - RingRadius - RingThickness;
            float closing = _stats.RingSpeed * pace - math.dot(velocity, math.normalizesafe(outwards));
            return gap > -RingThickness && gap < closing * seconds;
        }

        private void Turn(float2 to, float dt)
        {
            float gap = math.atan2(Heading.x * to.y - Heading.y * to.x, math.dot(Heading, to)), most = math.radians(_stats.TurnSpeed) * dt;
            if (_stats.TurnSpeed <= 0f || math.abs(gap) <= most)
            {
                Heading = to;
                return;
            }
            math.sincos(math.sign(gap) * most, out float s, out float c);
            Heading = math.normalize(new float2(Heading.x * c - Heading.y * s, Heading.x * s + Heading.y * c));
        }

        private float2 Aim(float2 toRadish)
        {
            if (Move.Trick != BossTrick.Rush || Done == Move.Times - 1) return toRadish;
            math.sincos(math.radians(Done % 2 == 0 ? Move.Zigzag : -Move.Zigzag), out float s, out float c);
            return new float2(toRadish.x * c - toRadish.y * s, toRadish.x * s + toRadish.y * c);
        }

        private void Begin(float2 radish)
        {
            if (Move.Trick == BossTrick.Bark) StartRing();
            if (Move.Trick == BossTrick.Leap)
            {
                _jumpFrom = Position;
                float2 leap = radish - Position;
                _jumpTo = Position + math.normalizesafe(leap) * math.min(math.length(leap), Move.Reach);
            }
            _skidLeft = 0f;
            Enter(BossMood.Act, Move.Seconds);
        }

        private void Act(in HeightField ground, float2 radish, float dt)
        {
            if (Move.Trick == BossTrick.Burrow && !IsSurfacing)
            {
                float2 way = radish - Position;
                Heading = math.normalizesafe(way, Heading);
                Walk(ground, Heading * math.min(Move.Speed, math.length(way) / dt), dt);
            }
            if (Move.Trick == BossTrick.Rush) Walk(ground, Heading * Move.Speed, dt);
            if (Move.Trick != BossTrick.Leap) return;

            float t = math.saturate(1f - MoodLeft / Move.Seconds);
            Walk(ground, (_jumpTo - _jumpFrom) / Move.Seconds, dt);
            Air = LeapHeight(t);
        }

        private static float LeapHeight(float t) => 4f * JumpHeight * t * (1f - t);

        private void End()
        {
            if (Move.Trick == BossTrick.Leap || Move.Trick == BossTrick.Burrow)
            {
                Air = 0f;
                StartRing();
            }
            if (Move.Trick == BossTrick.Rush)
            {
                _skid = Heading * Move.Speed;
                _skidLeft = Move.SkidSeconds;
            }

            Done++;
            if (Done < Move.Times) Enter(BossMood.WindUp, Move.AgainSeconds);
            else Enter(BossMood.Dizzy, Move.DizzySeconds);
        }

        private void StartRing()
        {
            RingCentre = Position;
            RingRadius = _stats.Radius;
            _ringSpent = 0;
        }

        /// <summary>Slows down after a rush, whichever way it is looking by then.</summary>
        private void Skid(in HeightField ground, float dt)
        {
            if (_skidLeft <= 0f) return;
            Walk(ground, _skid * (_skidLeft / Move.SkidSeconds), dt);
            _skidLeft -= dt;
        }

        private void Walk(in HeightField ground, float2 velocity, float dt) =>
            Position = GroundWalk.Step(ground, Position, ref velocity, MaxClimb, dt);

        private void Enter(BossMood mood, float seconds)
        {
            Mood = mood;
            MoodLeft = seconds;
        }
    }
}
