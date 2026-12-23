using System;
using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Plays a <see cref="Run"/> in real time, and knows whether a menu is in the way.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class RunDriver : RabbitSource
    {
        private const float LongestFrame = 0.05f;

        [SerializeField] private RunContent _content;
        [SerializeField] private HillWorld _world;
        [SerializeField] private PlayerInput _input;
        [SerializeField] private FollowCamera _camera;

        private Run _run;

        public Run Run => _run;
        public RunContent Content => _content;
        public ref readonly HeightField Ground => ref _world.Ground;
        public bool OnTitle { get; private set; } = true;
        public bool Paused { get; private set; }
        /// <summary>True on frames when the run has just taken a step.</summary>
        public bool Stepped { get; private set; }

        /// <summary>True while the run is moving, with no menu or card in the way.</summary>
        public bool Moving => !OnTitle && !Paused && _run.Phase == RunPhase.Playing;

        public override ref readonly RabbitState State => ref _run.Radish;
        public override float WalkSpeed => _content.Rabbit.WalkSpeed;
        public override float DeltaTime => Moving || OnTitle || _run.Phase == RunPhase.Over ? Time.deltaTime : 0f;
        public override bool IsLoafing => _run.IsLoafing;
        public override bool IsFlopped => _run.Phase == RunPhase.Over && _run.Hearts <= 0;
        public override bool IsWobbling => _run.IsSafe && _run.Hearts > 0;
        public override RabbitEvents TakeEvents() => _run.TakeRadishEvents();

#if UNITY_EDITOR || RADISH_BENCHMARK
        /// <summary>Plays instead of a person, when set.</summary>
        public RunBot Bot { get; set; }
#endif

        public event Action RunStarted;

        private void Awake() => NewRun(Run.FullLength);

        private void Start()
        {
            transform.position = _run.Radish.Position;
            _input.Listening = false;
            _camera.FaceRabbit();
        }

        private void OnDestroy() => _run?.Dispose();

        public void Play(float length)
        {
            NewRun(length);
            OnTitle = Paused = false;
            _camera.Restart();
            RunStarted?.Invoke();
        }

        public void GoToTitle()
        {
            NewRun(Run.FullLength);
            OnTitle = true;
            Paused = false;
            _camera.FaceRabbit();
            RunStarted?.Invoke();
        }

        public void Pause()
        {
            if (Moving) Paused = true;
        }

        public void CarryOn() => Paused = false;

        private void NewRun(float length)
        {
            _run?.Dispose();
            _run = new Run(_content, _world.Ground, (ulong)DateTime.UtcNow.Ticks, length);
        }

        private void OnApplicationPause(bool leaving)
        {
            if (leaving && _run != null) Pause();
        }

        private void Update()
        {
            if (_input.PausePressed)
            {
                if (Paused) CarryOn();
                else Pause();
            }

            Stepped = Moving;
            _input.Listening = Moving;
            if (!Moving) return;

            _run.Begin(ReadInput(), math.min(Time.deltaTime, LongestFrame));
        }

        private RunInput ReadInput()
        {
#if UNITY_EDITOR || RADISH_BENCHMARK
            if (Bot != null) return Bot.Think();
#endif
            CameraOrbit orbit = _camera.Orbit;
            return new RunInput
            {
                Move = orbit.Right * _input.Move.x + orbit.Forward * _input.Move.y,
                ButtonHeld = _input.ButtonHeld,
                Thump = _input.ThumpPressed
            };
        }

        private void LateUpdate()
        {
            _run.Finish();
            transform.position = _run.Radish.Position;
        }
    }
}
