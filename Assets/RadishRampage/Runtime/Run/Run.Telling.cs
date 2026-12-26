using System;
using System.IO;
using RadishRampage.Rules;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace RadishRampage
{
    // One phone, the host, plays the real run. The others each hold a copy, which this file keeps up to date.
    public sealed partial class Run
    {
        // A word that is later than this is not only late: the host has stood still.
        private const float LatestWord = 0.25f;
        // How much of being ahead of the host this phone gives up with each word from it, and how much of being behind it
        // makes up. The quickest words count for most, because they say best what the time is there.
        private const float FallsBack = 0.05f;
        private const float CatchesUp = 0.3f;

        private RunNews _heard;
        // On a copy: how far this phone has played on. It does not go back when a word from the host was slow to get here.
        private float _playedTo;

        /// <summary>
        /// True for a copy of a run that is played on another phone. It moves the bunny on this phone at once and lets
        /// everything else carry on the way it was going, until the next word from the host puts it all right.
        /// </summary>
        public bool IsCopy => _heard != null;

        /// <summary>True when the host has told of something that has not been shown yet.</summary>
        public bool HasNews => _heard != null && _heard.Any;

        /// <summary>Makes this a copy. Do it before the first step.</summary>
        public void FollowHost() => _heard = new RunNews(_players.Length);

        internal void GatherInto(RunNews news)
        {
            news.Events |= _events;
            foreach (Splat splat in _splats)
                if (news.Splats.Count < RunNews.MostSplats) news.Splats.Add(splat);
            foreach (RunPlayer player in _players) player.GatherInto(news.Players[player.Index]);
        }

        /// <summary>Writes everything that a friend's phone has to know, and all the news since the last time.</summary>
        public void Tell(BinaryWriter to, RunNews news)
        {
            to.Write(Clock);
            to.Write((byte)Phase);
            to.Write(Defeats);
            to.Write((ushort)_experience.Level);
            to.Write(_experience.Crumbs);
            to.Write((uint)news.Events);
            to.Write((byte)news.Splats.Count);
            foreach (Splat splat in news.Splats)
            {
                to.Write((sbyte)splat.Kind);
                to.WritePlace(splat.Position, _ground.HalfSize);
            }

            foreach (Dial dial in Dials.All) to.Write((ushort)Dials[dial]);
            to.Write((byte)Tunnels.After);
            to.Write(Tunnels.MostInARun);
            to.Write((ushort)Tunnels.LengthPercent);
            foreach (bool open in _chestsOpened) to.Write(open);
            foreach (float charge in _shrineCharge) to.WriteShare(charge, 1f);
            for (int source = 0; source < _bossDamage.Length; source++) to.Write(DamageFrom(source));

            to.Write(GateOpen);
            if (GateOpen)
            {
                to.Write(BossBeaten);
                to.Write(Boss.MaxHealth);
                Boss.Tell(to);
            }

            foreach (RunPlayer player in _players) player.Tell(to, news.Players[player.Index], _ground.HalfSize);

            to.Write((byte)_patches.Count);
            foreach (Patch patch in _patches)
            {
                to.Write((byte)patch.Kind);
                to.WritePlace(patch.Place, _ground.HalfSize);
                to.WritePlace(patch.From, _ground.HalfSize);
                to.WriteHalf(patch.Age);
            }
            _crumbs.Tell(to, _ground.HalfSize);
            _swarm.Tell(to, _ground.HalfSize);
        }

        /// <summary>
        /// Puts this copy right. Never in the middle of a step. False for a message that makes no sense, after which
        /// this copy is good for nothing.
        /// </summary>
        /// <param name="latest">What the clock can say by now at most. Clover is paid by the clock.</param>
        public bool Hear(BinaryReader from, float latest = float.MaxValue)
        {
            if (_running) throw new InvalidOperationException("Half way through a step");
            try
            {
                Read(from, latest);
                return true;
            }
            catch (Exception nonsense) when (Wire.IsNonsense(nonsense))
            {
                return false;
            }
        }

        private void Read(BinaryReader from, float latest)
        {
            float clock = from.ReadSingle();
            var phase = (RunPhase)from.ReadByte();
            int defeats = from.ReadInt32();
            // Written so that a clock which is no number at all is not believed either.
            if (!(clock >= 0f && clock <= latest) || phase > RunPhase.Over || defeats < 0) throw new InvalidDataException();
            float late = LatenessOf(clock, phase);
            Clock = clock;
            Phase = phase;
            Defeats = defeats;
            _experience = new Experience(from.ReadUInt16(), from.ReadInt32());
            _heard.Events |= (RunEvents)from.ReadUInt32();
            for (int count = from.ReadByte(); count > 0; count--)
            {
                var splat = new Splat { Kind = from.ReadSByte(), Position = from.ReadPlace(_ground.HalfSize) };
                if (splat.Kind < BossSplat || splat.Kind >= _content.Enemies.Length) throw new InvalidDataException();
                _heard.Splats.Add(splat);
            }

            foreach (Dial dial in Dials.All) Dials[dial] = from.ReadUInt16();
            Tunnels = new TunnelRules { After = (TunnelEnd)from.ReadByte(), MostInARun = from.ReadInt32(), LengthPercent = from.ReadUInt16() };
            for (int i = 0; i < _chestsOpened.Length; i++) _chestsOpened[i] = from.ReadBoolean();
            for (int i = 0; i < _shrineCharge.Length; i++) _shrineCharge[i] = from.ReadShare(1f);
            NativeArray<float> damage = _swarm.DamageBySource;
            for (int source = 0; source < _bossDamage.Length; source++) damage[source] = from.ReadNumber();

            if (from.ReadBoolean())
            {
                BossBeaten = from.ReadBoolean();
                float mostHealth = from.ReadNumber();
                Boss ??= new Boss(BossKind.Stats, Gate, mostHealth, mostHealth);
                Boss.Hear(from, _ground.HalfSize, clock);
            }

            foreach (RunPlayer player in _players) player.Hear(from, _heard.Players[player.Index], _ground.HalfSize);

            _patches.Clear();
            for (int count = from.ReadByte(); count > 0; count--)
            {
                var patch = new Patch { Kind = from.ReadByte(), Place = from.ReadPlace(_ground.HalfSize), From = from.ReadPlace(_ground.HalfSize), Age = from.ReadHalf() };
                if (patch.Kind >= _leaves.Length) throw new InvalidDataException();
                _patches.Add(patch);
            }
            _crumbs.Hear(from, _ground, _players.Length);
            _swarm.Hear(from, _ground.HalfSize, late * EnemyPace);
            if (late != 0f) Drift(late);
            Me.CatchUp();
        }

        /// <summary>
        /// How long ago the host's word was true, or a little less than nothing while this phone is behind. Whatever moves
        /// is moved on by that much, so that nothing jumps whenever a word takes longer or shorter than the one before.
        /// </summary>
        private float LatenessOf(float clock, RunPhase phase)
        {
            float late = _playedTo - clock;
            late = phase != RunPhase.Playing || math.abs(late) > LatestWord ? 0f : late * (1f - (late > 0f ? FallsBack : CatchesUp));
            _playedTo = clock + late;
            return late;
        }

        /// <summary>Lets everything but the crowd and this phone's own bunny carry on the way it was going.</summary>
        private void Drift(float dt)
        {
            foreach (RunPlayer player in _players)
                if (!player.HasLeft) player.Drift(dt);
            // Whatever is eaten here the host will count.
            _crumbs.Step(Mouths(), dt);
            Boss?.Drift(dt * EnemyPace);
            for (int i = _patches.Count - 1; i >= 0; i--)
            {
                Patch patch = _patches[i];
                patch.Age += dt;
                if (patch.Age < _leaves[patch.Kind].Flight + _leaves[patch.Kind].Seconds) _patches[i] = patch;
                else _patches.RemoveAt(i);
            }
        }

        private void BeginCopy(in RunInput input, float dt)
        {
            _events = _heard.Events;
            _splats.Clear();
            _splats.AddRange(_heard.Splats);
            foreach (RunPlayer player in _players) player.StartStep(_heard.Players[player.Index]);
            _heard.Clear();
            if (Phase != RunPhase.Playing) return;

            _running = true;
            _dt = dt;
            Clock += dt;
            _playedTo += dt;
            Me.Ask(input, dt);
            Me.Move();
            Drift(dt);
            foreach (RunPlayer player in _players) _swarm.Watch(player.Index, player.Prey);
            _step = _swarm.Schedule(_ground, Difficulty.SpeedScale(Clock, Length) * Dials.Share(Dial.VegetableSpeed), dt * EnemyPace);
            JobHandle.ScheduleBatchedJobs();
        }
    }
}
