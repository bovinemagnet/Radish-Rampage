namespace RadishRampage
{
    /// <summary>Tells a tap of the paw from a hold: a tap stamps, a hold digs. Never both from one press.</summary>
    public struct PawButton
    {
        private const float HoldSeconds = 0.25f;

        private bool _wasDown;
        private bool _spent;
        private float _held;

        public (bool thump, bool dig) Read(bool down, bool grounded, float dt)
        {
            bool pressed = down && !_wasDown;
            bool released = !down && _wasDown;
            _wasDown = down;
            if (pressed)
            {
                _held = 0f;
                // In the air there is nothing to dig, so there is no need to wait and see.
                _spent = !grounded;
                return (_spent, false);
            }
            if (_spent) return (false, false);
            if (released) return (_held < HoldSeconds, false);
            if (down) _held += dt;
            return (false, down && _held >= HoldSeconds);
        }
    }
}
