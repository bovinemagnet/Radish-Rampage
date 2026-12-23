using Unity.Collections;
using Unity.Mathematics;

namespace RadishRampage
{
    public enum BossMood
    {
        Stalk,
        SlamWindUp,
        SlamJump,
        RollWindUp,
        Roll,
        Dizzy,
        Defeated
    }

    /// <summary>
    /// The Marrow's Big Brother. He takes turns between two attacks, and always warns first: a slam that
    /// sends out a ring to jump over, and a roll to step out of. After each he is dizzy for a moment.
    /// </summary>
    public sealed class Boss
    {
        private const float MaxClimb = 1.2f;
        private const float JumpHeight = 5f;
        private const float RingThickness = 0.7f;
        private const float RingClearance = 0.5f;
        private const float FarAway = 30f;

        private readonly BossStats _stats;
        private readonly int[] _lastSerials = new int[Swarm.Sources];
        private float2 _jumpFrom;
        private float2 _jumpTo;
        private bool _rollNext;
        private bool _ringSpent;

        public Boss(in BossStats stats, float2 position, float maxHealth, float health)
        {
            _stats = stats;
            Position = position;
            MaxHealth = maxHealth;
            Health = health;
            Enter(health > 0f ? BossMood.Stalk : BossMood.Defeated, stats.StalkSeconds);
        }

        public float2 Position { get; private set; }
        /// <summary>Height above the ground, during a slam.</summary>
        public float Air { get; private set; }
        public float2 Heading { get; private set; } = new float2(0f, -1f);
        public float Health { get; private set; }
        public float MaxHealth { get; }
        public BossMood Mood { get; private set; } = BossMood.Stalk;
        public float MoodLeft { get; private set; }
        public float2 RingCentre { get; private set; }
        /// <summary>Radius of the shock ring, or 0 when there is none.</summary>
        public float RingRadius { get; private set; }
        public float Radius => _stats.Radius;

        /// <summary>Applies the frame's hits. Works like the swarm: one hit for each new serial.</summary>
        public void TakeHits(NativeArray<HitCircle> hits, NativeArray<int> hitCounts, float[] damageBySource)
        {
            if (Mood == BossMood.Defeated) return;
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

        /// <summary>Moves the boss and returns true when he hurts Radish.</summary>
        public bool Step(in HeightField ground, float2 radish, float radishAir, float speedScale, float dt)
        {
            if (Mood == BossMood.Defeated) return false;

            MoodLeft -= dt;
            float2 toRadish = math.normalizesafe(radish - Position, Heading);
            switch (Mood)
            {
                case BossMood.Stalk:
                    float hurry = math.distance(radish, Position) > FarAway ? 2.5f : 1f;
                    Heading = toRadish;
                    Walk(ground, toRadish * _stats.Speed * speedScale * hurry, dt);
                    if (MoodLeft <= 0f) Enter(_rollNext ? BossMood.RollWindUp : BossMood.SlamWindUp, _stats.WindUpSeconds);
                    break;

                case BossMood.SlamWindUp:
                    Heading = toRadish;
                    if (MoodLeft > 0f) break;
                    _jumpFrom = Position;
                    float2 leap = radish - Position;
                    _jumpTo = Position + math.normalizesafe(leap) * math.min(math.length(leap), _stats.SlamReach);
                    Enter(BossMood.SlamJump, _stats.SlamJumpSeconds);
                    break;

                case BossMood.SlamJump:
                    float t = math.saturate(1f - MoodLeft / _stats.SlamJumpSeconds);
                    float2 glide = (_jumpTo - _jumpFrom) / _stats.SlamJumpSeconds;
                    Walk(ground, glide, dt);
                    Air = 4f * JumpHeight * t * (1f - t);
                    if (MoodLeft > 0f) break;
                    Air = 0f;
                    RingCentre = Position;
                    RingRadius = _stats.Radius;
                    _ringSpent = false;
                    _rollNext = true;
                    Enter(BossMood.Dizzy, _stats.DizzySeconds);
                    break;

                case BossMood.RollWindUp:
                    // He stops turning just before he goes, so a sidestep works.
                    if (MoodLeft > 0.2f) Heading = toRadish;
                    if (MoodLeft <= 0f) Enter(BossMood.Roll, _stats.RollSeconds);
                    break;

                case BossMood.Roll:
                    Walk(ground, Heading * _stats.RollSpeed, dt);
                    if (MoodLeft > 0f) break;
                    _rollNext = false;
                    Enter(BossMood.Dizzy, _stats.DizzySeconds);
                    break;

                case BossMood.Dizzy:
                    if (MoodLeft <= 0f) Enter(BossMood.Stalk, _stats.StalkSeconds);
                    break;
            }

            bool touched = Air < 1f && radishAir < _stats.Radius && math.distance(radish, Position) < _stats.Radius + 0.4f;
            return SpreadRing(radish, radishAir, dt) || touched;
        }

        /// <summary>True when the ring is about to reach Radish.</summary>
        public bool RingArrivesWithin(float seconds, float2 radish, float2 velocity, float pace)
        {
            if (RingRadius <= 0f || _ringSpent) return false;
            float2 outwards = radish - RingCentre;
            float gap = math.length(outwards) - RingRadius - RingThickness;
            float closing = _stats.RingSpeed * pace - math.dot(velocity, math.normalizesafe(outwards));
            return gap > -RingThickness && gap < closing * seconds;
        }

        private bool SpreadRing(float2 radish, float radishAir, float dt)
        {
            if (RingRadius <= 0f) return false;
            RingRadius += _stats.RingSpeed * dt;
            if (RingRadius > _stats.RingReach)
            {
                RingRadius = 0f;
                return false;
            }

            if (_ringSpent || radishAir > RingClearance || math.abs(math.distance(radish, RingCentre) - RingRadius) > RingThickness) return false;
            _ringSpent = true;
            return true;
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
