using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>
    /// Where to show a bunny who is played on another phone. What she did arrives in lumps, so she is pulled along behind
    /// it as if by a soft spring, which never changes her speed all at once.
    /// </summary>
    public struct SmoothFollow
    {
        private const float Stiffness = 13f;
        // Further off than this, she did not walk there.
        private const float Jump = 4f;
        /// <summary>How near the middles of two bunnies can be, in metres, before one would be seen inside the other.</summary>
        public const float Elbows = 1f;
        private const float Tall = 1.3f;
        // Metres per second.
        private const float Glide = 7f;

        private float2 _place;
        // Where she was seen a step ago.
        private float2 _last;
        private float2 _speed;
        // Above the ground, so that she neither floats over a hill nor sinks into it.
        private float _air;
        private float _rise;

        public SmoothFollow(in RabbitState real)
        {
            Position = real.Position;
            _place = _last = real.Position.xz;
            _speed = real.Velocity.xz;
            _air = _rise = 0f;
        }

        public float3 Position { get; private set; }
        public float3 Velocity => new float3(_speed.x, _rise, _speed.y);

        public void Step(in RabbitState real, in HeightField ground, float dt)
        {
            float2 place = real.Position.xz;
            float air = real.Grounded ? 0f : math.max(0f, real.Position.y - ground.Height(place)), rise = real.Grounded ? 0f : real.Velocity.y;
            if (math.distance(place, _place) > Jump) (_place, _speed, _air, _rise) = (place, real.Velocity.xz, air, rise);
            _last = _place;

            // A spring that gets there without swinging, worked out exactly, so that a slow phone cannot shake it. It is
            // pulled towards something that moves, so it starts from where that was a step ago.
            float left = math.exp(-Stiffness * dt);
            float2 off = _place - (place - real.Velocity.xz * dt), offSpeed = _speed - real.Velocity.xz, pull = (offSpeed + Stiffness * off) * dt;
            _place = place + (off + pull) * left;
            _speed = real.Velocity.xz + (offSpeed - Stiffness * pull) * left;
            float over = _air - (air - rise * dt), overSpeed = _rise - rise, draw = (overSpeed + Stiffness * over) * dt;
            _air = math.max(0f, air + (over + draw) * left);
            _rise = rise + (overSpeed - Stiffness * draw) * left;
            Position = new float3(_place.x, ground.Height(_place) + _air, _place.y);
        }

        /// <summary>
        /// Moves her out of another bunny: round it, at the speed at which they pass. The rules let them walk through each
        /// other, so this is only how it looks.
        /// </summary>
        public void KeepOff(in RabbitState real, in RabbitState other, in HeightField ground, float dt)
        {
            float2 there = other.Position.xz, off = _place - there, was = _last - (there - other.Velocity.xz * dt);
            // Whoever is in there already, as after a dig, glides out.
            float room = math.min(Elbows, math.length(was) + Glide * dt);
            if (math.length(off) >= room || math.abs(_air - (other.Position.y - ground.Height(there))) > Tall) return;

            // Round the side that she really is on, until she is where the two of them part.
            float2 passing = real.Velocity.xz - other.Velocity.xz, really = real.Position.xz - there;
            float side = passing.x * really.y - passing.y * really.x < 0f ? 1f : -1f;
            float from = math.atan2(was.y, was.x), left = Turn(math.atan2(passing.y, passing.x) - from) * side;
            if (left < 0f) left += 2f * math.PI;
            float turn = math.max(Turn(math.atan2(off.y, off.x) - from) * side, math.min(left, math.length(passing) * dt / room));
            math.sincos(from + turn * side, out float s, out float c);
            _place = there + room * new float2(c, s);
            _speed = (_place - _last) / dt;
            Position = new float3(_place.x, ground.Height(_place) + _air, _place.y);
        }

        /// <summary>The same turn the short way round, in radians.</summary>
        private static float Turn(float angle) => angle - 2f * math.PI * math.round(angle / (2f * math.PI));
    }
}
