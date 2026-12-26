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

        private float2 _place;
        private float2 _speed;
        // Above the ground, so that she neither floats over a hill nor sinks into it.
        private float _air;
        private float _rise;

        public SmoothFollow(in RabbitState real)
        {
            Position = real.Position;
            _place = real.Position.xz;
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
    }
}
