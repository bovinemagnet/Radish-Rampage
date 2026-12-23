using System;
using Unity.Mathematics;

namespace RadishRampage
{
    [Flags]
    public enum RabbitEvents
    {
        None = 0,
        Binky = 1,
        Twist = 2,
        Landed = 4
    }

    /// <summary>What the player is asking for. <see cref="Move"/> is in world space, at most 1 long.</summary>
    public struct RabbitInput
    {
        public float2 Move;
        public bool ButtonHeld;
    }

    /// <summary>Every number that changes how Radish feels. Speeds are metres per second.</summary>
    [Serializable]
    public struct RabbitTuning
    {
        public float WalkSpeed;
        public float GroundAcceleration;
        public float AirAcceleration;
        public float Gravity;
        public float BinkySpeed;
        public float TwistSpeed;
        public float SlideGravity;
        public float SlideFriction;
        public float MaxSlideSpeed;
        /// <summary>How quickly fast movement turns towards the stick, in radians per second.</summary>
        public float FastTurnRate;
        /// <summary>How quickly speed above walking fades once a slide ends.</summary>
        public float CarryFade;
        /// <summary>Steepest ground Radish can climb, as rise over run.</summary>
        public float MaxClimb;
        /// <summary>A ground press shorter than this is a binky; longer is only a slide.</summary>
        public float TapSeconds;
        /// <summary>How long after leaving the ground a tap still counts as a ground jump.</summary>
        public float LateJumpSeconds;
        /// <summary>How long before landing a tap is remembered.</summary>
        public float EarlyJumpSeconds;

        public static RabbitTuning Default => new RabbitTuning
        {
            WalkSpeed = 7f,
            GroundAcceleration = 45f,
            AirAcceleration = 18f,
            Gravity = 26f,
            BinkySpeed = 10.5f,
            TwistSpeed = 8f,
            SlideGravity = 24f,
            SlideFriction = 2.5f,
            MaxSlideSpeed = 20f,
            FastTurnRate = 2.6f,
            CarryFade = 5f,
            MaxClimb = 1.2f,
            TapSeconds = 0.2f,
            LateJumpSeconds = 0.1f,
            EarlyJumpSeconds = 0.15f
        };
    }

    public struct RabbitState
    {
        public float3 Position;
        public float3 Velocity;
        public bool Grounded;
        public bool Sliding;
        public bool TwistUsed;
        /// <summary>What happened since the reader last cleared this.</summary>
        public RabbitEvents Events;
        /// <summary>Downward speed at the most recent landing.</summary>
        public float LandingSpeed;

        internal bool WasHeld;
        internal bool PressStartedOnGround;
        internal bool Jumped;
        internal float HeldSeconds;
        internal float AirSeconds;
        internal float EarlyJumpLeft;
    }

    /// <summary>Radish's movement as plain maths over the height grid, so it can be tested without a scene.</summary>
    public static class RabbitMotor
    {
        private const float EdgeMargin = 1.5f;
        private const float MinTakeOffClimb = 1f;
        private const float DiveSpeed = 28f;
        private const float TumbleSpeed = 8f;
        private const float TumbleHop = 5f;

        public static RabbitState Spawn(in HeightField ground, float2 position) => new RabbitState
        {
            Position = new float3(position.x, ground.Height(position), position.y),
            Grounded = true
        };

        public static void Step(ref RabbitState state, in RabbitInput input, in RabbitTuning tuning,
            in HeightField ground, float dt)
        {
            ReadButton(ref state, input.ButtonHeld, tuning, dt);
            state.Sliding = state.Grounded && input.ButtonHeld;

            float2 gradient = ground.Gradient(state.Position.xz);
            float2 velocity = Steer(state, input.Move, gradient, tuning, dt);
            float2 position = MoveAcross(state, ref velocity, tuning, ground, dt);

            state.Velocity.x = velocity.x;
            state.Velocity.z = velocity.y;
            state.Position.x = position.x;
            state.Position.z = position.y;

            if (state.Grounded) FollowGround(ref state, tuning, ground, dt);
            else Fall(ref state, tuning, ground, dt);
        }

        /// <summary>Drops straight down for a Thump. Does nothing on the ground.</summary>
        public static void Dive(ref RabbitState state)
        {
            if (state.Grounded) return;
            state.Velocity = new float3(0f, -DiveSpeed, 0f);
            state.TwistUsed = true;
        }

        /// <summary>A binky that nobody pressed the button for. Does nothing in the air.</summary>
        public static void Hop(ref RabbitState state, in RabbitTuning tuning)
        {
            if (state.Grounded) Binky(ref state, tuning);
        }

        /// <summary>Keeps Radish on the ground whatever it does, for when she is under it.</summary>
        public static void StayDown(ref RabbitState state, in HeightField ground)
        {
            state.Position.y = ground.Height(state.Position.xz);
            state.Velocity.y = 0f;
            state.Grounded = true;
        }

        /// <summary>Topples Radish off somewhere she may not stay. Her button does nothing until she lands.</summary>
        public static void Tumble(ref RabbitState state, float2 towards)
        {
            float2 away = math.normalizesafe(towards, new float2(0f, 1f)) * TumbleSpeed;
            state.Velocity = new float3(away.x, TumbleHop, away.y);
            state.Grounded = false;
            state.Sliding = false;
            state.Jumped = true;
            state.TwistUsed = true;
        }

        private static void ReadButton(ref RabbitState state, bool held, in RabbitTuning tuning, float dt)
        {
            bool pressed = held && !state.WasHeld;
            bool released = !held && state.WasHeld;
            state.WasHeld = held;
            state.EarlyJumpLeft -= dt;
            if (held) state.HeldSeconds += dt;

            bool canJump = state.Grounded || (!state.Jumped && state.AirSeconds <= tuning.LateJumpSeconds);
            if (pressed)
            {
                state.HeldSeconds = 0f;
                state.PressStartedOnGround = canJump;
                if (!canJump)
                {
                    if (state.TwistUsed) state.EarlyJumpLeft = tuning.EarlyJumpSeconds;
                    else Twist(ref state, tuning);
                }
            }
            else if (released && state.PressStartedOnGround && canJump && state.HeldSeconds <= tuning.TapSeconds)
            {
                Binky(ref state, tuning);
            }
        }

        private static void Binky(ref RabbitState state, in RabbitTuning tuning)
        {
            // Running uphill adds to the jump; running downhill never weakens it.
            state.Velocity.y = tuning.BinkySpeed + math.max(0f, state.Velocity.y) * 0.5f;
            state.Grounded = false;
            state.Jumped = true;
            state.PressStartedOnGround = false;
            state.EarlyJumpLeft = 0f;
            state.Events |= RabbitEvents.Binky;
        }

        private static void Twist(ref RabbitState state, in RabbitTuning tuning)
        {
            state.Velocity.y = math.max(state.Velocity.y, tuning.TwistSpeed);
            state.TwistUsed = true;
            state.Events |= RabbitEvents.Twist;
        }

        private static float2 Steer(in RabbitState state, float2 move, float2 gradient, in RabbitTuning tuning, float dt)
        {
            float2 velocity = state.Velocity.xz;
            bool tooSteep = state.Grounded && math.length(gradient) > tuning.MaxClimb;

            if (state.Sliding || tooSteep)
            {
                velocity -= gradient / (1f + math.lengthsq(gradient)) * tuning.SlideGravity * dt;
                float speed = math.length(velocity);
                velocity = TurnTowards(velocity, move, tuning.FastTurnRate * dt);
                float slower = math.min(math.max(0f, speed - tuning.SlideFriction * dt), tuning.MaxSlideSpeed);
                return math.normalizesafe(velocity) * slower;
            }

            float current = math.length(velocity);
            if (current > tuning.WalkSpeed + 0.1f && math.dot(velocity, move) > 0f)
            {
                // Speed won on a slope fades gently instead of snapping back to a walk.
                float fade = state.Grounded ? tuning.CarryFade : 0f;
                velocity = TurnTowards(velocity, move, tuning.FastTurnRate * dt);
                return math.normalizesafe(velocity) * math.max(tuning.WalkSpeed, current - fade * dt);
            }

            float2 change = move * tuning.WalkSpeed - velocity;
            float most = (state.Grounded ? tuning.GroundAcceleration : tuning.AirAcceleration) * dt;
            float wanted = math.length(change);
            return wanted <= most ? velocity + change : velocity + change / wanted * most;
        }

        private static float2 TurnTowards(float2 velocity, float2 move, float maxRadians)
        {
            if (math.lengthsq(move) < 1e-4f || math.lengthsq(velocity) < 1e-4f) return velocity;

            float cross = velocity.x * move.y - velocity.y * move.x;
            float angle = math.clamp(math.atan2(cross, math.dot(velocity, move)), -maxRadians, maxRadians);
            math.sincos(angle, out float s, out float c);
            return new float2(velocity.x * c - velocity.y * s, velocity.x * s + velocity.y * c);
        }

        private static float2 MoveAcross(in RabbitState state, ref float2 velocity, in RabbitTuning tuning,
            in HeightField ground, float dt)
        {
            float2 from = state.Position.xz;
            float limit = ground.HalfSize - EdgeMargin;

            // Two tries: the first slides along the wall, the second gives up in a corner.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                float2 to = math.clamp(from + velocity * dt, -limit, limit);
                float2 gradient = ground.Gradient(to);
                bool wall = math.length(gradient) > tuning.MaxClimb
                            && math.dot(gradient, velocity) > 0f
                            && ground.Height(to) > state.Position.y + 1e-3f;
                if (!wall) return to;

                float2 uphill = math.normalize(gradient);
                velocity -= uphill * math.dot(velocity, uphill);
            }

            velocity = float2.zero;
            return from;
        }

        private static void FollowGround(ref RabbitState state, in RabbitTuning tuning, in HeightField ground, float dt)
        {
            float2 velocity = state.Velocity.xz;
            float climb = math.dot(velocity, ground.Gradient(state.Position.xz));
            bool groundFallsAway = state.Velocity.y > MinTakeOffClimb
                                   && state.Velocity.y - climb > tuning.Gravity * dt * 1.5f
                                   && math.length(velocity) > tuning.WalkSpeed * 1.15f;
            if (groundFallsAway)
            {
                state.Grounded = false;
                state.Jumped = false;
                state.AirSeconds = 0f;
                state.TwistUsed = false;
                Fall(ref state, tuning, ground, dt);
                return;
            }

            state.Velocity.y = climb;
            state.Position.y = ground.Height(state.Position.xz);
            state.AirSeconds = 0f;
            state.Jumped = false;
            state.TwistUsed = false;
        }

        private static void Fall(ref RabbitState state, in RabbitTuning tuning, in HeightField ground, float dt)
        {
            state.Sliding = false;
            state.AirSeconds += dt;
            state.Velocity.y -= tuning.Gravity * dt;
            state.Position.y += state.Velocity.y * dt;

            float floor = ground.Height(state.Position.xz);
            if (state.Position.y > floor) return;

            state.Position.y = floor;
            float2 gradient = ground.Gradient(state.Position.xz);
            float climb = math.dot(state.Velocity.xz, gradient);
            // Still rising faster than the ground: skim over it rather than sticking to it.
            if (state.Velocity.y > climb && state.Velocity.y > 0f) return;

            Land(ref state, tuning, gradient, climb);
        }

        private static void Land(ref RabbitState state, in RabbitTuning tuning, float2 gradient, float climb)
        {
            state.LandingSpeed = math.max(0f, climb - state.Velocity.y);
            state.Grounded = true;
            state.Jumped = false;
            state.TwistUsed = false;
            state.AirSeconds = 0f;
            state.Events |= RabbitEvents.Landed;

            if (state.WasHeld)
            {
                // Landing on a downhill in a slide turns the fall into forward speed.
                float3 normal = math.normalize(new float3(-gradient.x, 1f, -gradient.y));
                state.Velocity -= normal * math.dot(state.Velocity, normal);
                float speed = math.length(state.Velocity.xz);
                if (speed > tuning.MaxSlideSpeed) state.Velocity *= tuning.MaxSlideSpeed / speed;
            }
            else
            {
                state.Velocity.y = climb;
            }

            if (state.EarlyJumpLeft <= 0f) return;
            if (state.WasHeld) state.PressStartedOnGround = true;
            else Binky(ref state, tuning);
        }
    }
}
