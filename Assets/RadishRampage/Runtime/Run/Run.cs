using System;
using System.Collections.Generic;
using RadishRampage.Rules;
using Unity.Jobs;
using Unity.Mathematics;

namespace RadishRampage
{
    public enum RunPhase
    {
        Playing,
        /// <summary>A level-up card is open and nothing moves.</summary>
        Choosing,
        /// <summary>The boss is beaten: go home, or stay for the Stampede.</summary>
        Won,
        Over
    }

    public struct RunInput
    {
        /// <summary>Stick direction in world space, at most 1 long.</summary>
        public float2 Move;
        public bool ButtonHeld;
        public bool Thump;
        /// <summary>Be underground, for as long as this is true.</summary>
        public bool Dig;
    }

    /// <summary>Things that happened in a step, for the views to celebrate.</summary>
    [Flags]
    public enum RunEvents
    {
        None = 0,
        Hurt = 1,
        Thump = 2,
        Twist = 4,
        BossWoke = 8,
        BossBeaten = 16,
        Stampede = 32,
        Healed = 64,
        ChestOpened = 128,
        ShrineWoke = 256,
        /// <summary>Radish left a dropping behind.</summary>
        Plop = 512,
        DroppingBurst = 1024,
        /// <summary>Radish flopped, and got back up.</summary>
        Snooze = 2048,
        Binky = 4096,
        /// <summary>A weapon and a charm made something new: see <see cref="Run.LastRecipe"/>.</summary>
        Combined = 8192,
        /// <summary>Radish went underground.</summary>
        Dug = 16384,
        PoppedUp = 32768,
        /// <summary>The roof of <see cref="Run.Tunnel"/> fell in.</summary>
        CavedIn = 65536,
        /// <summary>Radish ran into something that makes her eyes water.</summary>
        Sniff = 131072,
        /// <summary>Something thrown landed near Radish.</summary>
        Splat = 262144,
        /// <summary>A shield stopped something.</summary>
        Clang = 524288
    }

    public struct Splat
    {
        public float2 Position;
        /// <summary>Which enemy, or -1 for the boss.</summary>
        public int Kind;
    }

    /// <summary>
    /// One whole run with no scene attached, so a test can play eight minutes in a few seconds.
    /// Each step is <see cref="Begin"/>, which leaves the crowd moving on worker threads, then
    /// <see cref="Finish"/>, which gathers the results.
    /// </summary>
    public sealed partial class Run : IDisposable
    {
        public const int BossSplat = -1;
        public const float FullLength = 480f;
        public const float QuickHopLength = 240f;

        // Weapon slots use sources 0 to 3.
        private const int TwistSource = 4;
        private const int ThumpSource = 5;
        private const int ShoveSource = 6;
        private const int DroppingSource = 7;

        private const ulong SpawnStream = 2;
        private const ulong StrikeStream = 3;
        private const ulong BossStream = 4;
        private const float LongestMotorStep = 1f / 60f;
        private const float SpawnNear = 20f;
        private const float SpawnFar = 32f;
        private const float LostDistance = 45f;
        private const float GateReach = 3f;

        // Close enough for a vegetable to have trodden in it.
        private const float DroppingTouch = 0.85f;
        private const float ChestReach = 2f;
        // How long before a ring arrives she hops: time enough to be clear of it.
        private const float HopSeconds = 0.12f;
        /// <summary>How far she clears after a hit, and when she pops out of the ground.</summary>
        public const float ShoveReach = 4f;
        /// <summary>How far apart the places in <see cref="Tunnel"/> are.</summary>
        private const float TunnelStep = 0.8f;
        // Long enough to see her get clear first.
        private const float CaveInDelay = 0.4f;
        private const float CaveInReach = 1.8f;
        private const float CaveInStun = 1.6f;
        private const float SlideReach = 1.6f;
        private const float SlidePush = 11f;
        private const float SplitSpeed = 7f;
        private const float SplitStun = 0.45f;
        private const int ShrineCrowd = 14;
        private const float ShrineCrowdDistance = 11f;
        private const float ShrineCrowdHealth = 2f;
        // Shuffling about in a space this size is still staying in one spot.
        private const float SpotRadius = 4f;

        private readonly RunContent _content;
        private Assists _assists;
        private readonly HeightField _ground;
        private readonly ulong _seed;
        private readonly Swarm _swarm;
        private readonly WeaponRack _rack;
        private readonly CrumbField _crumbs = new CrumbField();
        private Experience _experience = new Experience();
        private readonly List<Splat> _splats = new List<Splat>();
        private readonly List<float2> _droppings = new List<float2>();
        private readonly List<float2> _bursts = new List<float2>();
        private readonly float[] _bossDamage = new float[Swarm.Sources];
        private SeededRandom _spawns;
        private RabbitState _radish;
        private JobHandle _step;
        private bool _running;
        private float _dt;
        private int _serial;
        private readonly Queue<int> _cardsToOpen = new Queue<int>();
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
        private readonly List<float2> _tunnel = new List<float2>();
        private float _caveInLeft;
        private bool _shove;
        private bool _snoozed;
        private int _slideSerial;
        private float _spareCrumbs;
        private readonly bool[] _chestsOpened;
        private readonly float[] _shrineCharge;
        private readonly (int weapon, int charm)[] _recipes;
        // Cards are picked between steps, so what comes of them is told in the next one.
        private RunEvents _news;
        // The vegetables of this map, as places in the run content's list.
        private readonly int[] _growsHere;
        // What each vegetable splits into, or -1.
        private readonly int[] _halves;
        private float _spawnDebt;
        private int _nextToCheck;

        /// <param name="open">What may be offered. The whole free game, when nothing is given.</param>
        /// <param name="map">Where to play. The map that everybody has, when nothing is given.</param>
        public Run(RunContent content, ulong seed, float length, Assists assists = Assists.None, ItemSet? open = null, MapData map = null)
        {
            _content = content;
            _assists = assists;
            Tunnels = content.Tuning.Tunnels;
            Open = open ?? Burrow.FreeItems(content);
            MapKind = map != null ? map : content.Map;
            _growsHere = Array.ConvertAll(MapKind.Enemies, KindOf);
            _halves = Array.ConvertAll(content.Enemies, enemy => enemy.SplitsInto == null ? -1 : KindOf(enemy.SplitsInto));
            LearnWhatTheyLeave();
            BossData[] bosses = Array.FindAll(MapKind.Bosses, boss => Open.FullGame || !boss.FullGame);
            BossKind = bosses[new SeededRandom(seed, BossStream).NextInt(bosses.Length)];
            Map = new GardenMap(MapKind.Lay(seed));
            _ground = Map.Ground;
            _chestsOpened = new bool[Map.Chests.Length];
            _shrineCharge = new float[Map.Shrines.Length];
            _seed = seed;
            Length = length;
            _spawns = new SeededRandom(seed, SpawnStream);
            _radish = RabbitMotor.Spawn(_ground, Map.Start);

            var kinds = new EnemyStats[content.Enemies.Length];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = content.Enemies[i].Stats;
            _swarm = new Swarm(_ground, SwarmTuning.Default, kinds, Difficulty.MostEnemies);
            _swarm.Aim(Map.Start);
            _rack = new WeaponRack(new SeededRandom(seed, StrikeStream));
            _recipes = Array.ConvertAll(content.Recipes, recipe => (Array.IndexOf(content.Weapons, recipe.From), Array.IndexOf(content.Charms, recipe.With)));
            Loadout.Take(ItemKind.Weapon, 0);
            Hearts = MaxHearts;
        }

        public ulong Seed => _seed;
        /// <summary>What may be offered in this run.</summary>
        public ItemSet Open { get; private set; }
        /// <summary>What this run has earned so far.</summary>
        public int Clover => Earnings.Clover(Clock, BossBeaten);
        public float Length { get; }
        public float Clock { get; private set; }
        public RunPhase Phase { get; private set; } = RunPhase.Playing;
        public Loadout Loadout { get; private set; } = new Loadout();
        public Offer[] Offers { get; private set; } = Array.Empty<Offer>();
        public int Hearts { get; private set; }
        public int MaxHearts => _content.Tuning.Hearts + (int)math.round(CharmTotal(CharmStat.Hearts)) + (Has(Assists.ExtraHearts) ? _content.Tuning.AssistHearts : 0);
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
        public int Defeats { get; private set; }
        /// <summary>Who is behind the gate. The seed decides.</summary>
        public BossData BossKind { get; private set; }

        /// <summary>Which map this is.</summary>
        public MapData MapKind { get; }
        /// <summary>Whoever was behind the gate, once it is open.</summary>
        public Boss Boss { get; private set; }
        public bool BossBeaten { get; private set; }
        /// <summary>Where everything is. Disposed with the run.</summary>
        public GardenMap Map { get; }
        /// <summary>Where the boss gate stands until it is opened.</summary>
        public float2 Gate => Map.Gate;
        public bool GateOpen => Boss != null;
        public RunEvents Events { get; private set; }

        public ref readonly RabbitState Radish => ref _radish;

        /// <summary>Returns Radish's own moves since the last call, for her body to act out.</summary>
        public RabbitEvents TakeRadishEvents()
        {
            RabbitEvents events = _radish.Events;
            _radish.Events = RabbitEvents.None;
            return events;
        }

        /// <summary>What the family has turned up or down. A change counts at once.</summary>
        public Dials Dials { get; set; } = new Dials();

        /// <summary>What the bunny who is playing is best at. It never touches the map or the cards.</summary>
        public BunnyAbility Ability { get; set; }

        /// <summary>The numbers for the bunny who is playing.</summary>
        public RunTuning Tuning => Ability.On(_content.Tuning);

        /// <summary>True while somebody has slowed down to look at the bunny.</summary>
        public bool IsGazedAt
        {
            get
            {
                if (GazeWithin <= 0f) return false;
                for (int i = 0; i < _swarm.Count; i++)
                    if (math.distancesq(_swarm.Positions[i], _radish.Position.xz) < GazeWithin * GazeWithin) return true;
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
                tuning.WalkSpeed *= Dials.Share(Dial.RadishSpeed) * (1f - _slowed);
                tuning.BinkySpeed *= (1f + Ability.HigherBinky) * (1f + CharmTotal(CharmStat.Binky)) * math.sqrt(Dials.Share(Dial.BinkyHeight));
                float soap = 1f + CharmTotal(CharmStat.Slide);
                tuning.SlideGravity *= soap;
                tuning.MaxSlideSpeed *= soap;
                tuning.SlideFriction /= soap;
                return tuning;
            }
        }

        public Experience Experience => _experience;
        public Swarm Swarm => _swarm;
        public IReadOnlyList<Projectile> Projectiles => _rack.Projectiles;
        /// <summary>Where thrown things popped in the last step.</summary>
        public IReadOnlyList<float2> Pops => _rack.Pops;
        public IReadOnlyList<Crumb> Crumbs => _crumbs.Crumbs;
        public IReadOnlyList<Splat> Splats => _splats;
        public float ThumpCharge => _thumpCharge;
        public bool IsSafe => _safe > 0f;
        /// <summary>True in a tunnel, where nothing can reach Radish and she can reach nothing.</summary>
        public bool IsUnder { get; private set; }
        /// <summary>0 above ground, 1 in a tunnel, and in between while she digs in.</summary>
        public float DigDepth => IsUnder ? 1f : _digging / _content.Tuning.DigInSeconds;
        /// <summary>Where the last tunnel starts. Everyone looks for her here until she comes up.</summary>
        public float2 Hole { get; private set; }
        /// <summary>The way the last tunnel went, from the hole on.</summary>
        public IReadOnlyList<float2> Tunnel => _tunnel;
        /// <summary>As the content says, until a player asks for something else. A change counts at once.</summary>
        public TunnelRules Tunnels { get; set; }
        public int TunnelsDug { get; private set; }
        public int TunnelsLeft => Tunnels.MostInARun < 0 ? int.MaxValue : math.max(0, Tunnels.MostInARun - TunnelsDug);
        /// <summary>True when there is ground to dig here. The charge is another matter.</summary>
        public bool CanDig => _radish.Grounded && TunnelsLeft > 0 && LongestDig > 0f;
        /// <summary>
        /// How far weapons still shove the crowd, from 1 down to 0. The vegetables dig their heels in when she stays in
        /// one spot. Otherwise enough strong weapons keep all of them stunned, and she can stand there unhurt.
        /// </summary>
        public float ShoveLeft => Difficulty.PushLeft(Clock, Length) * (1f - math.saturate((_inOneSpot - _content.Tuning.HeelsDelay) / _content.Tuning.HeelsSeconds));
        // The Stampede tramples the ground harder and harder, so tunnels get shorter until there are none.
        private float LongestDig => _content.Tuning.DigSeconds * Tunnels.LengthPercent / 100f * Difficulty.PushLeft(Clock, Length);
        public bool IsLoafing => _stillFor >= Tuning.LoafDelay;
        public bool IsGrazing => _stillFor >= _content.Tuning.GrazeDelay && _safe <= 0f;
        /// <summary>Where Radish's droppings lie, oldest first.</summary>
        public IReadOnlyList<float2> Droppings => _droppings;
        /// <summary>Where droppings burst in the last step.</summary>
        public IReadOnlyList<float2> Bursts => _bursts;
        public int DroppingsMade { get; private set; }
        public float DroppingDamage => _swarm.DamageBySource[DroppingSource] + _bossDamage[DroppingSource];
        public bool IsStampede => Difficulty.IsStampede(Clock, Length);

        public bool IsChestOpen(int chest) => _chestsOpened[chest];
        /// <summary>How awake a shrine is, from 0 to 1. At 1 it is used up.</summary>
        public float ShrineCharge(int shrine) => _shrineCharge[shrine];
        /// <summary>What the last chest held.</summary>
        public Find LastFind { get; private set; }
        /// <summary>True when the open cards came from a shrine and not a level.</summary>
        public bool ShrineCards => _cardsToOpen.Count > 0 && _cardsToOpen.Peek() >= LevelUps.FirstShrine;

        /// <summary>What a slot holds: a weapon, or the recipe that it has become part of.</summary>
        public WeaponData Weapon(int slot)
        {
            int id = Loadout.Weapons[slot].Id;
            for (int i = 0; i < _recipes.Length; i++)
                if (_recipes[i].weapon == id && Loadout.Combines(id, _recipes[i].charm)) return _content.Recipes[i];
            return _content.Weapons[id];
        }

        /// <summary>What taking this would make, or null.</summary>
        public RecipeData RecipeFrom(in Offer offer)
        {
            if (offer.Treat != Treat.None) return null;
            for (int i = 0; i < _recipes.Length; i++)
            {
                (int weapon, int charm) = _recipes[i];
                bool finishes = offer.Kind == ItemKind.Weapon
                    ? offer.Id == weapon && offer.NextLevel == Loadout.MaxLevel && Loadout.LevelOf(ItemKind.Charm, charm) > 0
                    : offer.Id == charm && offer.NextLevel == 1 && Loadout.LevelOf(ItemKind.Weapon, weapon) == Loadout.MaxLevel;
                if (finishes) return _content.Recipes[i];
            }
            return null;
        }

        /// <summary>The last recipe that was made.</summary>
        public RecipeData LastRecipe { get; private set; }

        /// <summary>A held weapon's numbers, at its level and with every charm counted.</summary>
        public WeaponStats WeaponStats(int slot)
        {
            WeaponStats stats = Weapon(slot).AtLevel(Loadout.Weapons[slot].Level);
            float size = 1f + CharmTotal(CharmStat.Size);
            stats.Radius *= size;
            stats.Widening *= size;
            stats.Blast *= size;
            stats.Damage *= Dials.Share(Dial.WeaponDamage);
            return stats;
        }

        /// <summary>True when a weapon threw, dropped or planted something in the last step.</summary>
        public bool HasFired(int weaponSlot) => (_rack.Fired & 1 << weaponSlot) != 0;

        /// <summary>How many more of everything goes out at once. It need not be a whole number.</summary>
        internal float ExtraThrown => CharmTotal(CharmStat.Extra);

        /// <summary>Total damage dealt by a weapon slot.</summary>
        public float DamageBy(int weaponSlot) => _swarm.DamageBySource[weaponSlot] + _bossDamage[weaponSlot];

        /// <summary>The part of <see cref="DamageBy"/> that the boss took.</summary>
        public float BossDamageBy(int weaponSlot) => _bossDamage[weaponSlot];

        public void Step(in RunInput input, float dt)
        {
            Begin(input, dt);
            Finish();
        }

        public void Begin(in RunInput input, float dt)
        {
            if (Phase != RunPhase.Playing) return;
            _running = true;
            _dt = dt;
            Events = _news;
            _news = RunEvents.None;
            _splats.Clear();
            _bursts.Clear();
            _swarm.Hits.Clear();

            bool wasStampede = IsStampede;
            Clock += dt;
            if (IsStampede && !wasStampede) Events |= RunEvents.Stampede;

            Dig(input.Dig, dt);
            MoveRadish(input, dt);
            Thump(input.Thump, dt);
            StayPut(dt);
            Loaf(input, dt);
            Graze(dt);
            BurstDroppings();
            if (_shove) Shove();
            BowlOver();
            _rack.Step(this, 1f + CharmTotal(CharmStat.FireRate), dt);

            _step = _swarm.Schedule(_ground, LastSeen, RadishAir, Difficulty.SpeedScale(Clock, Length) * Dials.Share(Dial.VegetableSpeed), dt * EnemyPace, Map.NearestReachable(LastSeen.xz), GazeWithin, Ability.GazeSlows);
            JobHandle.ScheduleBatchedJobs();
        }

        public void Finish()
        {
            if (!_running) return;
            _running = false;
            _step.Complete();
            _safe -= _dt;

            StepBoss();
            _rack.CountHits(this);
            if (_swarm.TouchesRadish) Hurt();
            if (_swarm.Clanged) Events |= RunEvents.Clang;
            StepPatches();
            CollectDefeats();
            Eat();
            OpenChests();
            WakeShrines();
            OpenGate();
            Spawn();
            Recycle();

            // The worst news wins: a flop on the same frame as a level-up is still a flop.
            if (Hearts <= 0) Snooze();
            if (Hearts <= 0) End();
            else if ((Events & RunEvents.BossBeaten) != 0) Phase = RunPhase.Won;
            else if (_cardsToOpen.Count > 0) OpenCards();
        }

        /// <summary>Takes one of the three cards, then opens the next level's cards or carries on.</summary>
        public void Choose(int card)
        {
            if (Phase != RunPhase.Choosing) throw new InvalidOperationException("No cards are open");

            Offer offer = Offers[card];
            if (offer.Treat != Treat.None) Enjoy(offer.Treat);
            else Take(offer);

            _cardsToOpen.Dequeue();
            if (_cardsToOpen.Count > 0) OpenCards();
            else Phase = RunPhase.Playing;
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

        /// <summary>After the boss: carry on towards the Stampede.</summary>
        public void StayForStampede()
        {
            if (Phase == RunPhase.Won) Phase = RunPhase.Playing;
        }

        public void GoHome() => End();

        public void Dispose()
        {
            _step.Complete();
            _swarm.Dispose();
            Map.Dispose();
        }

        private void End()
        {
            Phase = RunPhase.Over;
            _radish.Velocity = float3.zero;
        }

        internal int NextSerial() => ++_serial;

        internal int AddHit(HitCircle hit)
        {
            hit.FromWeapon = hit.Source < Loadout.SlotsPerKind;
            if (hit.FromWeapon) hit.Push *= ShoveLeft;
            _swarm.Hits.Add(hit);
            return _swarm.Hits.Length - 1;
        }

        internal int HitsBy(int hitIndex) => _swarm.HitCounts[hitIndex];

        /// <summary>The nearest enemy or boss within range.</summary>
        internal bool TryFindTarget(float2 from, float range, out float2 target)
        {
            float best = range * range;
            target = default;
            bool found = false;
            for (int i = 0; i < _swarm.Count; i++)
            {
                float distance = math.distancesq(_swarm.Positions[i], from);
                if (distance >= best) continue;
                best = distance;
                target = _swarm.Positions[i];
                found = true;
            }

            if (!BossIsUp) return found;
            float toBoss = math.max(0f, math.distance(Boss.Position, from) - Boss.Radius);
            if (toBoss * toBoss >= best) return found;
            target = Boss.Position;
            return true;
        }

        /// <summary>Any enemy within range of Radish, or the boss. He is as likely as each of the others.</summary>
        internal bool TryPickTarget(float range, ref SeededRandom random, out float2 target)
        {
            target = default;
            int count = _swarm.Count + (BossIsUp ? 1 : 0);
            if (count == 0) return false;
            int first = random.NextInt(count);
            for (int i = 0; i < count; i++)
            {
                int index = (first + i) % count;
                target = index < _swarm.Count ? _swarm.Positions[index] : Boss.Position;
                if (math.distancesq(target, _radish.Position.xz) < range * range) return true;
            }
            return false;
        }

        /// <summary>There to be aimed at.</summary>
        private bool BossIsUp => Boss != null && Boss.Mood != BossMood.Defeated && !Boss.IsUnder;

        /// <summary>Percentage points added to the chance of finding something to keep in a crate.</summary>
        public int ChestLuck => (int)math.round(CharmTotal(CharmStat.ChestLuck));

        private bool Has(Assists assist) => (_assists & assist) != 0;

        private float EnemyPace => Has(Assists.SlowerEnemies) ? _content.Tuning.AssistEnemyPace : 1f;

        private float RadishAir => _radish.Grounded ? 0f : _radish.Position.y - _ground.Height(_radish.Position.xz);

        private float CharmTotal(CharmStat stat)
        {
            float total = 0f;
            foreach (HeldItem held in Loadout.Charms)
                if (_content.Charms[held.Id].Stat == stat) total += _content.Charms[held.Id].AmountPerLevel * held.Level;
            return total;
        }

        /// <summary>Where everyone thinks Radish is.</summary>
        private float3 LastSeen => IsUnder ? new float3(Hole.x, _ground.Height(Hole), Hole.y) : _radish.Position;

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
        private void PopUp()
        {
            IsUnder = false;
            _digging = 0f;
            _dugAlready = true;
            if (Tunnels.After == TunnelEnd.CavesIn) _caveInLeft = CaveInDelay;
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

        private void MoveRadish(in RunInput input, float dt)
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
            RabbitEvents before = _radish.Events & (RabbitEvents.Twist | RabbitEvents.Binky);
            _radish.Events &= ~before;

            if (Has(Assists.AutoJump) && !IsUnder && Boss != null && Boss.RingArrivesWithin(HopSeconds, _radish.Position.xz, _radish.Velocity.xz, EnemyPace)) RabbitMotor.Hop(ref _radish, tuning);

            // At once, not little by little: otherwise she would be through a cloud before it had slowed her. A slide carries on.
            float speed = math.length(_radish.Velocity.xz);
            if (IsSlowed && _radish.Grounded && !_radish.Sliding && speed > tuning.WalkSpeed) _radish.Velocity.xz *= tuning.WalkSpeed / speed;

            int steps = math.max(1, (int)math.ceil(dt / LongestMotorStep - 0.01f));
            for (int i = 0; i < steps; i++) RabbitMotor.Step(ref _radish, motorInput, tuning, _ground, dt / steps);
            if (IsUnder) RabbitMotor.StayDown(ref _radish, _ground);
            if (_radish.Grounded && Map.TryFindWayOff(_radish.Position, out float2 off))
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
            _radish.Events |= before;
        }

        private void Thump(bool pressed, float dt)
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
                Centre = _radish.Position.xz, Radius = rules.ThumpRadius, Damage = rules.ThumpDamage * Difficulty.HealthScale(Clock, Length) * 0.5f,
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

        private void Loaf(in RunInput input, float dt)
        {
            bool still = DigDepth <= 0f && _radish.Grounded && !_radish.Sliding && math.lengthsq(input.Move) < 1e-4f && math.lengthsq(_radish.Velocity.xz) < 0.05f;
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
            if (math.lengthsq(_radish.Velocity.xz) > 0.1f) _facing = math.normalize(_radish.Velocity.xz);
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
            _droppings.Add(_radish.Position.xz + behind * distance);
            DroppingsMade++;
            Events |= RunEvents.Plop;
        }

        private void BurstDroppings()
        {
            RunTuning rules = _content.Tuning;
            for (int i = _droppings.Count - 1; i >= 0; i--)
            {
                float2 place = _droppings[i];
                if (!IsTroddenIn(place)) continue;
                _droppings.RemoveAt(i);
                _bursts.Add(place);
                Events |= RunEvents.DroppingBurst;
                AddHit(new HitCircle
                {
                    Centre = place, Radius = rules.DroppingBlast, Damage = rules.DroppingDamage * math.sqrt(Difficulty.HealthScale(Clock, Length)),
                    Push = rules.DroppingPush, Stun = 0.4f, Source = DroppingSource, Serial = NextSerial()
                });
            }
        }

        private bool IsTroddenIn(float2 place)
        {
            for (int i = 0; i < _swarm.Count; i++)
                if (math.distancesq(_swarm.Positions[i], place) < DroppingTouch * DroppingTouch) return true;
            return BossIsUp && Boss.Air < 1f && math.distance(Boss.Position, place) < Boss.Radius + DroppingTouch;
        }

        private void Heal(int hearts)
        {
            if (hearts <= 0 || Hearts >= MaxHearts) return;
            Hearts = math.min(MaxHearts, Hearts + hearts);
            Events |= RunEvents.Healed;
        }

        private void Hurt()
        {
            if (_safe > 0f || IsUnder) return;
            Hearts = math.max(0, Hearts - Difficulty.HeartsPerHit(Clock, Length));
            _safe = _content.Tuning.SafeSeconds;
            _stillFor = 0f;
            _shove = true;
            Events |= RunEvents.Hurt;
        }

        /// <summary>Clears a little room after a hit, so one mistake does not become five.</summary>
        private void Shove()
        {
            _shove = false;
            AddHit(new HitCircle { Centre = _radish.Position.xz, Radius = ShoveReach, Push = 13f, Stun = 0.5f, Source = ShoveSource, Serial = NextSerial() });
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

        /// <summary>Five more minutes. It only works once.</summary>
        private void Snooze()
        {
            float hearts = CharmTotal(CharmStat.Snooze);
            if (_snoozed || hearts <= 0f) return;
            _snoozed = true;
            Hearts = math.min(MaxHearts, 1 + (int)math.round(hearts));
            _safe = _content.Tuning.SafeSeconds * 2f;
            _shove = true;
            Events |= RunEvents.Snooze;
        }

        private void StepBoss()
        {
            if (Boss == null || BossBeaten) return;
            Boss.TakeHits(_swarm.Hits.AsArray(), _swarm.HitCounts.AsArray(), _bossDamage);
            if (Boss.Mood == BossMood.Defeated)
            {
                BossBeaten = true;
                Events |= RunEvents.BossBeaten;
                // Only vegetables turn into salad. Anyone else has had enough, and lies down.
                if (BossKind.Nap == null)
                {
                    Defeats++;
                    _splats.Add(new Splat { Position = Boss.Position, Kind = BossSplat });
                }
                ScatterCrumbs(Boss.Position, 10, BossKind.Stats.Crumbs / 10);
                _crumbs.PullAll();
                return;
            }
            // Everybody else looks for her at the hole, but somebody who digs can hear where she really is.
            bool dug = Boss.IsUnder;
            if (!Boss.Step(_ground, dug ? _radish.Position.xz : LastSeen.xz, RadishAir, Difficulty.SpeedScale(Clock, Length), _dt * EnemyPace)) return;
            // Coming up under her tunnel sends her up too.
            if (dug && IsUnder) PopUp();
            Hurt();
        }

        private void CollectDefeats()
        {
            // What a Thump splats must not charge the next one, or in a big enough crowd she could Thump for ever.
            // Nor does anything splatted while she is under, or she could stay there.
            float charge = (Events & RunEvents.Thump) != 0 || IsUnder ? 0f : 1f / Tuning.ThumpDefeats;
            foreach (Defeat defeat in _swarm.Defeated)
            {
                Defeats++;
                _thumpCharge = math.min(1f, _thumpCharge + charge);
                _splats.Add(new Splat { Position = defeat.Position, Kind = defeat.Kind });
                _crumbs.Drop(_ground, defeat.Position, _content.Enemies[defeat.Kind].Stats.Crumbs);
                if (_leaves[defeat.Kind].Radius > 0f && _leaves[defeat.Kind].Every <= 0f) Leave(defeat.Kind, defeat.Position, defeat.Position);
            }
            _swarm.RemoveDefeated();
            foreach (Splat splat in _splats)
                if (splat.Kind != BossSplat && _halves[splat.Kind] >= 0) Split(splat);
        }

        /// <summary>The halves spring out to either side of Radish, too dizzy to hurt her for a moment.</summary>
        private void Split(in Splat splat)
        {
            float2 away = math.normalizesafe(splat.Position - _radish.Position.xz, new float2(0f, 1f));
            var aside = new float2(-away.y, away.x);
            for (int side = -1; side <= 1; side += 2)
                if (_swarm.Count < Difficulty.MostEnemies)
                    _swarm.Add(_halves[splat.Kind], splat.Position, VegetableHealth, (aside * side + away * 0.4f) * SplitSpeed, SplitStun);
        }

        private void Eat()
        {
            // Part of a crumb is kept for the next one.
            _spareCrumbs += _crumbs.Step(_radish.Position, _content.Tuning.PickUpRadius * (1f + CharmTotal(CharmStat.PickUp)), _dt) * Dials.Share(Dial.Crumbs);
            int whole = (int)_spareCrumbs;
            _spareCrumbs -= whole;
            int levels = _experience.Add(whole);
            if (levels == 0) return;
            for (int level = _experience.Level - levels + 1; level <= _experience.Level; level++) _cardsToOpen.Enqueue(level);
            // Not for a Radish who has just flopped: that hit already landed.
            if (Hearts > 0) Heal(levels * _content.Tuning.HeartsPerLevel);
        }

        private void OpenCards()
        {
            Offers = LevelUps.Roll(_seed, _cardsToOpen.Peek(), Loadout, Open, _recipes);
            Phase = RunPhase.Choosing;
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

        private void OpenChests()
        {
            for (int i = 0; i < _chestsOpened.Length; i++)
            {
                if (_chestsOpened[i] || math.distance(_radish.Position.xz, Map.Chests[i]) > ChestReach) continue;
                _chestsOpened[i] = true;
                Events |= RunEvents.ChestOpened;
                LastFind = Chests.Open(_seed, i, ChestLuck, Loadout, Open, _recipes);
                switch (LastFind.Kind)
                {
                    case FindKind.Item:
                        Take(LastFind.Offer);
                        break;
                    case FindKind.Crumbs:
                        ScatterCrumbs(Map.Chests[i], 8, math.max(1, _experience.Needed / 10));
                        break;
                    case FindKind.Hearts:
                        Heal(2);
                        break;
                }
            }
        }

        /// <summary>A shrine asks for a moment of standing still, then sends a crowd and gives a card.</summary>
        private void WakeShrines()
        {
            RunTuning rules = _content.Tuning;
            for (int i = 0; i < _shrineCharge.Length; i++)
            {
                if (_shrineCharge[i] >= 1f) continue;
                bool inside = math.distance(_radish.Position.xz, Map.Shrines[i]) <= rules.ShrineRadius;
                _shrineCharge[i] = math.clamp(_shrineCharge[i] + (inside ? _dt : -_dt) / rules.ShrineSeconds, 0f, 1f);
                if (_shrineCharge[i] < 1f) continue;

                Events |= RunEvents.ShrineWoke;
                _cardsToOpen.Enqueue(LevelUps.FirstShrine + i);
                for (int enemy = 0; enemy < ShrineCrowd && _swarm.Count < Difficulty.MostEnemies; enemy++)
                {
                    math.sincos(enemy * math.PI2 / ShrineCrowd, out float s, out float c);
                    float2 place = _radish.Position.xz + new float2(c, s) * ShrineCrowdDistance;
                    if (_swarm.CanStandAt(place)) _swarm.Add(PickKind(), place, ShrineCrowdHealth * VegetableHealth);
                }
            }
        }

        private void ScatterCrumbs(float2 centre, int count, int worth)
        {
            for (int i = 0; i < count; i++)
            {
                math.sincos(i * math.PI2 / count, out float s, out float c);
                _crumbs.Drop(_ground, centre + new float2(c, s) * 1.5f, worth);
            }
        }

        private void OpenGate()
        {
            if (GateOpen || math.distance(_radish.Position.xz, Gate) > GateReach) return;
            float2 place = Gate + math.normalizesafe(Gate - _radish.Position.xz, new float2(0f, 1f)) * 4f;
            // It grows with the clock, but not as fast as the crowd: waiting is still a fair choice.
            float health = BossKind.Stats.Health * Dials.Share(Dial.BossHealth) * math.sqrt(Difficulty.HealthScale(math.min(Clock, Length), Length));
            Boss = new Boss(BossKind.Stats, place, health, health);
            Events |= RunEvents.BossWoke;
        }

        private void Spawn()
        {
            int wanted = math.min(Difficulty.MostEnemies, (int)(Difficulty.CrowdWanted(Clock, Length) * (1f + CharmTotal(CharmStat.Crowd)) * Dials.Share(Dial.HowMany)));
            _spawnDebt = math.min(_spawnDebt + wanted / 5f * _dt, 20f);
            while (_spawnDebt >= 1f && _swarm.Count < wanted)
            {
                _spawnDebt -= 1f;
                if (TryFindSpawn(out float2 place)) _swarm.Add(PickKind(), place, VegetableHealth);
            }
        }

        /// <summary>By title, so that a copy of a vegetable with other numbers still counts as the same one.</summary>
        private int KindOf(EnemyData vegetable) => Array.FindIndex(_content.Enemies, enemy => enemy.Title == vegetable.Title);

        private float VegetableHealth => Difficulty.HealthScale(Clock, Length) * Dials.Share(Dial.VegetableHealth);

        private int PickKind()
        {
            float progress = math.min(1f, Clock / Length);
            int total = 0;
            foreach (int kind in _growsHere)
                if (progress >= _content.Enemies[kind].FirstSeen) total += _content.Enemies[kind].Weight;

            int roll = _spawns.NextInt(total);
            foreach (int kind in _growsHere)
            {
                if (progress < _content.Enemies[kind].FirstSeen) continue;
                roll -= _content.Enemies[kind].Weight;
                if (roll < 0) return kind;
            }
            return _growsHere[0];
        }

        private bool TryFindSpawn(out float2 place)
        {
            float edge = _ground.HalfSize - 3f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                math.sincos(_spawns.NextInt(3600) * math.PI2 / 3600f, out float s, out float c);
                place = _radish.Position.xz + new float2(c, s) * (SpawnNear + _spawns.NextInt((int)(SpawnFar - SpawnNear)));
                if (math.cmax(math.abs(place)) < edge && _swarm.CanStandAt(place)) return true;
            }
            place = default;
            return false;
        }

        /// <summary>Brings enemies that Radish has left far behind back to the edge of the action.</summary>
        private void Recycle()
        {
            for (int i = 0; i < 8 && _swarm.Count > 0; i++)
            {
                _nextToCheck = (_nextToCheck + 1) % _swarm.Count;
                if (math.distance(_swarm.Positions[_nextToCheck], _radish.Position.xz) > LostDistance && TryFindSpawn(out float2 place))
                    _swarm.MoveTo(_nextToCheck, place);
            }
        }
    }
}
