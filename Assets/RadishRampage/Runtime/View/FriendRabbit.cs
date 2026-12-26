using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>The body of a bunny who is played on another phone.</summary>
    // After the run has taken its step, and before her body is posed.
    [DefaultExecutionOrder(-5)]
    public sealed class FriendRabbit : RabbitSource
    {
        // What a friend wants arrives in lumps, so she is shown a moment late and moves smoothly.
        private const float CatchUp = 14f;
        // Further off than this, she did not walk there.
        private const float Jump = 4f;

        private RunDriver _driver;
        private RunPlayer _player;
        private Friend _friend;
        private RabbitState _shown;

        public static FriendRabbit Stand(RunDriver driver, RunPlayer player)
        {
            var rabbit = new GameObject($"Friend {player.Index}").AddComponent<FriendRabbit>();
            rabbit._driver = driver;
            rabbit._player = player;
            rabbit._friend = driver.Party.Friends[player.Index];
            rabbit._shown = player.Radish;
            rabbit.transform.position = player.Radish.Position;
            RabbitView.Dress(rabbit, driver.Content);
            return rabbit;
        }

        public override ref readonly RabbitState State => ref _shown;
        public override float WalkSpeed => _driver.WalkSpeed;
        public override int Bunny => _friend.Bunny;
        public override HatData Hat => _friend.Hat == Friend.NoHat ? null : _driver.Content.Hats[_friend.Hat];
        public override float DeltaTime => _driver.DeltaTime;
        public override bool IsLoafing => _player.IsLoafing;
        public override bool IsGrazing => _player.IsGrazing;
        public override float DigDepth => _player.DigDepth;
        public override bool IsFlopped => _player.IsDown;
        public override bool IsWobbling => _player.IsSafe && !_player.IsDown;
        public override RabbitEvents TakeEvents() => _player.TakeRadishEvents();

        private void LateUpdate()
        {
            // Whoever has gone home is not there any more.
            if (_player.HasLeft)
            {
                gameObject.SetActive(false);
                return;
            }
            float dt = DeltaTime;
            float3 from = _shown.Position + _player.Radish.Velocity * dt, to = _player.Radish.Position;
            _shown = _player.Radish;
            _shown.Position = math.distance(from, to) > Jump ? to : math.lerp(from, to, 1f - math.exp(-CatchUp * dt));
            transform.position = _shown.Position;
        }
    }
}
