using UnityEngine;

namespace RadishRampage
{
    /// <summary>The body of a bunny who is played on another phone.</summary>
    // After the run has taken its step, and before her body is posed.
    [DefaultExecutionOrder(-5)]
    public sealed class FriendRabbit : RabbitSource
    {
        private RunDriver _driver;
        private RunPlayer _player;
        private Friend _friend;
        private SmoothFollow _follow;
        private RabbitState _shown;
        private RabbitSource[] _others;

        /// <param name="others">The bunnies who stand there already. She keeps out of them.</param>
        public static FriendRabbit Stand(RunDriver driver, RunPlayer player, RabbitSource[] others)
        {
            var rabbit = new GameObject($"Friend {player.Index}").AddComponent<FriendRabbit>();
            rabbit._driver = driver;
            rabbit._player = player;
            rabbit._others = others;
            rabbit._friend = driver.Party.Friends[player.Index];
            rabbit._shown = player.Radish;
            rabbit._follow = new SmoothFollow(player.Radish);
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
            if (DeltaTime > 0f)
            {
                _follow.Step(_player.Radish, _driver.Run.Map.Ground, DeltaTime);
                // Whoever has flopped stays where she lies.
                foreach (RabbitSource other in _others)
                    if (other.gameObject.activeSelf && other.DigDepth == 0f && DigDepth == 0f && !IsFlopped) _follow.KeepOff(_player.Radish, other.State, _driver.Run.Map.Ground, DeltaTime);
            }
            _shown = _player.Radish;
            _shown.Position = _follow.Position;
            _shown.Velocity = _follow.Velocity;
            transform.position = _shown.Position;
        }
    }
}
