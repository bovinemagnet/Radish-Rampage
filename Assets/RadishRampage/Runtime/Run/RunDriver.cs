using System;
using System.Linq;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Plays a <see cref="Run"/> in real time, and knows whether a menu is in the way.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class RunDriver : RabbitSource
    {
        private const float SaveEverySeconds = 5f;

        [SerializeField] private RunContent _content;
        [SerializeField] private HillWorld _world;
        [SerializeField] private PlayerInput _input;
        [SerializeField] private FollowCamera _camera;

        private Run _run;
        private PawButton _paw;
        private Settings _settings;
        private Burrow _burrow;
        private HatData _hat;
        // Below 0 once the run has been paid for.
        private float _savedAt;

        public Run Run => _run;
        public RunContent Content => _content;
        public Burrow Burrow => _burrow;
        /// <summary>Kept from run to run until the game is closed.</summary>
        public Dials Dials { get; } = new Dials();
        public bool OnTitle { get; private set; } = true;
        public bool Paused { get; private set; }

        /// <summary>The friends to play with, or null when playing alone.</summary>
        public Party Party { get; private set; }

        /// <summary>True while friends are gathering, before a run or between two.</summary>
        public bool InLobby => Party != null && Party.Run == null;

        /// <summary>True when friends are in this run too. It stays true after the party has let go of the run, until it is put away.</summary>
        public bool IsShared { get; private set; }

        /// <summary>Why the last party ended without this player asking for it, until somebody has read it.</summary>
        public PartyEnd Parted { get; set; }

        /// <summary>Where the full game is bought.</summary>
        public IShop Shop { get; set; } = new PretendShop();

        /// <summary>Closes a page that is open over the game, and says whether there was one. The back button tries this first.</summary>
        public Func<bool> ClosePage { get; set; }

        /// <summary>True on frames when the run has just taken a step.</summary>
        public bool Stepped { get; private set; }

        /// <summary>True while the run is moving, with no menu or card in the way.</summary>
        public bool Moving => !OnTitle && !Paused && (IsShared ? Party.IsMoving : _run.Phase == RunPhase.Playing);

        public override ref readonly RabbitState State => ref _run.Radish;
        public override float WalkSpeed => _content.Rabbit.WalkSpeed;
        public override float DeltaTime => Moving || OnTitle || _run.Phase == RunPhase.Over ? Time.deltaTime : 0f;
        // Not quite into the camera, on the title.
        public override float? Facing => OnTitle ? math.degrees(_camera.Orbit.Yaw) + 160f : null;
        public override int Bunny => math.min(_settings.Bunny, _content.Bunnies.Length - 1);
        public override bool IsLoafing => _run.IsLoafing;
        public override bool IsGrazing => _run.IsGrazing;
        public override float DigDepth => _run.DigDepth;
        public override bool IsFlopped => _run.Me.IsDown || _run.Phase == RunPhase.Over && _run.Hearts <= 0;
        public override bool IsWobbling => _run.IsSafe && _run.Hearts > 0;
        public override RabbitEvents TakeEvents() => _run.TakeRadishEvents();

#if UNITY_EDITOR || RADISH_BENCHMARK
        /// <summary>Plays instead of a person, when set.</summary>
        public RunBot Bot { get; set; }
#endif

        public event Action RunStarted;

        /// <summary>True on the title screen when an unfinished run is waiting there.</summary>
        public bool CanCarryOn => OnTitle && _run.Clock > 0f;

        private void Awake()
        {
            _settings = Settings.Load();
            _burrow = Burrow.Load();
            _hat = _burrow.Wearing(_content);
            TakeUpOwnRun();
        }

        /// <summary>The run that is waiting on this phone, or else a new one.</summary>
        private void TakeUpOwnRun()
        {
            Run saved = SavedRun.Load(_content);
            if (saved != null) Use(saved);
            else NewRun(Run.FullLength, NextMap);
        }

        private void Start()
        {
            transform.position = _run.Radish.Position;
            _input.Listening = false;
            _camera.FaceRabbit();
        }

        private void OnDestroy()
        {
            Party?.Dispose();
            _run?.Dispose();
        }

        /// <summary>Where the next run will be.</summary>
        public MapData NextMap => _burrow.HasFullGame && _settings.Map <= _content.FullGameMaps.Length ? _content.Maps.ElementAt(_settings.Map) : _content.Map;

        /// <summary>Goes on to the next map, round and round the list.</summary>
        public void SwapMap()
        {
            _settings.Map = (Array.IndexOf(_content.FullGameMaps, NextMap) + 2) % (_content.FullGameMaps.Length + 1);
            _settings.Save();
            (Party as HostParty)?.GoTo(NextMap);
            // A run that is waiting to be carried on stays where it is.
            if (CanCarryOn) return;
            NewRun(Run.FullLength, NextMap);
            _camera.FaceRabbit();
            RunStarted?.Invoke();
        }

        public void Play(float length) => Play(length, NextMap);

        private void Play(float length, MapData map)
        {
            NewRun(length, map);
            SetOff();
        }

        /// <summary>Plays the run that belongs to a family seed.</summary>
        public void PlayFamily(ulong seed)
        {
            NewRun(Run.FullLength, seed, Burrow.FreeItems(_content), _content.Map);
            SetOff();
        }

        /// <summary>Another go. A family seed gives the same garden again, so two players can compare.</summary>
        public void PlayAgain()
        {
            if (Party is HostParty host)
            {
                host.BackToLobby();
                WaitInLobby();
            }
            else if (FamilySeed.Is(_run.Seed)) PlayFamily(_run.Seed);
            else Play(_run.Length, _run.MapKind);
        }

        private void SetOff()
        {
            OnTitle = Paused = false;
            _camera.Restart(_settings.CameraDistance);
            RunStarted?.Invoke();
        }

        /// <summary>Leaves the run. One that is not over yet waits on the title screen, in case it was a slip.</summary>
        public void GoToTitle()
        {
            if (Party != null) LeaveParty();
            else if (_run.Phase == RunPhase.Over) NewRun(Run.FullLength, NextMap);
            else SavedRun.WriteNow(_run);
            ShowTitle();
        }

        private void ShowTitle()
        {
            OnTitle = true;
            Paused = false;
            _camera.FaceRabbit();
            RunStarted?.Invoke();
        }

        /// <summary>What the others see of this player.</summary>
        public Friend Self => new Friend { Bunny = Bunny, Hat = Array.IndexOf(_content.Hats, _hat), Assists = _settings.Assists };

        /// <summary>Joins some friends, in the lobby. A run of this player's own that is waiting stays where it is.</summary>
        public void Join(Party party)
        {
            if (CanCarryOn) SavedRun.WriteNow(_run);
            Party = party;
            party.Started += run =>
            {
                // The one before this may be over without anybody here having seen the lobby in between.
                if (IsShared) PayUp();
                Use(run);
                IsShared = true;
                SetOff();
            };
        }

        /// <summary>Sets off with everybody who is in the lobby. Only the host can.</summary>
        public void PlayTogether(float length) => ((HostParty)Party).Start((ulong)DateTime.UtcNow.Ticks, length, NextMap, _burrow.Open(_content));

        private void LeaveParty()
        {
            Party.Dispose();
            if (IsShared) PutSharedRunAway();
            Party = null;
        }

        /// <summary>After a run together, when the friends stay for another.</summary>
        private void WaitInLobby()
        {
            PutSharedRunAway();
            ShowTitle();
        }

        private void PutSharedRunAway()
        {
            PayUp();
            IsShared = false;
            TakeUpOwnRun();
        }

        private void PayUp()
        {
            if (_savedAt >= 0f) Settle();
        }

        /// <summary>Hears what the others have done. Never in the middle of a step.</summary>
        private void KeepUpWithFriends()
        {
            Party.Update(Time.unscaledDeltaTime);
            if (Party.End != PartyEnd.None)
            {
                Parted = Party.End;
                GoToTitle();
            }
            else if (IsShared && Party.Run == null) WaitInLobby();
        }

        /// <summary>Takes one of the open cards.</summary>
        public void Choose(int card)
        {
            if (IsShared) Party.Choose(card);
            else _run.Choose(card);
        }

        /// <summary>Where the clock is on the screen, in pixels.</summary>
        public Rect ClockArea { set => _input.Zones.ClockArea = value; }

        public void Pause()
        {
            if (!Moving) return;
            Paused = true;
            Party?.Pause(true);
            KeepZoom();
        }

        // Not on every pinch, because writing to the device can cost a frame.
        private void KeepZoom()
        {
            if (_settings.CameraDistance == _camera.Orbit.Distance) return;
            _settings.CameraDistance = _camera.Orbit.Distance;
            _settings.Save();
        }

        public void CarryOn()
        {
            if (OnTitle) _camera.Restart(_settings.CameraDistance);
            OnTitle = Paused = false;
            Party?.Pause(false);
        }

        /// <summary>What the player has chosen. After changing anything, call <see cref="KeepSettings"/>.</summary>
        public Settings Settings => _settings;

        /// <summary>The player's own rules, or the usual ones.</summary>
        public TunnelRules Tunnels => _settings.Tunnels ?? _content.Tuning.Tunnels;

        /// <summary>Keeps the settings on the device, and makes them count at once.</summary>
        public void KeepSettings()
        {
            _settings.Save();
            UseSettings();
            Party?.Introduce(Self);
        }

        private void UseSettings()
        {
            _run.Assists = _settings.Assists;
            // In a run on somebody else's phone, theirs count.
            if (!_run.IsCopy) _run.Tunnels = Tunnels;
            _run.Ability = _content.Bunnies[Bunny].Ability;
            _input.LeftHanded = _settings.LeftHanded;
            _input.ButtonScale = _settings.ButtonPercent / 100f;
            _input.MouseScale = _settings.MousePercent / 100f;
            AudioListener.volume = _settings.VolumePercent / 100f;
        }

        /// <summary>Changes bunny, going round and round the list. A run that is waiting carries on with the new one.</summary>
        public void SwapBunny(int step)
        {
            int count = _content.Bunnies.Length;
            _settings.Bunny = (Bunny + step + count) % count;
            KeepSettings();
        }

        public override HatData Hat => _hat;

        /// <summary>The hats that the last run earned for the first time.</summary>
        public HatData[] NewHats { get; private set; } = Array.Empty<HatData>();

        /// <summary>Whether the run that has just ended had the most splats ever.</summary>
        public bool IsNewBest { get; private set; }

        /// <summary>Which place the run that has just ended took among the best on its map, from 1, or 0 for none.</summary>
        public int Place { get; private set; }

        /// <summary>Changes hats, or goes without for null. Looks only.</summary>
        public void PutOn(HatData hat)
        {
            _burrow.Wear(hat);
            _hat = hat;
            Party?.Introduce(Self);
        }

        private void NewRun(float length, MapData map) => NewRun(length, (ulong)DateTime.UtcNow.Ticks, _burrow.Open(_content), map);

        private void NewRun(float length, ulong seed, ItemSet open, MapData map)
        {
            // A run left waiting still pays for what was played of it.
            if (_run != null && _savedAt >= 0f) Settle();
            SavedRun.Delete();
            Use(new Run(_content, seed, length, _settings.Assists, open, map));
        }

        /// <summary>Pays for a run, in Clover and in hats.</summary>
        private void Settle()
        {
            _burrow.Bank(_run.Clover);
            NewHats = _burrow.Award(_content, _run);
            // Four bunnies splat far more than one, so a run together would spoil the lists.
            IsNewBest = !IsShared && _burrow.KeepBest(_run.Defeats);
            Place = IsShared ? 0 : _burrow.KeepRun(_run.MapKind, new BestRun(_run.Defeats, (int)_run.Clock, Bunny));
            _savedAt = -1f;
        }

        private void Use(Run run)
        {
            Run last = _run;
            _run = run;
            UseSettings();
            if (!run.IsCopy) _run.Dials = Dials;
            _savedAt = run.Clock;
            // The sun first, because the ground is shaded by it.
            run.MapKind.Look.Light();
            _world.Show(run.Map.Ground, run.MapKind.Look);
            last?.Dispose();
        }

        private void OnApplicationPause(bool leaving)
        {
            if (_run == null) return;
            if (!leaving)
            {
                Party?.Pause(Paused);
                return;
            }
            // The phone may interrupt half way through a frame, while the crowd is still moving.
            FinishStep();
            if (!OnTitle && !IsShared && _run.Phase != RunPhase.Over) SavedRun.WriteNow(_run);
            Pause();
            // With a card open there is nothing to pause here, but the others must know why nobody picks.
            Party?.Pause(true);
        }

        // A computer closes the game without putting it away first.
        private void OnApplicationQuit() => OnApplicationPause(true);

        private void FinishStep()
        {
            if (IsShared) Party.Finish();
            else _run.Finish();
        }

        private void Update()
        {
            if (Party != null) KeepUpWithFriends();
            if (_input.PausePressed && !(ClosePage?.Invoke() ?? false))
            {
                if (Paused) CarryOn();
                else Pause();
            }
            if (_input.ClockTapped) Pause();

            // When a run on another phone stops for cards, what happened last still has to be seen here.
            bool lastNews = IsShared && !OnTitle && _run.Phase != RunPhase.Playing && _run.HasNews;
            Stepped = Moving || lastNews;
            _input.Listening = Moving;
            // A paw that was down when the cards opened is forgotten.
            if (!Moving) _paw = default;
            if (!Stepped) return;

            RunInput input = Moving ? ReadInput() : default;
            float dt = math.min(Time.deltaTime, Party.LongestStep);
            if (IsShared) Party.Begin(input, dt);
            else _run.Begin(input, dt);
        }

        private RunInput ReadInput()
        {
#if UNITY_EDITOR || RADISH_BENCHMARK
            if (Bot != null) return Bot.Think();
#endif
            CameraOrbit orbit = _camera.Orbit;
            (bool thump, bool dig) = _paw.Read(_input.PawHeld, _run.CanDig, Time.deltaTime);
            return new RunInput
            {
                Move = orbit.Right * _input.Move.x + orbit.Forward * _input.Move.y,
                ButtonHeld = _input.ButtonHeld,
                Thump = thump,
                Dig = dig
            };
        }

        private void LateUpdate()
        {
            FinishStep();
            transform.position = _run.Radish.Position;
            if (_run.Phase == RunPhase.Over)
            {
                // A finished run is finished: there is no going back to before the flop.
                if (_savedAt < 0f) return;
                Settle();
                KeepZoom();
                // The one that waits on this phone is another run.
                if (!IsShared) SavedRun.Delete();
            }
            else if (!IsShared && _run.Clock - _savedAt >= SaveEverySeconds)
            {
                _savedAt = _run.Clock;
                SavedRun.Write(_run);
            }
        }
    }
}
