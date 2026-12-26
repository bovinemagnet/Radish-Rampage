using System;
using System.Collections.Generic;
using RadishRampage.Rules;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>One bunny in a <see cref="Run"/>: everything that is hers alone, and what her buttons do.</summary>
    public sealed partial class RunPlayer
    {
        // Weapon slots use sources 0 to 3.
        private const int TwistSource = 4;
        private const int ThumpSource = 5;
        private const int ShoveSource = 6;
        internal const int DroppingSource = 7;

        private const ulong StrikeStream = 3;
        // Far from every other stream, and far enough apart for a stream each.
        private const ulong FriendStream = 6000;
        private const float LongestMotorStep = 1f / 60f;

        // Close enough for a vegetable to have trodden in it.
        private const float DroppingTouch = 0.85f;
        // How long before a ring arrives she hops: time enough to be clear of it.
        private const float HopSeconds = 0.12f;
        /// <summary>How far apart the places in <see cref="Tunnel"/> are.</summary>
        private const float TunnelStep = 0.8f;
        // Long enough to see her get clear first.
        private const float CaveInDelay = 0.4f;
        private const float CaveInReach = 1.8f;
        private const float CaveInStun = 1.6f;
        private const float SlideReach = 1.6f;
        private const float SlidePush = 11f;
        // Shuffling about in a space this size is still staying in one spot.
        private const float SpotRadius = 4f;

        private readonly Run _run;
        private readonly RunContent _content;
        private readonly WeaponRack _rack;
        private readonly ulong _cardSeed;
        private readonly List<float2> _droppings = new List<float2>();
        private readonly List<float2> _bursts = new List<float2>();
        private readonly Queue<int> _cardsToOpen = new Queue<int>();
        private readonly List<float2> _tunnel = new List<float2>();
        private readonly List<(RunInput input, float dt)> _asked = new List<(RunInput, float)>();
        private Assists _assists;
        private RabbitState _radish;
        private bool _wantsToMove;
        private float _safe;
        private float _stillFor;
        private float2 _spot;
        private float _inOneSpot;
        private float _loafed;
        private float _grazed;
        private float2 _facing = new float2(0f, 1f);
        private float _thumpCharge = 1f;
        private bool _thumpFalling;
        // Seconds since she began to dig in, and then since she went under.
        private float _digging;
        // One press, one tunnel: she must stop wanting to dig before she can again.
        private bool _dugAlready;
        private float _caveInLeft;
        private bool _shove;
        private bool _snoozed;
        private int _slideSerial;
        private float _slowed;
        private float _helped;
        // Cards are picked between steps, so what comes of them is told in the next one.
        private RunEvents _news;

        internal RunPlayer(Run run, RunContent content, int index, Assists assists, float2 place)
        {
            _run = run;
            _content = content;
            _assists = assists;
            Index = index;
            // Everybody has rolls of their own. The first bunny's are the ones that a run alone has always had.
            _cardSeed = index == 0 ? run.Seed : new SeededRandom(run.Seed, FriendStream).NextUInt() + (ulong)index;
            _rack = new WeaponRack(new SeededRandom(run.Seed, index == 0 ? StrikeStream : FriendStream + (ulong)index));
            _radish = RabbitMotor.Spawn(run.Map.Ground, place);
            Loadout.Take(ItemKind.Weapon, 0);
            Hearts = MaxHearts;
        }

        /// <summary>Which of the bunnies in the run she is, from 0.</summary>
        public int Index { get; }
        public Loadout Loadout { get; internal set; } = new Loadout();
        /// <summary>The cards that are open, or that were open last.</summary>
        public Offer[] Offers { get; private set; } = Array.Empty<Offer>();
        /// <summary>True while she still has a card to pick. With friends about, others may be done already.</summary>
        public bool IsChoosing => _run.Phase == RunPhase.Choosing && _cardsToOpen.Count > 0;
        public int Hearts { get; private set; }
        public int MaxHearts => _content.Tuning.Hearts + (int)math.round(CharmTotal(CharmStat.Hearts)) + (Has(Assists.ExtraHearts) ? _content.Tuning.AssistHearts : 0);
        /// <summary>How many she splatted herself.</summary>
        public int Defeats { get; internal set; }
        public RunEvents Events { get; private set; }

        /// <summary>Flopped, and waiting for a friend. Alone, that is the end of the run.</summary>
        public bool IsDown { get; private set; }
        /// <summary>Not playing any more. Nothing in the run minds her.</summary>
        public bool HasLeft { get; private set; }
        /// <summary>On her feet and in the garden.</summary>
        public bool IsUp => !IsDown && !HasLeft;
        /// <summary>How far a friend has got with helping her up, from 0 to 1.</summary>
        public float Helped => _helped;

        /// <summary>The help that is switched on. New hearts start empty, so switching is not a way to heal.</summary>
        public Assists Assists
        {
            get => _assists;
            set
            {
                _assists = value;
                Hearts = math.min(Hearts, MaxHearts);
            }
        }

        public ref readonly RabbitState Radish => ref _radish;

        /// <summary>Returns her own moves since the last call, for her body to act out.</summary>
        public RabbitEvents TakeRadishEvents()
        {
            RabbitEvents events = _radish.Events;
            _radish.Events = RabbitEvents.None;
            return events;
        }

        /// <summary>What this bunny is best at. It never touches the map or the cards.</summary>
        public BunnyAbility Ability { get; set; }

        /// <summary>The numbers for this bunny.</summary>
        public RunTuning Tuning => Ability.On(_content.Tuning);

        /// <summary>True while somebody has slowed down to look at her.</summary>
        public bool IsGazedAt
        {
            get
            {
                if (GazeWithin <= 0f) return false;
                Swarm swarm = _run.Swarm;
                for (int i = 0; i < swarm.Count; i++)
                    if (math.distancesq(swarm.Positions[i], _radish.Position.xz) < GazeWithin * GazeWithin) return true;
                return false;
            }
        }

        // Nobody can see a bunny in a tunnel.
        private float GazeWithin => IsUnder || Ability.GazeSlows <= 0f ? 0f : Ability.GazeWithin;

        public RabbitTuning RabbitTuning
        {
            get
            {
                RabbitTuning tuning = _content.Rabbit;
                Dials dials = _run.Dials;
                tuning.WalkSpeed *= dials.Share(Dial.RadishSpeed) * (1f - _slowed);
                tuning.BinkySpeed *= (1f + Ability.HigherBinky) * (1f + CharmTotal(CharmStat.Binky)) * math.sqrt(dials.Share(Dial.BinkyHeight));
                float soap = 1f + CharmTotal(CharmStat.Slide);
                tuning.SlideGravity *= soap;
                tuning.MaxSlideSpeed *= soap;
                tuning.SlideFriction /= soap;
                return tuning;
            }
        }

        public IReadOnlyList<Projectile> Projectiles => _rack.Projectiles;
        /// <summary>Where things she threw popped in the last step.</summary>
        public IReadOnlyList<float2> Pops => _rack.Pops;
        public float ThumpCharge => _thumpCharge;
        public bool IsSafe => _safe > 0f;
        /// <summary>True while her eyes are watering.</summary>
        public bool IsSlowed => _slowed > 0f;
        /// <summary>True in a tunnel, where nothing can reach her and she can reach nothing.</summary>
        public bool IsUnder { get; private set; }
        /// <summary>0 above ground, 1 in a tunnel, and in between while she digs in.</summary>
        public float DigDepth => IsUnder ? 1f : _digging / _content.Tuning.DigInSeconds;
        /// <summary>Where the last tunnel starts. Everyone looks for her here until she comes up.</summary>
        public float2 Hole { get; private set; }
        /// <summary>The way the last tunnel went, from the hole on.</summary>
        public IReadOnlyList<float2> Tunnel => _tunnel;
        public int TunnelsDug { get; internal set; }
        public int TunnelsLeft => _run.Tunnels.MostInARun < 0 ? int.MaxValue : math.max(0, _run.Tunnels.MostInARun - TunnelsDug);
        /// <summary>True when there is ground to dig here. The charge is another matter.</summary>
        public bool CanDig => _radish.Grounded && TunnelsLeft > 0 && LongestDig > 0f;
        /// <summary>
        /// How far weapons still shove the crowd, from 1 down to 0. The vegetables dig their heels in when she stays in
        /// one spot. Otherwise enough strong weapons keep all of them stunned, and she can stand there unhurt.
        /// </summary>
        public float ShoveLeft => Difficulty.PushLeft(_run.Clock, _run.Length) * (1f - math.saturate((_inOneSpot - _content.Tuning.HeelsDelay) / _content.Tuning.HeelsSeconds));
        // The Stampede tramples the ground harder and harder, so tunnels get shorter until there are none.
        private float LongestDig => _content.Tuning.DigSeconds * _run.Tunnels.LengthPercent / 100f * Difficulty.PushLeft(_run.Clock, _run.Length);
        public bool IsLoafing => _stillFor >= Tuning.LoafDelay;
        public bool IsGrazing => _stillFor >= _content.Tuning.GrazeDelay && _safe <= 0f;
        /// <summary>Where her droppings lie, oldest first.</summary>
        public IReadOnlyList<float2> Droppings => _droppings;
        /// <summary>Where droppings burst in the last step.</summary>
        public IReadOnlyList<float2> Bursts => _bursts;
        public int DroppingsMade { get; internal set; }
        public float DroppingDamage => _run.DamageFrom(SourceOf(DroppingSource));

        /// <summary>What the last chest held for her.</summary>
        public Find LastFind { get; private set; }
        /// <summary>True when the open cards came from a shrine and not a level.</summary>
        public bool ShrineCards => _cardsToOpen.Count > 0 && _cardsToOpen.Peek() >= LevelUps.FirstShrine;

        /// <summary>What a slot holds: a weapon, or the recipe that it has become part of.</summary>
        public WeaponData Weapon(int slot)
        {
            int id = Loadout.Weapons[slot].Id;
            (int weapon, int charm)[] recipes = _run.Recipes;
            for (int i = 0; i < recipes.Length; i++)
                if (recipes[i].weapon == id && Loadout.Combines(id, recipes[i].charm)) return _content.Recipes[i];
            return _content.Weapons[id];
        }

        /// <summary>What taking this would make, or null.</summary>
        public RecipeData RecipeFrom(in Offer offer)
        {
            if (offer.Treat != Treat.None) return null;
            for (int i = 0; i < _run.Recipes.Length; i++)
            {
                (int weapon, int charm) = _run.Recipes[i];
                bool finishes = offer.Kind == ItemKind.Weapon
                    ? offer.Id == weapon && offer.NextLevel == Loadout.MaxLevel && Loadout.LevelOf(ItemKind.Charm, charm) > 0
                    : offer.Id == charm && offer.NextLevel == 1 && Loadout.LevelOf(ItemKind.Weapon, weapon) == Loadout.MaxLevel;
                if (finishes) return _content.Recipes[i];
            }
            return null;
        }

        /// <summary>The last recipe that she made.</summary>
        public RecipeData LastRecipe { get; private set; }

        /// <summary>A held weapon's numbers, at its level and with every charm counted.</summary>
        public WeaponStats WeaponStats(int slot)
        {
            WeaponStats stats = Weapon(slot).AtLevel(Loadout.Weapons[slot].Level);
            float size = 1f + CharmTotal(CharmStat.Size);
            stats.Radius *= size;
            stats.Widening *= size;
            stats.Blast *= size;
            stats.Damage *= _run.Dials.Share(Dial.WeaponDamage);
            return stats;
        }

        /// <summary>True when a weapon threw, dropped or planted something in the last step.</summary>
        public bool HasFired(int weaponSlot) => (_rack.Fired & 1 << weaponSlot) != 0;

        /// <summary>How many more of everything goes out at once. It need not be a whole number.</summary>
        internal float ExtraThrown => CharmTotal(CharmStat.Extra);

        /// <summary>Total damage dealt by a weapon slot.</summary>
        public float DamageBy(int weaponSlot) => _run.DamageFrom(SourceOf(weaponSlot));

        /// <summary>The part of <see cref="DamageBy"/> that the boss took.</summary>
        public float BossDamageBy(int weaponSlot) => _run.BossDamageFrom(SourceOf(weaponSlot));

        /// <summary>Percentage points added to the chance of finding something to keep in a crate.</summary>
        public int ChestLuck => (int)math.round(CharmTotal(CharmStat.ChestLuck));

        internal float2 Place => _radish.Position.xz;

        /// <summary>Where everyone thinks she is.</summary>
        internal float3 LastSeen => IsUnder ? new float3(Hole.x, _run.Map.Ground.Height(Hole), Hole.y) : _radish.Position;

        internal float Air => _radish.Grounded ? 0f : _radish.Position.y - _run.Map.Ground.Height(_radish.Position.xz);

        internal HeightField Ground => _run.Map.Ground;

        internal bool Has(Assists assist) => (_assists & assist) != 0;

        internal float CharmTotal(CharmStat stat)
        {
            float total = 0f;
            foreach (HeldItem held in Loadout.Charms)
                if (_content.Charms[held.Id].Stat == stat) total += _content.Charms[held.Id].AmountPerLevel * held.Level;
            return total;
        }

        internal Mouth Mouth => new Mouth { Radish = _radish.Position, Reach = _content.Tuning.PickUpRadius * (1f + CharmTotal(CharmStat.PickUp)), IsShut = !IsUp };

        internal Prey Prey => new Prey
        {
            Position = LastSeen.xz, Air = Air, MeetAt = _run.Map.NearestReachable(LastSeen.xz), GazeWithin = GazeWithin, GazeSlows = Ability.GazeSlows, IsGone = !IsUp
        };

        private int SourceOf(int source) => Index * Swarm.Sources + source;

        /// <summary>What her player wants, and for how long. It counts in the next step, and there may be several.</summary>
        public void Ask(in RunInput input, float dt) => _asked.Add((input, dt));

        /// <summary>She asked for more than there is time for. It still counts as heard, or her own phone would try it for ever.</summary>
        internal void Ignore() => LastAsked++;

        internal void StartStep()
        {
            Events = _news;
            _news = RunEvents.None;
            _moves = RabbitEvents.None;
            _bursts.Clear();
        }

        /// <summary>Does what was asked. These are the parts that a player must feel at once.</summary>
        internal void Move()
        {
            foreach ((RunInput input, float dt) in _asked)
            {
                Act(IsUp ? input : default, dt);
                LastAsked++;
                if (_run.IsCopy) _untold.Enqueue((input, dt));
            }
            _asked.Clear();
        }

        private void Act(in RunInput input, float dt)
        {
            Dig(input.Dig, dt);
            Move(input, dt);
            Thump(input.Thump);
            _wantsToMove = math.lengthsq(input.Move) >= 1e-4f;
            if (math.lengthsq(_radish.Velocity.xz) > 0.1f) _facing = math.normalize(_radish.Velocity.xz);
        }

        /// <summary>Everything that goes on by itself.</summary>
        internal void CarryOn(float dt)
        {
            StayPut(dt);
            Loaf(dt);
            Graze(dt);
            BurstDroppings();
            if (_shove) Shove();
            BowlOver();
            _rack.Step(this, 1f + CharmTotal(CharmStat.FireRate), dt);
        }

        internal void Calm(float dt) => _safe -= dt;

        internal void CountHits() => _rack.CountHits(this);

        internal int NextSerial() => _run.NextSerial();

        internal int AddHit(HitCircle hit)
        {
            hit.FromWeapon = hit.Source < Loadout.SlotsPerKind;
            if (hit.FromWeapon) hit.Push *= ShoveLeft;
            hit.Source = SourceOf(hit.Source);
            return _run.AddHit(hit);
        }

        internal int HitsBy(int hitIndex) => _run.Swarm.HitCounts[hitIndex];

        internal bool TryFindTarget(float2 from, float range, out float2 target) => _run.TryFindTarget(from, range, out target);

        internal bool TryPickTarget(float range, ref SeededRandom random, out float2 target) => _run.TryPickTarget(_radish.Position.xz, range, ref random, out target);

        /// <summary>In at one place and up at another, for the price of a Thump.</summary>
        private void Dig(bool wanted, float dt)
        {
            if (IsUnder)
            {
                if (math.distance(_tunnel[^1], _radish.Position.xz) >= TunnelStep) _tunnel.Add(_radish.Position.xz);
                _digging += dt;
                if (!wanted || _digging >= LongestDig) PopUp();
                return;
            }
            CaveIn(dt);
            _dugAlready &= wanted;
            if (!wanted || _dugAlready || !CanDig || _thumpCharge < 1f)
            {
                _digging = 0f;
                return;
            }

            _digging += dt;
            if (_digging < _content.Tuning.DigInSeconds) return;
            IsUnder = true;
            _digging = 0f;
            _thumpCharge = 0f;
            Hole = _radish.Position.xz;
            TunnelsDug++;
            _tunnel.Clear();
            _tunnel.Add(Hole);
            _caveInLeft = 0f;
            Events |= RunEvents.Dug;
        }

        /// <summary>Out like a cork, and whoever is standing there goes flying.</summary>
        internal void PopUp()
        {
            IsUnder = false;
            _digging = 0f;
            _dugAlready = true;
            if (_run.Tunnels.After == TunnelEnd.CavesIn) _caveInLeft = CaveInDelay;
            _shove = true;
            RabbitMotor.Hop(ref _radish, RabbitTuning);
            Events |= RunEvents.PoppedUp;
        }

        /// <summary>Down goes the roof, and whoever came to look down the hole is stuck in the earth for a moment.</summary>
        private void CaveIn(float dt)
        {
            if (_caveInLeft <= 0f || (_caveInLeft -= dt) > 0f) return;
            Events |= RunEvents.CavedIn;
            int serial = NextSerial();
            for (int i = 0; i < _tunnel.Count; i += 2)
                AddHit(new HitCircle { Centre = _tunnel[i], Radius = CaveInReach, Stun = CaveInStun, Source = ShoveSource, Serial = serial });
        }

        private void Move(in RunInput input, float dt)
        {
            var motorInput = new RabbitInput { Move = input.Move, ButtonHeld = input.ButtonHeld };
            RabbitTuning tuning = RabbitTuning;
            if (IsUnder)
            {
                // Straight on when nobody steers, so holding the paw is enough to get away.
                motorInput = new RabbitInput { Move = math.normalizesafe(input.Move, _facing) };
                tuning.WalkSpeed = _content.Tuning.DigSpeed;
            }
            else if (_digging > 0f) motorInput.Move = float2.zero;
            RabbitEvents before = _radish.Events;
            _radish.Events = RabbitEvents.None;

            if (Has(Assists.AutoJump) && !IsUnder && _run.Boss != null && _run.Boss.RingArrivesWithin(HopSeconds, Index, _radish.Position.xz, _radish.Velocity.xz, _run.EnemyPace)) RabbitMotor.Hop(ref _radish, tuning);

            // At once, not little by little: otherwise she would be through a cloud before it had slowed her. A slide carries on.
            float speed = math.length(_radish.Velocity.xz);
            if (IsSlowed && _radish.Grounded && !_radish.Sliding && speed > tuning.WalkSpeed) _radish.Velocity.xz *= tuning.WalkSpeed / speed;

            HeightField ground = Ground;
            int steps = math.max(1, (int)math.ceil(dt / LongestMotorStep - 0.01f));
            for (int i = 0; i < steps; i++) RabbitMotor.Step(ref _radish, motorInput, tuning, ground, dt / steps);
            if (IsUnder) RabbitMotor.StayDown(ref _radish, ground);
            if (_radish.Grounded && _run.Map.TryFindWayOff(_radish.Position, out float2 off))
            {
                if (IsUnder) PopUp();
                RabbitMotor.Tumble(ref _radish, off - _radish.Position.xz);
            }

            if ((_radish.Events & RabbitEvents.Twist) != 0)
            {
                Events |= RunEvents.Twist;
                RunTuning rules = Tuning;
                AddHit(new HitCircle
                {
                    Centre = _radish.Position.xz, Radius = rules.TwistRadius, Damage = rules.TwistDamage, Push = rules.TwistPush,
                    Stun = 0.6f, Source = TwistSource, Serial = NextSerial()
                });
            }
            if ((_radish.Events & RabbitEvents.Binky) != 0) Events |= RunEvents.Binky;
            _moves |= _radish.Events;
            _radish.Events |= before;
        }

        private void Thump(bool pressed)
        {
            if (pressed && _thumpCharge >= 1f && !_thumpFalling)
            {
                _thumpFalling = true;
                RabbitMotor.Dive(ref _radish);
            }
            if (!_thumpFalling || !_radish.Grounded) return;

            _thumpFalling = false;
            _thumpCharge = 0f;
            Events |= RunEvents.Thump;
            RunTuning rules = Tuning;
            AddHit(new HitCircle
            {
                Centre = _radish.Position.xz, Radius = rules.ThumpRadius, Damage = rules.ThumpDamage * Difficulty.HealthScale(_run.Clock, _run.Length) * 0.5f,
                Push = 7f, Stun = rules.ThumpStun, Source = ThumpSource, Serial = NextSerial()
            });
        }

        private void StayPut(float dt)
        {
            _inOneSpot += dt;
            if (math.distance(_radish.Position.xz, _spot) <= SpotRadius) return;
            _spot = _radish.Position.xz;
            _inOneSpot = 0f;
        }

        private void Loaf(float dt)
        {
            bool still = IsUp && DigDepth <= 0f && _radish.Grounded && !_radish.Sliding && !_wantsToMove && math.lengthsq(_radish.Velocity.xz) < 0.05f;
            _stillFor = still ? _stillFor + dt : 0f;
            if (!IsLoafing || Hearts >= MaxHearts)
            {
                _loafed = 0f;
                return;
            }

            _loafed += dt;
            if (_loafed < Tuning.LoafSecondsPerHeart) return;
            _loafed = 0f;
            Heal(1);
        }

        /// <summary>Standing still, she chews some grass. What goes in must come out.</summary>
        private void Graze(float dt)
        {
            if (!IsGrazing)
            {
                _grazed = 0f;
                return;
            }

            RunTuning rules = _content.Tuning;
            _grazed += dt;
            if (_grazed < rules.GrazeSeconds) return;
            _grazed = 0f;

            // Fanned out behind her, so a long graze leaves a scattering and not a single pile.
            float angle = math.radians((DroppingsMade % 5 - 2) * 35f);
            float distance = 0.9f + DroppingsMade % 3 * 0.75f;
            math.sincos(angle, out float s, out float c);
            float2 behind = -new float2(_facing.x * c - _facing.y * s, _facing.x * s + _facing.y * c);
            if (_droppings.Count >= rules.MostDroppings) _droppings.RemoveAt(0);
            LeaveDropping(_radish.Position.xz + behind * distance);
            DroppingsMade++;
            Events |= RunEvents.Plop;
        }

        private void BurstDroppings()
        {
            RunTuning rules = _content.Tuning;
            for (int i = _droppings.Count - 1; i >= 0; i--)
            {
                float2 place = _droppings[i];
                if (!_run.IsTroddenIn(place, DroppingTouch)) continue;
                _droppings.RemoveAt(i);
                _bursts.Add(place);
                Events |= RunEvents.DroppingBurst;
                AddHit(new HitCircle
                {
                    Centre = place, Radius = rules.DroppingBlast, Damage = rules.DroppingDamage * math.sqrt(Difficulty.HealthScale(_run.Clock, _run.Length)),
                    Push = rules.DroppingPush, Stun = 0.4f, Source = DroppingSource, Serial = NextSerial()
                });
            }
        }

        internal void Heal(int hearts)
        {
            if (IsDown || hearts <= 0 || Hearts >= MaxHearts) return;
            Hearts = math.min(MaxHearts, Hearts + hearts);
            Events |= RunEvents.Healed;
        }

        internal void Hurt()
        {
            if (_safe > 0f || IsUnder || !IsUp) return;
            Hearts = math.max(0, Hearts - Difficulty.HeartsPerHit(_run.Clock, _run.Length));
            _safe = _content.Tuning.SafeSeconds;
            _stillFor = 0f;
            _shove = true;
            Events |= RunEvents.Hurt;
        }

        /// <summary>How watery her eyes are, from 0 to 1, until the next step.</summary>
        internal void Slow(float share)
        {
            if (share > 0f && !IsSlowed) Events |= RunEvents.Sniff;
            _slowed = share;
        }

        /// <summary>Clears a little room after a hit, so one mistake does not become five.</summary>
        private void Shove()
        {
            _shove = false;
            AddHit(new HitCircle { Centre = _radish.Position.xz, Radius = Run.ShoveReach, Push = 13f, Stun = 0.5f, Source = ShoveSource, Serial = NextSerial() });
        }

        /// <summary>With enough soap, sliding into the vegetables knocks them over like skittles.</summary>
        private void BowlOver()
        {
            if (!_radish.Sliding || CharmTotal(CharmStat.Slide) <= 0f)
            {
                _slideSerial = 0;
                return;
            }
            // One serial for the whole slide, so nobody is knocked over twice.
            if (_slideSerial == 0) _slideSerial = NextSerial();
            AddHit(new HitCircle { Centre = _radish.Position.xz, Radius = SlideReach, Push = SlidePush, Stun = 1f, Source = ShoveSource, Serial = _slideSerial });
        }

        /// <summary>Out of hearts, she flops, unless she had five more minutes in hand. That only works once.</summary>
        internal void FlopIfSpent()
        {
            if (Hearts > 0 || !IsUp) return;
            float hearts = CharmTotal(CharmStat.Snooze);
            if (_snoozed || hearts <= 0f)
            {
                IsDown = true;
                _helped = 0f;
                return;
            }
            _snoozed = true;
            GetUp(1 + (int)math.round(hearts));
        }

        /// <param name="share">How much of the way up a friend has helped her in this step. Below 0 when nobody is there.</param>
        internal void HelpUp(float share)
        {
            _helped = math.saturate(_helped + share);
            if (_helped >= 1f) GetUp((MaxHearts + 1) / 2);
        }

        private void GetUp(int hearts)
        {
            IsDown = false;
            _helped = 0f;
            Hearts = math.min(MaxHearts, hearts);
            _safe = _content.Tuning.SafeSeconds * 2f;
            _shove = true;
            Events |= RunEvents.Snooze;
        }

        /// <summary>She is not playing any more. Whatever she had out goes with her.</summary>
        internal void Leave()
        {
            HasLeft = true;
            _cardsToOpen.Clear();
            _droppings.Clear();
            _asked.Clear();
            _untold.Clear();
            _rack.Clear();
        }

        internal void StandStill() => _radish.Velocity = float3.zero;

        internal void Charge(float share) => _thumpCharge = math.min(1f, _thumpCharge + share);

        /// <param name="cards">A level, or a shrine from <see cref="LevelUps.FirstShrine"/> up.</param>
        internal void Earn(int cards)
        {
            if (!HasLeft) _cardsToOpen.Enqueue(cards);
        }

        internal bool HasCards => _cardsToOpen.Count > 0;

        /// <summary>The levels and shrines that she has yet to pick a card for.</summary>
        internal IReadOnlyCollection<int> Cards => _cardsToOpen;

        internal bool HasSnoozed => _snoozed;

        /// <summary>Puts her back where a saved run left her.</summary>
        internal void Restore(int hearts, float thumpCharge, bool snoozed, float2 place)
        {
            Hearts = hearts;
            _thumpCharge = thumpCharge;
            _snoozed = snoozed;
            _radish = RabbitMotor.Spawn(Ground, place);
            // A moment to find her feet.
            _safe = _content.Tuning.SafeSeconds;
        }

        internal void LeaveDropping(float2 place) => _droppings.Add(place);

        internal void OpenCards()
        {
            if (HasCards) Offers = LevelUps.Roll(_cardSeed, _cardsToOpen.Peek(), Loadout, _run.Open, _run.Recipes);
        }

        /// <summary>Takes one of the three cards, and opens the next ones if there are more.</summary>
        internal void Choose(int card)
        {
            Offer offer = Offers[card];
            if (offer.Treat != Treat.None) Enjoy(offer.Treat);
            else Take(offer);

            _cardsToOpen.Dequeue();
            _picked++;
            OpenCards();
        }

        private void Take(in Offer offer)
        {
            int before = MaxHearts;
            RecipeData made = RecipeFrom(offer);
            if (made != null)
            {
                LastRecipe = made;
                _news |= RunEvents.Combined;
            }
            Loadout.Take(offer.Kind, offer.Id);
            Heal(MaxHearts - before);
        }

        private void Enjoy(Treat treat)
        {
            switch (treat)
            {
                case Treat.Nibble:
                    Heal(1);
                    break;
                case Treat.BigSneeze:
                    _shove = true;
                    break;
                case Treat.FreshPaws:
                    _thumpCharge = 1f;
                    break;
            }
        }

        /// <summary>Looks in a chest. Everybody finds something of their own. True when it is crumbs, which are for the run to scatter.</summary>
        internal bool LookIn(int chest)
        {
            LastFind = Chests.Open(_cardSeed, chest, ChestLuck, Loadout, _run.Open, _run.Recipes);
            if (LastFind.Kind == FindKind.Item) Take(LastFind.Offer);
            if (LastFind.Kind == FindKind.Hearts) Heal(2);
            return LastFind.Kind == FindKind.Crumbs;
        }
    }
}
