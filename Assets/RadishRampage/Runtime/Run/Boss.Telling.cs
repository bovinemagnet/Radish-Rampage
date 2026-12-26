using System.IO;
using Unity.Mathematics;

namespace RadishRampage
{
    // What a friend's phone has to know about the boss: see Run.Telling.
    public sealed partial class Boss
    {
        // A boss that is further off than this has not walked there.
        private const float Nudged = 4f;
        // Words come further apart than this. A message that says otherwise would make a boss walk faster than sound.
        private const float ShortestGap = 1f / 30f;

        private float2 _heardAt;
        private float2 _drift;
        private float _heardOf;

        internal void Tell(BinaryWriter to)
        {
            to.WriteExact(Position);
            to.WriteExact(Heading);
            to.Write(Air);
            to.Write(Health);
            to.Write((byte)Mood);
            to.Write(MoodLeft);
            to.Write((byte)_move);
            to.Write((byte)Done);
            to.WriteExact(RingCentre);
            to.Write(RingRadius);
            to.Write((byte)_ringSpent);
        }

        /// <param name="clock">What the run's clock said when this was true.</param>
        internal void Hear(BinaryReader from, float halfSize, float clock)
        {
            float2 place = from.ReadPair();
            Wire.MustBeIn(place, halfSize);
            bool walked = math.distance(place, _heardAt) < Nudged;
            _drift = walked ? (place - _heardAt) / math.max(clock - _heardOf, ShortestGap) : float2.zero;
            _heardAt = place;
            _heardOf = clock;
            Position = math.distance(place, Position) < Nudged ? math.lerp(Position, place, 0.5f) : place;
            Heading = from.ReadPair();
            Air = from.ReadNumber();
            Health = from.ReadNumber();
            Mood = (BossMood)from.ReadByte();
            MoodLeft = from.ReadNumber();
            _move = from.ReadByte();
            if (_move >= _stats.Moves.Length) throw new InvalidDataException();
            Done = from.ReadByte();
            RingCentre = from.ReadPair();
            RingRadius = from.ReadNumber();
            _ringSpent = from.ReadByte();
        }

        /// <summary>Carries on the way it was going. Only the host's boss makes up its mind.</summary>
        internal void Drift(float dt)
        {
            if (Mood == BossMood.Defeated) return;
            Position += _drift * dt;
            MoodLeft = math.max(0f, MoodLeft - dt);
            if (Mood == BossMood.Act && Move.Trick == BossTrick.Leap) Air = LeapHeight(math.saturate(1f - MoodLeft / Move.Seconds));
            if (RingRadius > 0f) RingRadius += _stats.RingSpeed * dt;
        }
    }
}
