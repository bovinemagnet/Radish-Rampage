using System.Collections.Generic;
using RadishRampage.Rules;
using Unity.Mathematics;

namespace RadishRampage
{
    public struct Projectile
    {
        public int Slot;
        public WeaponStats Stats;
        public float2 Position;
        public float2 Velocity;
        public float Radius;
        public float Travelled;
        public float Age;
        public int Serial;
        public int HitsLeft;
        public bool Returning;
        internal int HitIndex;
    }

    /// <summary>Fires Radish's weapons by themselves, and moves whatever they throw.</summary>
    public sealed class WeaponRack
    {
        private const float CatchDistance = 1f;
        private const float AimBeyondRange = 1.15f;

        private readonly WeaponData[] _weapons;
        private readonly float[] _cooldowns = new float[Loadout.SlotsPerKind];
        private readonly float[] _ticks = new float[Loadout.SlotsPerKind];
        private readonly List<Projectile> _projectiles = new List<Projectile>(128);
        private readonly List<Projectile> _toPop = new List<Projectile>();
        private readonly List<float2> _pops = new List<float2>();

        public WeaponRack(WeaponData[] weapons) => _weapons = weapons;

        public IReadOnlyList<Projectile> Projectiles => _projectiles;
        /// <summary>Where things popped in the last step.</summary>
        public IReadOnlyList<float2> Pops => _pops;

        /// <summary>Adds this frame's hits to the swarm's list.</summary>
        public void Step(Run run, float fireRate, float dt)
        {
            Pop(run);
            IReadOnlyList<HeldItem> held = run.Loadout.Weapons;
            for (int slot = 0; slot < held.Count; slot++)
            {
                WeaponData weapon = _weapons[held[slot].Id];
                WeaponStats stats = weapon.AtLevel(held[slot].Level);
                _cooldowns[slot] -= dt * fireRate;
                if (_cooldowns[slot] <= 0f && Fire(run, slot, weapon.Behaviour, stats)) _cooldowns[slot] = stats.Cooldown;
                if (weapon.Behaviour == WeaponBehaviour.Trail) TickTrail(run, slot, stats, dt * fireRate);
            }

            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                bool alive = _weapons[held[projectile.Slot].Id].Behaviour == WeaponBehaviour.Trail
                    ? (projectile.Age += dt) < projectile.Stats.Lifetime
                    : Fly(run, ref projectile, dt);
                if (alive) _projectiles[i] = projectile;
                else _projectiles.RemoveAt(i);
            }
        }

        /// <summary>Uses up projectiles that have hit as many enemies as they can.</summary>
        public void CountHits(Run run)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                if (projectile.Stats.MaxHits == 0 || projectile.HitIndex < 0) continue;
                projectile.HitsLeft -= run.HitsBy(projectile.HitIndex);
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

        private void Pop(Run run)
        {
            _pops.Clear();
            foreach (Projectile spent in _toPop)
            {
                _pops.Add(spent.Position);
                run.AddHit(new HitCircle
                {
                    Centre = spent.Position, Radius = spent.Stats.Blast, Damage = spent.Stats.Damage, Push = spent.Stats.Push,
                    Source = spent.Slot, Serial = run.NextSerial()
                });
            }
            _toPop.Clear();
        }

        private bool Fire(Run run, int slot, WeaponBehaviour behaviour, in WeaponStats stats)
        {
            float2 radish = run.Radish.Position.xz;
            if (behaviour == WeaponBehaviour.Trail)
            {
                if (!run.Radish.Grounded) return false;
                _projectiles.Add(new Projectile { Slot = slot, Stats = stats, Position = radish, Radius = stats.Radius, HitIndex = -1 });
                return true;
            }

            if (!run.TryFindTarget(stats.Range * AimBeyondRange, out float2 target)) return false;
            float2 aim = target - radish;
            float centre = math.atan2(aim.x, aim.y);
            for (int i = 0; i < stats.Count; i++)
            {
                float angle = centre + math.radians(stats.Spread) * (i - (stats.Count - 1) * 0.5f);
                math.sincos(angle, out float s, out float c);
                _projectiles.Add(new Projectile
                {
                    Slot = slot,
                    Stats = stats,
                    Position = radish,
                    Velocity = new float2(s, c) * stats.Speed,
                    Radius = stats.Radius,
                    Serial = run.NextSerial(),
                    HitsLeft = stats.MaxHits,
                    HitIndex = -1
                });
            }
            return true;
        }

        private void TickTrail(Run run, int slot, in WeaponStats stats, float dt)
        {
            _ticks[slot] -= dt;
            if (_ticks[slot] > 0f) return;
            _ticks[slot] = stats.Tick;

            // One serial for every footprint, so standing in two of them hurts no more than one.
            int serial = run.NextSerial();
            foreach (Projectile print in _projectiles)
                if (print.Slot == slot)
                    run.AddHit(new HitCircle { Centre = print.Position, Radius = print.Radius, Damage = stats.Damage, Source = slot, Serial = serial });
        }

        private static bool Fly(Run run, ref Projectile projectile, float dt)
        {
            ref WeaponStats stats = ref projectile.Stats;
            projectile.Age += dt;
            if (projectile.Returning)
            {
                float2 home = run.Radish.Position.xz - projectile.Position;
                if (math.length(home) < math.max(CatchDistance, stats.Speed * dt)) return false;
                projectile.Velocity = math.normalize(home) * stats.Speed;
            }
            else if (projectile.Travelled >= stats.Range)
            {
                if (!stats.Returns) return false;
                projectile.Returning = true;
                projectile.Serial = run.NextSerial();
            }

            // A pop is newer than the seeds still in the air, and would shield whoever it hit from them.
            if (stats.MaxHits == 1) projectile.Serial = run.NextSerial();

            projectile.Position += projectile.Velocity * dt;
            projectile.Travelled += stats.Speed * dt;
            projectile.Radius += stats.Widening * dt;
            projectile.HitIndex = run.AddHit(new HitCircle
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
