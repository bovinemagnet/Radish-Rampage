#if UNITY_EDITOR || RADISH_BENCHMARK
using System;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>Plays a run roughly like a careful person: runs from crowds, eats crumbs, picks upgrades.</summary>
    public sealed class RunBot : IDisposable
    {
        public const float Dt = 1f / 30f;
        private const int Directions = 16;
        private const float Speed = 7f;
        private const float GrazingRoom = 4f;
        private const float TooClose = 2f;

        private readonly Run _run;
        private readonly RunPlayer _player;
        private readonly HeightField _ground;
        private float2 _heading = new float2(0f, 1f);
        private readonly FlowField _path;
        private int _aimedAt = -1;
        private float2 _toGoal;
        private int _press;
        private int _twist;
        private bool _resting;
        private float _lookedAt = float.MinValue;

        /// <summary>When to walk into the boss gate, in seconds.</summary>
        public float SeekGateAt = float.MaxValue;
        public bool UsesButtons = true;
        /// <summary>Stops to graze whenever nobody is near.</summary>
        public bool Grazes;
        /// <summary>Tunnels out of a crowd, and never thumps.</summary>
        public bool Digs;
        /// <summary>Sits down to loaf when it is hurt and nobody is near, and stays down until it is better or somebody is on top of it.</summary>
        public bool Rests;
        /// <summary>Jumps and twists in the middle of a crowd.</summary>
        public bool Twists;
        /// <summary>How long it sticks with a direction before looking again. Small children need a moment.</summary>
        public float ReactionSeconds;

        /// <summary>What hurt Radish, in order: a letter for the nearest enemy's name, or B for the boss.</summary>
        public string Hurts { get; private set; } = "";

        /// <param name="player">Whose paws these are. The bunny on this phone, when nothing is given.</param>
        public RunBot(Run run, RunPlayer player = null)
        {
            _run = run;
            _player = player ?? run.Me;
            _ground = run.Map.Ground;
            _path = new FlowField(_ground, SwarmTuning.Default.MaxClimb, Allocator.Persistent);
        }

        public void Dispose() => _path.Dispose();

        public void PlayUntil(Func<bool> done, float mostSeconds)
        {
            for (float t = 0f; t < mostSeconds && !done(); t += Dt)
            {
                if (_run.Phase == RunPhase.Choosing) _run.Choose(PickCard());
                else
                {
                    _run.Step(Think(), Dt);
                    if ((_run.Events & RunEvents.Hurt) != 0) Hurts += NearestName();
                }
            }
        }

        private char NearestName()
        {
            float2 radish = _player.Radish.Position.xz;
            float best = _run.Boss != null && !_run.BossBeaten ? math.distance(_run.Boss.Position, radish) - _run.Boss.Radius : float.MaxValue;
            char name = 'B';
            for (int i = 0; i < _run.Swarm.Count; i++)
            {
                float distance = math.distance(_run.Swarm.Positions[i], radish);
                if (distance >= best) continue;
                best = distance;
                name = (char)('0' + _run.Swarm.Kinds[i]);
            }
            return name;
        }

        public int PickCard()
        {
            // Anything that makes a recipe, then new things, then upgrades to weapons, then charms.
            int best = 0, bestScore = -1;
            for (int i = 0; i < _player.Offers.Length; i++)
            {
                Offer offer = _player.Offers[i];
                int score = offer.Treat != Treat.None ? 0 : _player.RecipeFrom(offer) != null ? 4 : offer.Kind == ItemKind.Weapon ? (offer.NextLevel == 1 ? 3 : 2) : 1;
                if (score <= bestScore) continue;
                best = i;
                bestScore = score;
            }
            return best;
        }

        public RunInput Think()
        {
            if (_run.Clock - _lookedAt < ReactionSeconds) return new RunInput { Move = _heading };
            _lookedAt = _run.Clock;
            float2 radish = _player.Radish.Position.xz;
            _toGoal = TowardsGoal(radish);
            float bestScore = float.MinValue;
            float2 best = _heading;
            for (int i = 0; i < Directions; i++)
            {
                math.sincos(i * math.PI2 / Directions, out float s, out float c);
                var direction = new float2(c, s);
                float score = Score(radish, direction);
                if (score <= bestScore) continue;
                bestScore = score;
                best = direction;
            }
            _heading = best;

            int close = 0;
            float nearest = float.MaxValue;
            for (int i = 0; i < _run.Swarm.Count; i++)
            {
                float distance = math.distance(_run.Swarm.Positions[i], radish);
                nearest = math.min(nearest, distance);
                if (distance < 5f) close++;
            }
            if (Digs && (_player.DigDepth > 0f || close >= 8 && _player.ThumpCharge >= 1f)) return new RunInput { Move = best, Dig = true };
            if (Grazes && nearest > GrazingRoom) return default;
            if (Rests)
            {
                bool boss = _run.Boss != null && !_run.BossBeaten;
                float room = boss ? math.min(nearest, math.distance(_run.Boss.Position, radish) - _run.Boss.Radius) : nearest;
                _resting = _player.Hearts < _player.MaxHearts && room > (_resting ? TooClose : GrazingRoom) && !(boss && _run.Boss.RingRadius > 0f);
                if (_resting) return default;
            }
            if (Twists && _twist == 0 && close >= 5 && _player.Radish.Grounded) _twist = 12;
            if (_twist > 0)
            {
                // Down for a jump, up, then down again in the air.
                _twist--;
                return new RunInput { Move = best, ButtonHeld = _twist > 8 || _twist < 3 };
            }

            bool jump = _run.Boss != null && _run.Boss.RingRadius > 0f
                        && math.abs(math.distance(radish, _run.Boss.RingCentre) - _run.Boss.RingRadius - 2.2f) < 0.6f;
            if (UsesButtons && jump && _press == 0 && _player.Radish.Grounded) _press = 3;
            _press = math.max(0, _press - 1);
            return new RunInput { Move = best, ButtonHeld = _press > 0, Thump = UsesButtons && !Digs && close >= 8 };
        }

        private bool SeekingGate => !_run.GateOpen && _run.Clock > SeekGateAt;

        /// <summary>Which way to walk, round rocks and walls, to whatever is wanted most.</summary>
        private float2 TowardsGoal(float2 radish)
        {
            float2 goal = SeekingGate ? _run.Gate : FriendInNeed(radish) ?? NearestTreat(radish);
            if (_path.CellAt(goal) != _aimedAt)
            {
                _aimedAt = _path.CellAt(goal);
                _path.Aim(goal).Run();
            }
            return _path.DirectionFrom(radish, goal);
        }

        private float2? FriendInNeed(float2 radish)
        {
            float2? nearest = null;
            foreach (RunPlayer friend in _run.Players)
                if (friend.IsDown && !friend.HasLeft && (nearest == null || math.distance(friend.Radish.Position.xz, radish) < math.distance(nearest.Value, radish)))
                    nearest = friend.Radish.Position.xz;
            return nearest;
        }

        private float2 NearestTreat(float2 radish)
        {
            float2 nearest = radish;
            float best = 40f;
            foreach (Crumb crumb in _run.Crumbs)
            {
                float distance = math.distance(crumb.Position, radish);
                if (distance >= best) continue;
                best = distance;
                nearest = crumb.Position;
            }

            // Chests are worth a longer walk.
            for (int i = 0; i < _run.Map.Chests.Length; i++)
            {
                float distance = math.distance(_run.Map.Chests[i], radish) * 0.5f;
                if (_run.IsChestOpen(i) || distance >= best) continue;
                best = distance;
                nearest = _run.Map.Chests[i];
            }
            return nearest;
        }

        private float Score(float2 radish, float2 direction)
        {
            float score = math.dot(direction, _heading) * 0.3f;
            float2 near = radish + direction * Speed * 0.35f;
            float2 far = radish + direction * Speed * 0.9f;
            for (int i = 0; i < _run.Swarm.Count; i++)
            {
                float2 enemy = _run.Swarm.Positions[i];
                float toNear = math.distancesq(enemy, near), toFar = math.distancesq(enemy, far);
                if (toNear < 36f) score -= 3f / (toNear + 0.4f);
                if (toFar < 36f) score -= 2f / (toFar + 0.6f);

                // Step out of a charge sideways, never along it.
                EnemyMood mood = _run.Swarm.Moods[i];
                float distance = math.distance(enemy, radish);
                if ((mood == EnemyMood.WindUp || mood == EnemyMood.Charge) && distance < 13f)
                    score -= math.abs(math.dot(direction, (enemy - radish) / math.max(distance, 0.1f))) * 2.5f;
            }

            foreach (Patch patch in _run.Patches)
            {
                PatchStats left = _run.WhatIs(patch);
                float distance = math.min(math.distance(patch.Place, near), math.distance(patch.Place, far));
                if (distance < left.Radius + 0.4f) score -= left.Hurts ? 4f : 1.5f;
            }

            foreach (Crumb crumb in _run.Crumbs)
            {
                float distance = math.distance(crumb.Position, far);
                if (distance < 14f) score += 0.12f * math.sqrt(crumb.Worth) * (1f - distance / 14f);
            }

            if (_run.Boss != null && !_run.BossBeaten)
            {
                float distance = math.distance(_run.Boss.Position, far);
                if (distance < 7f) score -= (7f - distance) * 0.8f;
                if (distance > 12f) score -= (distance - 12f) * 0.1f;

                float2 toBoss = _run.Boss.Position - radish;
                if (_run.Boss.IsRushing && math.length(toBoss) < 20f)
                    score -= math.abs(math.dot(direction, math.normalizesafe(toBoss))) * 4f;
            }

            score += math.dot(direction, _toGoal) * (SeekingGate ? 2.5f : 0.6f);

            float edge = _ground.HalfSize - 14f - math.cmax(math.abs(far));
            // Keep off the fence, unless the way to something good runs along it.
            if (edge < 0f && math.dot(direction, _toGoal) < 0.7f) score += edge * 0.8f;
            // The way to the gate never leads up a wall, however close the walls are.
            bool onTheWay = SeekingGate && math.dot(direction, _toGoal) > 0.7f;
            if (!onTheWay && math.length(_ground.Gradient(near)) > 1f) score -= 4f;
            return score;
        }
    }
}
#endif
