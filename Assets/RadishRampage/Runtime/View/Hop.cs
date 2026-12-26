using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>How a bunny runs: a crouch, a push, a flight and a landing, over and over. Only for looks.</summary>
    public struct Hop
    {
        // How much of each hop is spent on the ground.
        private const float OnGround = 0.3f;
        private const float MostPitch = 13f;
        private const float Squash = 0.15f;
        private const float Reach = 0.09f;

        private float _phase;
        // 1 while she runs, and on its way there or back when she sets off or stops.
        private float _amount;
        private float _speed;

        /// <summary>Metres above where she really is.</summary>
        public float Lift { get; private set; }
        /// <summary>Metres a second, upwards.</summary>
        public float Climb { get; private set; }
        /// <summary>Degrees, nose down.</summary>
        public float Pitch { get; private set; }
        /// <summary>How much taller than usual she is. Less than 0 when she crouches.</summary>
        public float Stretch { get; private set; }

        /// <returns>True when her paws have just come down.</returns>
        public bool Step(bool running, float speed, float dt)
        {
            _amount = math.saturate(_amount + (running ? dt : -dt) * 9f);
            if (_amount == 0f)
            {
                // Sets off from the bottom of the crouch.
                this = new Hop { _phase = OnGround * 0.5f };
                return false;
            }

            // Whoever stops in the air still finishes that hop.
            if (running) _speed = math.min(speed, 14f);
            float perSecond = 2.1f + _speed * 0.14f;
            _phase += perSecond * dt;
            bool landed = _phase >= 1f;
            _phase = math.frac(_phase);
            if (_phase < OnGround)
            {
                float t = _phase / OnGround;
                Lift = Climb = 0f;
                Stretch = -Squash * math.sin(t * math.PI) * _amount;
                Pitch = math.cos(t * math.PI) * MostPitch * _amount;
            }
            else
            {
                float t = (_phase - OnGround) / (1f - OnGround), high = (0.14f + _speed * 0.035f) * _amount;
                Lift = 4f * t * (1f - t) * high;
                Climb = 4f * (1f - 2f * t) * high * perSecond / (1f - OnGround);
                Stretch = Reach * math.sin(t * math.PI) * _amount;
                Pitch = -math.cos(t * math.PI) * MostPitch * _amount;
            }
            return landed && running;
        }
    }
}
