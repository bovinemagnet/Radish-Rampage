using System.Collections.Generic;
using System.IO;
using RadishRampage.Rules;
using Unity.Mathematics;

namespace RadishRampage
{
    // What a friend's phone has to know about the things that are out: see Run.Telling.
    public sealed partial class WeaponRack
    {
        private const int ShotBit = 32;
        private const int BehaviourShift = 2;

        internal void Tell(BinaryWriter to, float halfSize)
        {
            foreach (float turn in _turns) to.WriteHalf(turn);
            int count = 0;
            foreach (Projectile projectile in _projectiles)
                if (projectile.Behaviour != WeaponBehaviour.Orbit) count++;
            to.Write((ushort)count);
            foreach (Projectile projectile in _projectiles)
            {
                // These go round the bunny, and a copy knows better than the host where its own bunny is.
                if (projectile.Behaviour == WeaponBehaviour.Orbit) continue;
                to.Write((byte)(projectile.Slot | (int)projectile.Behaviour << BehaviourShift | (projectile.IsShot ? ShotBit : 0)));
                to.WritePlace(projectile.Position, halfSize);
                to.WriteHalf(projectile.Velocity);
                to.WriteHalf(projectile.Radius);
                to.WriteHalf(projectile.Age);
            }
        }

        internal void Hear(BinaryReader from, RunPlayer player, float halfSize)
        {
            for (int slot = 0; slot < _turns.Length; slot++) _turns[slot] = from.ReadHalf();
            _projectiles.RemoveAll(projectile => projectile.Behaviour != WeaponBehaviour.Orbit);
            for (int count = from.ReadUInt16(); count > 0; count--)
            {
                int about = from.ReadByte();
                var projectile = new Projectile
                {
                    Slot = about & Loadout.SlotsPerKind - 1,
                    Behaviour = (WeaponBehaviour)(about >> BehaviourShift & 7),
                    IsShot = (about & ShotBit) != 0,
                    Position = from.ReadPlace(halfSize),
                    Velocity = from.ReadHalf2(),
                    Radius = from.ReadHalf(),
                    Age = from.ReadHalf(),
                    HitIndex = -1
                };
                if (projectile.Slot >= player.Loadout.Weapons.Count) continue;
                projectile.Stats = player.WeaponStats(projectile.Slot);
                _projectiles.Add(projectile);
            }
        }

        internal void StartStep(int fired, List<float2> pops)
        {
            Fired = fired;
            _pops.Clear();
            _pops.AddRange(pops);
        }

        /// <summary>Lets everything fly on, or lie there, until the host says better.</summary>
        internal void Drift(RunPlayer player, float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                Projectile projectile = _projectiles[i];
                projectile.Age += dt;
                bool flies = projectile.IsShot || projectile.Behaviour == WeaponBehaviour.Throw;
                if (projectile.Behaviour == WeaponBehaviour.Orbit || !flies && projectile.Age >= projectile.Stats.Lifetime)
                {
                    _projectiles.RemoveAt(i);
                    continue;
                }
                if (flies || projectile.Behaviour == WeaponBehaviour.Roll) projectile.Position += projectile.Velocity * dt;
                _projectiles[i] = projectile;
            }
            IReadOnlyList<HeldItem> held = player.Loadout.Weapons;
            for (int slot = 0; slot < held.Count && player.IsUp; slot++)
            {
                if (player.Weapon(slot).Behaviour != WeaponBehaviour.Orbit) continue;
                WeaponStats stats = player.WeaponStats(slot);
                stats.Count += (int)math.ceil(player.ExtraThrown);
                Circle(player, slot, stats, dt, 1f);
            }
        }
    }
}
