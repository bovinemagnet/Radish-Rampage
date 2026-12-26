using System.Collections.Generic;
using RadishRampage.Rules;
using Unity.Mathematics;

namespace RadishRampage
{
    public struct Projectile
    {
        public int Slot;
        /// <summary>Its own, because the weapon in its slot may turn into another one while it is out.</summary>
        public WeaponBehaviour Behaviour;
        public WeaponStats Stats;
        public float2 Position;
        public float2 Velocity;
        public float Radius;
        public float Travelled;
        public float Age;
        public int Serial;
        /// <summary>Its own number. A serial can change on the way.</summary>
        public int Throw;
        public int HitsLeft;
        public bool Returning;
        /// <summary>Thrown by something that was planted, not by Radish.</summary>
        public bool IsShot;
        internal float NextTick;
        internal int HitIndex;
    }

    /// <summary>Fires Radish's weapons by themselves, and moves whatever they throw.</summary>
    public sealed partial class WeaponRack
    {
        private const float CatchDistance = 1f;
        private const float AimBeyondRange = 1.15f;
        private const float RollGravity = 22f;
        private const float SlowestRoll = 0.6f;
        private const float FastestRoll = 2.5f;

        private readonly float[] _cooldowns = new float[Loadout.SlotsPerKind];
        private readonly float[] _ticks = new float[Loadout.SlotsPerKind];
        private readonly float[] _turns = new float[Loadout.SlotsPerKind];
        private readonly int[] _serials = new int[Loadout.SlotsPerKind];
        private readonly float[] _spare = new float[Loadout.SlotsPerKind];
        private readonly List<Projectile> _projectiles = new List<Projectile>(128);
        private readonly List<Projectile> _toPop = new List<Projectile>();
        private readonly List<float2> _pops = new List<float2>();

        private SeededRandom _random;

        public WeaponRack(SeededRandom random) => _random = random;

        public IReadOnlyList<Projectile> Projectiles => _projectiles;
        /// <summary>Where things popped in the last step.</summary>
        public IReadOnlyList<float2> Pops => _pops;

        /// <summary>A bit for each slot that went off in the last step.</summary>
        public int Fired { get; private set; }

        /// <summary>Adds this frame's hits to the swarm's list.</summary>
        public void Step(RunPlayer player, float fireRate, float dt)
        {
            Fired = 0;
            Pop(player);
            IReadOnlyList<HeldItem> held = player.Loadout.Weapons;
            for (int slot = 0; slot < held.Count; slot++)
            {
                WeaponBehaviour behaviour = player.Weapon(slot).Behaviour;
                WeaponStats stats = player.WeaponStats(slot);
                _cooldowns[slot] -= dt * fireRate;
                if (_cooldowns[slot] <= 0f && player.IsUp && !player.IsUnder)
                {
                    // Part of an extra one is saved up towards the next throw, so every level of the charm counts.
                    float extra = _spare[slot] + player.ExtraThrown;
                    stats.Count += (int)extra;
                    if (Fire(player, slot, behaviour, stats))
                    {
                        _cooldowns[slot] = stats.Cooldown;
                        _spare[slot] = math.frac(extra);
                        Fired |= 1 << slot;
                    }
                }
                if (behaviour == WeaponBehaviour.Trail) TickTrail(player, slot, stats, dt * fireRate);
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                bool alive = Move(player, ref projectile, dt);
                if (alive) _projectiles[i] = projectile;
                else _projectiles.RemoveAt(i);
            }

            for (int slot = 0; slot < held.Count && player.IsUp; slot++)
            {
                if (player.Weapon(slot).Behaviour != WeaponBehaviour.Orbit) continue;
                WeaponStats stats = player.WeaponStats(slot);
                stats.Count += (int)math.ceil(player.ExtraThrown);
                Circle(player, slot, stats, dt, fireRate);
            }
        }

        /// <summary>Forgets everything that is out.</summary>
        public void Clear()
        {
            _projectiles.Clear();
            _toPop.Clear();
        }

        /// <summary>Uses up projectiles that have hit as many enemies as they can.</summary>
        public void CountHits(RunPlayer player)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                if (projectile.Stats.MaxHits == 0 || projectile.HitIndex < 0) continue;
                projectile.HitsLeft -= player.HitsBy(projectile.HitIndex);
                projectile.HitIndex = -1;
                if (projectile.HitsLeft > 0)
                {
                    _projectiles[i] = projectile;
                    continue;
                }
                if (projectile.Stats.Blast > 0f) _toPop.Add(projectile);
                _projectiles.RemoveAt(i);
            }
        }

        private void Pop(RunPlayer player)
        {
            _pops.Clear();
            foreach (Projectile spent in _toPop)
            {
                _pops.Add(spent.Position);
                player.AddHit(new HitCircle
                {
                    Centre = spent.Position, Radius = spent.Stats.Blast, Damage = spent.Stats.Damage, Push = spent.Stats.Push,
                    Source = spent.Slot, Serial = player.NextSerial()
                });
            }
            _toPop.Clear();
        }

        private bool Fire(RunPlayer player, int slot, WeaponBehaviour behaviour, in WeaponStats stats)
        {
            float2 radish = player.Radish.Position.xz;
            switch (behaviour)
            {
                case WeaponBehaviour.Trail:
                    if (!player.Radish.Grounded) return false;
                    // The first goes underfoot, and any more on either side of it.
                    float2 aside = math.normalizesafe(player.Radish.Velocity.xz, new float2(0f, 1f)).yx * new float2(1f, -1f);
                    for (int i = 0; i < stats.Count; i++)
                        Leave(slot, behaviour, stats, radish + aside * stats.Radius * 1.5f * ((i + 1) / 2) * (i % 2 == 0 ? -1f : 1f));
                    return true;

                case WeaponBehaviour.Plant:
                    if (!player.Radish.Grounded) return false;
                    Leave(slot, behaviour, stats, radish);
                    return true;

                case WeaponBehaviour.Orbit:
                    // Never thrown: see Circle.
                    return false;

                case WeaponBehaviour.Strike:
                    bool struck = false;
                    for (int i = 0; i < stats.Count && player.TryPickTarget(stats.Range, ref _random, out float2 unlucky); i++)
                    {
                        Leave(slot, behaviour, stats, unlucky);
                        _pops.Add(unlucky);
                        player.AddHit(new HitCircle { Centre = unlucky, Radius = stats.Radius, Damage = stats.Damage, Push = stats.Push, Source = slot, Serial = player.NextSerial() });
                        struck = true;
                    }
                    return struck;

                default:
                    if (!player.TryFindTarget(radish, stats.Range * AimBeyondRange, out float2 target)) return false;
                    Throw(player, slot, behaviour, stats, radish, target, false);
                    return true;
            }
        }

        private void Leave(int slot, WeaponBehaviour behaviour, in WeaponStats stats, float2 place) =>
            _projectiles.Add(new Projectile { Slot = slot, Behaviour = behaviour, Stats = stats, Position = place, Radius = stats.Radius, HitIndex = -1 });

        private void Throw(RunPlayer player, int slot, WeaponBehaviour behaviour, in WeaponStats stats, float2 from, float2 target, bool isShot)
        {
            float2 aim = target - from;
            float centre = math.atan2(aim.x, aim.y);
            for (int i = 0; i < stats.Count; i++)
            {
                float angle = centre + math.radians(stats.Spread) * (i - (stats.Count - 1) * 0.5f);
                math.sincos(angle, out float s, out float c);
                int serial = player.NextSerial();
                _projectiles.Add(new Projectile
                {
                    Slot = slot,
                    Behaviour = behaviour,
                    Throw = serial,
                    Stats = stats,
                    Position = from,
                    Velocity = new float2(s, c) * stats.Speed,
                    Radius = stats.Radius,
                    Serial = serial,
                    HitsLeft = stats.MaxHits,
                    NextTick = stats.Tick,
                    IsShot = isShot,
                    HitIndex = -1
                });
            }
        }

        /// <summary>Returns false once the projectile is finished with.</summary>
        private bool Move(RunPlayer player, ref Projectile projectile, float dt)
        {
            projectile.Age += dt;
            WeaponBehaviour behaviour = projectile.Behaviour;
            if (projectile.IsShot || behaviour == WeaponBehaviour.Throw) return Fly(player, ref projectile, dt);
            // Circle puts these out afresh each step.
            if (behaviour == WeaponBehaviour.Orbit) return false;
            if (behaviour == WeaponBehaviour.Plant) ThrowFromPlant(player, ref projectile, dt);
            if (behaviour == WeaponBehaviour.Roll) Roll(player, ref projectile, dt);
            return projectile.Age < projectile.Stats.Lifetime;
        }

        /// <summary>Spaces them evenly round Radish.</summary>
        private void Circle(RunPlayer player, int slot, in WeaponStats stats, float dt, float fireRate)
        {
            // One serial between them, so two bees side by side sting no more than one.
            _ticks[slot] -= dt * fireRate;
            if (_ticks[slot] <= 0f)
            {
                _ticks[slot] = stats.Cooldown;
                _serials[slot] = player.NextSerial();
            }

            _turns[slot] = math.fmod(_turns[slot] + stats.Speed / stats.Range * dt, math.PI2);
            for (int i = 0; i < stats.Count; i++)
            {
                math.sincos(_turns[slot] + i * math.PI2 / stats.Count, out float s, out float c);
                float2 place = player.Radish.Position.xz + new float2(s, c) * stats.Range;
                _projectiles.Add(new Projectile
                {
                    Slot = slot, Behaviour = WeaponBehaviour.Orbit, Stats = stats, Position = place, Velocity = new float2(c, -s) * stats.Speed, Radius = stats.Radius, HitIndex = -1
                });
                player.AddHit(new HitCircle
                {
                    Centre = place, Radius = stats.Radius, Damage = stats.Damage, Push = stats.Push, Source = slot, Serial = _serials[slot]
                });
            }
        }

        /// <summary>
        /// A faster fire rate means more of them standing about, so it does not hurry their throwing too:
        /// that would count it twice.
        /// </summary>
        private void ThrowFromPlant(RunPlayer player, ref Projectile plant, float dt)
        {
            plant.NextTick -= dt;
            if (plant.NextTick > 0f || !player.TryFindTarget(plant.Position, plant.Stats.Range * AimBeyondRange, out float2 target)) return;
            plant.NextTick = plant.Stats.Tick;
            // Turns to face whoever it is throwing at.
            plant.Velocity = target - plant.Position;
            Throw(player, plant.Slot, plant.Behaviour, plant.Stats, plant.Position, target, true);
        }

        private static void Roll(RunPlayer player, ref Projectile projectile, float dt)
        {
            ref WeaponStats stats = ref projectile.Stats;
            HeightField ground = player.Ground;
            float2 heading = math.normalizesafe(projectile.Velocity, new float2(0f, 1f));
            float2 velocity = projectile.Velocity - ground.Gradient(projectile.Position) * RollGravity * dt;
            float speed = math.clamp(math.length(velocity), stats.Speed * SlowestRoll, stats.Speed * FastestRoll);
            velocity = math.normalizesafe(velocity, heading) * speed;
            projectile.Position = GroundWalk.Step(ground, projectile.Position, ref velocity, SwarmTuning.Default.MaxClimb, dt);
            projectile.Velocity = velocity;

            projectile.NextTick -= dt;
            if (projectile.NextTick <= 0f)
            {
                projectile.NextTick = stats.Tick;
                projectile.Serial = player.NextSerial();
            }
            player.AddHit(new HitCircle
            {
                Centre = projectile.Position, Radius = projectile.Radius, Damage = stats.Damage * speed / stats.Speed, Push = stats.Push,
                PushDirection = math.normalizesafe(velocity), Source = projectile.Slot, Serial = projectile.Serial
            });
        }

        private void TickTrail(RunPlayer player, int slot, in WeaponStats stats, float dt)
        {
            _ticks[slot] -= dt;
            if (_ticks[slot] > 0f) return;
            _ticks[slot] = stats.Tick;

            // One serial for every footprint, so standing in two of them hurts no more than one.
            int serial = player.NextSerial();
            foreach (Projectile print in _projectiles)
                if (print.Slot == slot)
                    player.AddHit(new HitCircle { Centre = print.Position, Radius = print.Radius, Damage = stats.Damage, Source = slot, Serial = serial });
        }

        private static bool Fly(RunPlayer player, ref Projectile projectile, float dt)
        {
            ref WeaponStats stats = ref projectile.Stats;
            if (projectile.Returning)
            {
                float2 home = player.Radish.Position.xz - projectile.Position;
                if (math.length(home) < math.max(CatchDistance, stats.Speed * dt)) return false;
                projectile.Velocity = math.normalize(home) * stats.Speed;
            }
            else if (projectile.Travelled >= stats.Range)
            {
                if (!stats.Returns) return false;
                projectile.Returning = true;
                projectile.Serial = player.NextSerial();
            }

            // A pop is newer than the seeds still in the air, and would shield whoever it hit from them.
            if (stats.MaxHits == 1) projectile.Serial = player.NextSerial();

            projectile.Position += projectile.Velocity * dt;
            projectile.Travelled += stats.Speed * dt;
            projectile.Radius += stats.Widening * dt;
            projectile.HitIndex = player.AddHit(new HitCircle
            {
                Centre = projectile.Position,
                Radius = projectile.Radius,
                Damage = stats.Damage,
                Push = stats.Push,
                PushDirection = math.normalizesafe(projectile.Velocity),
                Source = projectile.Slot,
                Serial = projectile.Serial,
                MaxHits = projectile.HitsLeft
            });
            return true;
        }
    }
}
