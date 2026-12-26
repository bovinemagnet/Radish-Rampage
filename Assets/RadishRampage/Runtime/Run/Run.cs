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
        /// <summary>How many bunnies can share a garden.</summary>
        public const int MostPlayers = FlowField.MostTargets;
        /// <summary>How far a bunny clears after a hit, and when she pops out of the ground.</summary>
        public const float ShoveReach = 4f;
        /// <summary>How near a friend must stand to help a bunny up.</summary>
        public const float HelpReach = 2.2f;
        /// <summary>How long that takes.</summary>
        public const float HelpSeconds = 3f;

        private const ulong SpawnStream = 2;
        private const ulong BossStream = 4;
        private const float SpawnNear = 20f;
        private const float SpawnFar = 32f;
        private const float LostDistance = 45f;
        private const float GateReach = 3f;
        private const float ChestReach = 2f;
        // Friends start in a ring this big round the start.
        private const float StartRing = 1.6f;
        private const float SplitSpeed = 7f;
        private const float SplitStun = 0.45f;
        private const int ShrineCrowd = 14;
        private const float ShrineCrowdDistance = 11f;
        private const float ShrineCrowdHealth = 2f;

        private readonly RunContent _content;
        private readonly HeightField _ground;
        private readonly ulong _seed;
        private readonly Swarm _swarm;
        private readonly RunPlayer[] _players;
        private readonly Mouth[] _mouths;
        private readonly CrumbField _crumbs = new CrumbField();
        private Experience _experience = new Experience();
        private readonly List<Splat> _splats = new List<Splat>();
        private readonly float[] _bossDamage;
        private SeededRandom _spawns;
        private RunEvents _events;
        private JobHandle _step;
        private bool _running;
        private float _dt;
        private int _serial;
        private float _spareCrumbs;
        private readonly bool[] _chestsOpened;
        private readonly float[] _shrineCharge;
        // The vegetables of this map, as places in the run content's list.
        private readonly int[] _growsHere;
        // What each vegetable splits into, or -1.
        private readonly int[] _halves;
        private float _spawnDebt;
        private int _nextToCheck;
        // Whose turn it is to have vegetables turn up near her.
        private int _spawnsNear;
        private int _bossIsAfter;

        /// <param name="assists">The help for the bunny on this phone.</param>
        /// <param name="open">What may be offered. The whole free game, when nothing is given.</param>
        /// <param name="map">Where to play. The map that everybody has, when nothing is given.</param>
        /// <param name="players">How many bunnies there are.</param>
        /// <param name="me">Which of them is played on this phone.</param>
        public Run(RunContent content, ulong seed, float length, Assists assists = Assists.None, ItemSet? open = null, MapData map = null, int players = 1, int me = 0)
        {
            _content = content;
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

            var kinds = new EnemyStats[content.Enemies.Length];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = content.Enemies[i].Stats;
            _swarm = new Swarm(_ground, SwarmTuning.Default, kinds, Difficulty.MostEnemies, players);
            _swarm.Aim(Map.Start);
            _bossDamage = new float[Swarm.Sources * players];
            Recipes = Array.ConvertAll(content.Recipes, recipe => (Array.IndexOf(content.Weapons, recipe.From), Array.IndexOf(content.Charms, recipe.With)));
            _players = new RunPlayer[players];
            _mouths = new Mouth[players];
            for (int i = 0; i < players; i++) _players[i] = new RunPlayer(this, content, i, i == me ? assists : Assists.None, StartOf(i));
            Me = _players[me];
        }

        /// <summary>Everybody in the garden.</summary>
        public IReadOnlyList<RunPlayer> Players => _players;
        /// <summary>The bunny who is played on this phone. Whatever else here is about one bunny is about her.</summary>
        public RunPlayer Me { get; }

        public ulong Seed => _seed;
        /// <summary>What may be offered in this run.</summary>
        public ItemSet Open { get; private set; }
        /// <summary>What this run has earned so far.</summary>
        public int Clover => Earnings.Clover(Clock, BossBeaten);
        public float Length { get; }
        public float Clock { get; private set; }
        public RunPhase Phase { get; private set; } = RunPhase.Playing;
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
        /// <summary>What happened to everybody, and to the bunny on this phone.</summary>
        public RunEvents Events => _events | Me.Events;

        /// <summary>What the family has turned up or down. A change counts at once.</summary>
        public Dials Dials { get; set; } = new Dials();
        /// <summary>As the content says, until a player asks for something else. A change counts at once.</summary>
        public TunnelRules Tunnels { get; set; }

        public Experience Experience => _experience;
        public Swarm Swarm => _swarm;
        public IReadOnlyList<Crumb> Crumbs => _crumbs.Crumbs;
        public IReadOnlyList<Splat> Splats => _splats;
        public bool IsStampede => Difficulty.IsStampede(Clock, Length);

        public bool IsChestOpen(int chest) => _chestsOpened[chest];
        /// <summary>How awake a shrine is, from 0 to 1. At 1 it is used up.</summary>
        public float ShrineCharge(int shrine) => _shrineCharge[shrine];

        // The bunny on this phone.
        public Loadout Loadout => Me.Loadout;
        public Offer[] Offers => Me.Offers;
        public int Hearts => Me.Hearts;
        public int MaxHearts => Me.MaxHearts;
        public Assists Assists { get => Me.Assists; set => Me.Assists = value; }
        public BunnyAbility Ability { get => Me.Ability; set => Me.Ability = value; }
        public RunTuning Tuning => Me.Tuning;
        public RabbitTuning RabbitTuning => Me.RabbitTuning;
        public ref readonly RabbitState Radish => ref Me.Radish;
        public RabbitEvents TakeRadishEvents() => Me.TakeRadishEvents();
        public bool IsGazedAt => Me.IsGazedAt;
        public IReadOnlyList<Projectile> Projectiles => Me.Projectiles;
        public IReadOnlyList<float2> Pops => Me.Pops;
        public float ThumpCharge => Me.ThumpCharge;
        public bool IsSafe => Me.IsSafe;
        public bool IsSlowed => Me.IsSlowed;
        public bool IsUnder => Me.IsUnder;
        public float DigDepth => Me.DigDepth;
        public float2 Hole => Me.Hole;
        public IReadOnlyList<float2> Tunnel => Me.Tunnel;
        public int TunnelsDug => Me.TunnelsDug;
        public int TunnelsLeft => Me.TunnelsLeft;
        public bool CanDig => Me.CanDig;
        public float ShoveLeft => Me.ShoveLeft;
        public bool IsLoafing => Me.IsLoafing;
        public bool IsGrazing => Me.IsGrazing;
        public IReadOnlyList<float2> Droppings => Me.Droppings;
        public IReadOnlyList<float2> Bursts => Me.Bursts;
        public int DroppingsMade => Me.DroppingsMade;
        public float DroppingDamage => Me.DroppingDamage;
        public Find LastFind => Me.LastFind;
        public bool ShrineCards => Me.ShrineCards;
        public WeaponData Weapon(int slot) => Me.Weapon(slot);
        public WeaponStats WeaponStats(int slot) => Me.WeaponStats(slot);
        public RecipeData RecipeFrom(in Offer offer) => Me.RecipeFrom(offer);
        public RecipeData LastRecipe => Me.LastRecipe;
        public bool HasFired(int weaponSlot) => Me.HasFired(weaponSlot);
        public float DamageBy(int weaponSlot) => Me.DamageBy(weaponSlot);
        public float BossDamageBy(int weaponSlot) => Me.BossDamageBy(weaponSlot);
        public int ChestLuck => Me.ChestLuck;

        public void Step(in RunInput input, float dt)
        {
            Begin(input, dt);
            Finish();
        }

        /// <summary>Starts a step, with what the player of this phone wants. Friends ask for themselves: see <see cref="RunPlayer.Ask"/>.</summary>
        public void Begin(in RunInput input, float dt)
        {
            if (IsCopy)
            {
                BeginCopy(input, dt);
                return;
            }
            if (Phase != RunPhase.Playing) return;
            Me.Ask(input, dt);
            _running = true;
            _dt = dt;
            _events = RunEvents.None;
            foreach (RunPlayer player in _players) player.StartStep();
            _splats.Clear();
            _swarm.Hits.Clear();

            bool wasStampede = IsStampede;
            Clock += dt;
            if (IsStampede && !wasStampede) _events |= RunEvents.Stampede;

            foreach (RunPlayer player in _players) player.Move();
            foreach (RunPlayer player in _players)
                if (!player.HasLeft) player.CarryOn(dt);

            foreach (RunPlayer player in _players) _swarm.Watch(player.Index, player.Prey);
            _step = _swarm.Schedule(_ground, Difficulty.SpeedScale(Clock, Length) * Dials.Share(Dial.VegetableSpeed), dt * EnemyPace);
            JobHandle.ScheduleBatchedJobs();
        }

        public void Finish()
        {
            if (!_running) return;
            _running = false;
            if (IsCopy)
            {
                FinishCopy();
                return;
            }
            _step.Complete();
            foreach (RunPlayer player in _players) player.Calm(_dt);

            StepBoss();
            foreach (RunPlayer player in _players) player.CountHits();
            foreach (RunPlayer player in _players)
                if (_swarm.Touches(player.Index)) player.Hurt();
            if (_swarm.Clanged) _events |= RunEvents.Clang;
            StepPatches();
            CollectDefeats();
            Eat();
            OpenChests();
            WakeShrines();
            OpenGate();
            Spawn();
            Recycle();
            HelpUp();

            // The worst news wins: a flop on the same frame as a level-up is still a flop.
            foreach (RunPlayer player in _players) player.FlopIfSpent();
            if (!AnyoneUp) End();
            else if ((_events & RunEvents.BossBeaten) != 0) Phase = RunPhase.Won;
            else OpenCards();
        }

        /// <summary>Takes one of the three cards, then opens the next level's cards or carries on.</summary>
        public void Choose(int card) => Choose(Me, card);

        /// <summary>The run carries on once everybody has picked.</summary>
        public void Choose(RunPlayer player, int card)
        {
            if (!player.IsChoosing) throw new InvalidOperationException("No cards are open");
            player.Choose(card);
            // On a copy, only the host knows whether everybody else has picked.
            if (!IsCopy) CarryOnIfAllChose();
        }

        /// <summary>After the boss: carry on towards the Stampede.</summary>
        public void StayForStampede()
        {
            if (Phase == RunPhase.Won) Phase = RunPhase.Playing;
        }

        public void GoHome() => End();

        /// <summary>A friend stops playing. The others carry on without her.</summary>
        public void Leave(RunPlayer player)
        {
            player.Leave();
            if (Phase == RunPhase.Choosing) CarryOnIfAllChose();
            if (Phase != RunPhase.Over && !AnyoneUp) End();
        }

        public void Dispose()
        {
            _step.Complete();
            _swarm.Dispose();
            Map.Dispose();
        }

        private void End()
        {
            Phase = RunPhase.Over;
            foreach (RunPlayer player in _players) player.StandStill();
        }

        private bool AnyoneUp => Array.Exists(_players, player => player.IsUp);

        /// <summary>How many bunnies the garden has to be big enough for.</summary>
        private int HowMany
        {
            get
            {
                int here = 0;
                foreach (RunPlayer player in _players)
                    if (!player.HasLeft) here++;
                return math.max(1, here);
            }
        }

        /// <summary>The bunny on her feet who is nearest to a place, or the nearest at all if nobody is.</summary>
        private RunPlayer NearestTo(float2 place)
        {
            RunPlayer nearest = _players[0];
            float best = float.MaxValue;
            foreach (RunPlayer player in _players)
            {
                float distance = math.distancesq(player.Place, place) + (player.IsUp ? 0f : 1e6f);
                if (distance >= best) continue;
                best = distance;
                nearest = player;
            }
            return nearest;
        }

        /// <summary>The first bunny on her feet who is this near to a place, or null.</summary>
        private RunPlayer WhoIsAt(float2 place, float reach)
        {
            foreach (RunPlayer player in _players)
                if (player.IsUp && math.distance(player.Place, place) <= reach) return player;
            return null;
        }

        private float2 StartOf(int player)
        {
            if (player == 0) return Map.Start;
            math.sincos(player * math.PI2 / (MostPlayers - 1), out float s, out float c);
            return Map.NearestReachable(Map.Start + new float2(c, s) * StartRing);
        }

        /// <summary>Which weapon goes with which charm, as places in the run content's lists.</summary>
        internal (int weapon, int charm)[] Recipes { get; }

        internal int NextSerial() => ++_serial;

        internal int AddHit(in HitCircle hit)
        {
            // Only the host's hits hurt.
            if (IsCopy) return -1;
            _swarm.Hits.Add(hit);
            return _swarm.Hits.Length - 1;
        }

        internal float DamageFrom(int source) => _swarm.DamageBySource[source] + _bossDamage[source];

        internal float BossDamageFrom(int source) => _bossDamage[source];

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

        /// <summary>Any enemy within range of a place, or the boss. He is as likely as each of the others.</summary>
        internal bool TryPickTarget(float2 from, float range, ref SeededRandom random, out float2 target)
        {
            target = default;
            int count = _swarm.Count + (BossIsUp ? 1 : 0);
            if (count == 0) return false;
            int first = random.NextInt(count);
            for (int i = 0; i < count; i++)
            {
                int index = (first + i) % count;
                target = index < _swarm.Count ? _swarm.Positions[index] : Boss.Position;
                if (math.distancesq(target, from) < range * range) return true;
            }
            return false;
        }

        /// <summary>There to be aimed at.</summary>
        private bool BossIsUp => Boss != null && Boss.Mood != BossMood.Defeated && !Boss.IsUnder;

        /// <summary>Slower for everybody when anybody has asked for it.</summary>
        internal float EnemyPace => Array.Exists(_players, player => !player.HasLeft && player.Has(Assists.SlowerEnemies)) ? _content.Tuning.AssistEnemyPace : 1f;

        internal bool IsTroddenIn(float2 place, float touch)
        {
            for (int i = 0; i < _swarm.Count; i++)
                if (math.distancesq(_swarm.Positions[i], place) < touch * touch) return true;
            return BossIsUp && Boss.Air < 1f && math.distance(Boss.Position, place) < Boss.Radius + touch;
        }

        private void StepBoss()
        {
            if (Boss == null || BossBeaten) return;
            Boss.TakeHits(_swarm.Hits.AsArray(), _swarm.HitCounts.AsArray(), _bossDamage);
            if (Boss.Mood == BossMood.Defeated)
            {
                BossBeaten = true;
                _events |= RunEvents.BossBeaten;
                // Only vegetables turn into salad. Anyone else has had enough, and lies down.
                if (BossKind.Nap == null)
                {
                    Defeats++;
                    _splats.Add(new Splat { Position = Boss.Position, Kind = BossSplat });
                }
                ScatterCrumbs(Boss.Position, 10, BossKind.Stats.Crumbs / 10);
                _crumbs.PullAll(Mouths());
                return;
            }

            // It makes up its mind between moves, and then sticks to it.
            if (Boss.Mood == BossMood.Stalk || !_players[_bossIsAfter].IsUp) _bossIsAfter = NearestTo(Boss.Position).Index;
            RunPlayer after = _players[_bossIsAfter];
            // Everybody else looks for her at the hole, but somebody who digs can hear where she really is.
            bool dug = Boss.IsUnder;
            Boss.GoAfter(_ground, dug ? after.Place : after.LastSeen.xz, Difficulty.SpeedScale(Clock, Length), _dt * EnemyPace);
            foreach (RunPlayer player in _players)
            {
                if (!player.IsUp || !Boss.Hurts(player.Index, dug ? player.Place : player.LastSeen.xz, player.Air)) continue;
                // Coming up under her tunnel sends her up too.
                if (dug && player.IsUnder) player.PopUp();
                player.Hurt();
            }
        }

        private void CollectDefeats()
        {
            foreach (Defeat defeat in _swarm.Defeated)
            {
                Defeats++;
                RunPlayer by = _players[defeat.Source / Swarm.Sources];
                by.Defeats++;
                // What a Thump splats must not charge the next one, or in a big enough crowd she could Thump for ever.
                // Nor does anything splatted while she is under, or she could stay there.
                if ((by.Events & RunEvents.Thump) == 0 && !by.IsUnder) by.Charge(1f / by.Tuning.ThumpDefeats);
                _splats.Add(new Splat { Position = defeat.Position, Kind = defeat.Kind });
                _crumbs.Drop(_ground, defeat.Position, _content.Enemies[defeat.Kind].Stats.Crumbs);
                if (_leaves[defeat.Kind].Radius > 0f && _leaves[defeat.Kind].Every <= 0f) Leave(defeat.Kind, defeat.Position, defeat.Position);
            }
            _swarm.RemoveDefeated();
            foreach (Splat splat in _splats)
                if (splat.Kind != BossSplat && _halves[splat.Kind] >= 0) Split(splat);
        }

        /// <summary>The halves spring out to either side of the nearest bunny, too dizzy to hurt her for a moment.</summary>
        private void Split(in Splat splat)
        {
            float2 away = math.normalizesafe(splat.Position - NearestTo(splat.Position).Place, new float2(0f, 1f));
            var aside = new float2(-away.y, away.x);
            for (int side = -1; side <= 1; side += 2)
                if (_swarm.Count < Difficulty.MostEnemies)
                    _swarm.Add(_halves[splat.Kind], splat.Position, VegetableHealth, (aside * side + away * 0.4f) * SplitSpeed, SplitStun);
        }

        private Mouth[] Mouths()
        {
            for (int i = 0; i < _mouths.Length; i++) _mouths[i] = _players[i].Mouth;
            return _mouths;
        }

        private void Eat()
        {
            // Part of a crumb is kept for the next one.
            _spareCrumbs += _crumbs.Step(Mouths(), _dt) * Dials.Share(Dial.Crumbs) * Difficulty.CrumbsFor(HowMany);
            int whole = (int)_spareCrumbs;
            _spareCrumbs -= whole;
            int levels = _experience.Add(whole);
            if (levels == 0) return;
            foreach (RunPlayer player in _players)
            {
                for (int level = _experience.Level - levels + 1; level <= _experience.Level; level++) player.Earn(level);
                // Not for a Radish who has just flopped: that hit already landed.
                if (player.Hearts > 0) player.Heal(levels * _content.Tuning.HeartsPerLevel);
            }
        }

        private void OpenCards()
        {
            if (!Array.Exists(_players, player => player.HasCards)) return;
            foreach (RunPlayer player in _players) player.OpenCards();
            Phase = RunPhase.Choosing;
        }

        private void CarryOnIfAllChose()
        {
            if (!Array.Exists(_players, player => player.HasCards)) Phase = RunPhase.Playing;
        }

        private void OpenChests()
        {
            for (int i = 0; i < _chestsOpened.Length; i++)
            {
                if (_chestsOpened[i] || WhoIsAt(Map.Chests[i], ChestReach) == null) continue;
                _chestsOpened[i] = true;
                _events |= RunEvents.ChestOpened;
                bool crumbs = false;
                foreach (RunPlayer player in _players)
                    if (!player.HasLeft) crumbs |= player.LookIn(i);
                if (crumbs) ScatterCrumbs(Map.Chests[i], 8, math.max(1, _experience.Needed / 10));
            }
        }

        /// <summary>A shrine asks for a moment of standing still, then sends a crowd and gives everybody a card.</summary>
        private void WakeShrines()
        {
            RunTuning rules = _content.Tuning;
            for (int i = 0; i < _shrineCharge.Length; i++)
            {
                if (_shrineCharge[i] >= 1f) continue;
                RunPlayer inside = WhoIsAt(Map.Shrines[i], rules.ShrineRadius);
                _shrineCharge[i] = math.clamp(_shrineCharge[i] + (inside != null ? _dt : -_dt) / rules.ShrineSeconds, 0f, 1f);
                if (_shrineCharge[i] < 1f) continue;

                _events |= RunEvents.ShrineWoke;
                foreach (RunPlayer player in _players) player.Earn(LevelUps.FirstShrine + i);
                for (int enemy = 0; enemy < ShrineCrowd && _swarm.Count < Difficulty.MostEnemies; enemy++)
                {
                    math.sincos(enemy * math.PI2 / ShrineCrowd, out float s, out float c);
                    float2 place = inside.Place + new float2(c, s) * ShrineCrowdDistance;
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
            if (GateOpen) return;
            RunPlayer opener = WhoIsAt(Gate, GateReach);
            if (opener == null) return;
            float2 place = Gate + math.normalizesafe(Gate - opener.Place, new float2(0f, 1f)) * 4f;
            // It grows with the clock, but not as fast as the crowd: waiting is still a fair choice.
            float health = BossKind.Stats.Health * Dials.Share(Dial.BossHealth) * math.sqrt(Difficulty.HealthScale(math.min(Clock, Length), Length)) * Difficulty.BossHealthFor(HowMany);
            Boss = new Boss(BossKind.Stats, place, health, health);
            _events |= RunEvents.BossWoke;
        }

        /// <summary>A friend who stands beside a bunny who has flopped soon has her on her feet again.</summary>
        private void HelpUp()
        {
            foreach (RunPlayer player in _players)
            {
                if (!player.IsDown || player.HasLeft) continue;
                RunPlayer friend = WhoIsAt(player.Place, HelpReach);
                player.HelpUp((friend != null && !friend.IsUnder ? _dt : -_dt) / HelpSeconds);
            }
        }

        private void Spawn()
        {
            float more = 0f;
            foreach (RunPlayer player in _players)
                if (!player.HasLeft) more += player.CharmTotal(CharmStat.Crowd);
            int wanted = math.min(Difficulty.MostEnemies, (int)(Difficulty.CrowdWanted(Clock, Length) * (1f + more) * Dials.Share(Dial.HowMany) * Difficulty.CrowdFor(HowMany)));
            _spawnDebt = math.min(_spawnDebt + wanted / 5f * _dt, 20f);
            while (_spawnDebt >= 1f && _swarm.Count < wanted)
            {
                _spawnDebt -= 1f;
                if (TryFindSpawn(out float2 place)) _swarm.Add(PickKind(), place, VegetableHealth);
            }
        }

        /// <summary>By title, so that a copy of a vegetable with other numbers still counts as the same one.</summary>
        private int KindOf(EnemyData vegetable) => Array.FindIndex(_content.Enemies, enemy => enemy.Title == vegetable.Title);

        private float VegetableHealth => Difficulty.HealthScale(Clock, Length) * Dials.Share(Dial.VegetableHealth) * Difficulty.HealthFor(HowMany);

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

        /// <summary>Somewhere out of sight of everybody, near each bunny in turn.</summary>
        private bool TryFindSpawn(out float2 place)
        {
            float edge = _ground.HalfSize - 3f;
            float2 near = NextToMeetSomebody().Place;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                math.sincos(_spawns.NextInt(3600) * math.PI2 / 3600f, out float s, out float c);
                place = near + new float2(c, s) * (SpawnNear + _spawns.NextInt((int)(SpawnFar - SpawnNear)));
                if (math.cmax(math.abs(place)) < edge && _swarm.CanStandAt(place) && WhoIsAt(place, SpawnNear - 1f) == null) return true;
            }
            place = default;
            return false;
        }

        private RunPlayer NextToMeetSomebody()
        {
            for (int i = 0; i < _players.Length; i++)
            {
                _spawnsNear = (_spawnsNear + 1) % _players.Length;
                if (_players[_spawnsNear].IsUp) break;
            }
            return _players[_spawnsNear];
        }

        /// <summary>Brings enemies that everybody has left far behind back to the edge of the action.</summary>
        private void Recycle()
        {
            for (int i = 0; i < 8 && _swarm.Count > 0; i++)
            {
                _nextToCheck = (_nextToCheck + 1) % _swarm.Count;
                float2 where = _swarm.Positions[_nextToCheck];
                if (math.distance(where, NearestTo(where).Place) > LostDistance && TryFindSpawn(out float2 place))
                    _swarm.MoveTo(_nextToCheck, place);
            }
        }
    }
}
