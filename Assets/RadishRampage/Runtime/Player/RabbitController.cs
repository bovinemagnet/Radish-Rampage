using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Radish on her own, with nothing to fight.</summary>
    public sealed class RabbitController : RabbitSource
    {
        private const float LongestStep = 1f / 60f;
        private const float LongestFrame = 0.1f;

        [SerializeField] private HillWorld _world;
        [SerializeField] private PlayerInput _input;
        [SerializeField] private FollowCamera _camera;
        [SerializeField] private RabbitTuning _tuning = RabbitTuning.Default;

        private RabbitState _state;

        public override ref readonly RabbitState State => ref _state;
        public override float WalkSpeed => _tuning.WalkSpeed;

        private void Start()
        {
            _state = RabbitMotor.Spawn(_world.Ground, GreyHill.Start);
            transform.position = _state.Position;
        }

        private void Update()
        {
            float dt = math.min(Time.deltaTime, LongestFrame);
            if (dt <= 0f) return;

            CameraOrbit orbit = _camera.Orbit;
            var input = new RabbitInput
            {
                Move = orbit.Right * _input.Move.x + orbit.Forward * _input.Move.y,
                ButtonHeld = _input.ButtonHeld
            };

            int steps = (int)math.ceil(dt / LongestStep - 0.01f);
            for (int i = 0; i < steps; i++)
                RabbitMotor.Step(ref _state, input, _tuning, _world.Ground, dt / steps);

            transform.position = _state.Position;
        }

        public override RabbitEvents TakeEvents()
        {
            RabbitEvents events = _state.Events;
            _state.Events = RabbitEvents.None;
            return events;
        }
    }
}
