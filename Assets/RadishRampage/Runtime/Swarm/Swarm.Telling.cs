using System;
using System.IO;
using Unity.Mathematics;

namespace RadishRampage
{
    // What a friend's phone has to know about the crowd: see Run.Telling. About 16 bytes for each vegetable.
    public sealed partial class Swarm
    {
        private const int MoodShift = 6;
        // Nothing is ever thrown faster than this. A message that says so would keep the phone busy for minutes.
        private const float FastestTold = 32f;
        private const float LongestTold = 5f;
        private const float LongestHurt = 0.2f;
        // Nearer than this, a vegetable is on its way to where it should be. Further off, it is another one or was thrown.
        private const float Nudged = 1.5f;
        // Nobody is knocked this far between two messages, so beyond it a vegetable has come up somewhere new.
        private const float Elsewhere = 10f;

        // Only on a friend's phone: how each vegetable was shown before the latest message, by name.
        private Shown[] _shown;

        private struct Shown
        {
            public bool IsThere;
            public byte Kind;
            public float2 Place;
            public float Turned;
            public float Heading;
            public float Age;
        }

        internal void Tell(BinaryWriter to, float halfSize)
        {
            to.Write((ushort)Count);
            for (int i = 0; i < Count; i++)
            {
                to.Write((byte)(_kinds[i] | (int)_moods[i] << MoodShift));
                to.WritePlace(_positions[i], halfSize);
                to.Write(_names[i]);
                to.WriteHalf(_velocities[i]);
                to.WriteShare(_stun[i], LongestTold);
                to.WriteShare(_hurt[i], LongestHurt);
                to.WriteShare(_moodLeft[i], LongestTold);
                to.WriteShare(math.atan2(_chargeDirections[i].x, _chargeDirections[i].y) + math.PI, math.PI2);
            }
        }

        /// <summary>
        /// Takes on the host's crowd, in the host's order. This one has been walking on by itself, so whoever is a little
        /// way off is still drawn where it was, and slips over to where it should be.
        /// </summary>
        /// <param name="late">How long ago this was true, in seconds.</param>
        internal void Hear(BinaryReader from, float halfSize, float late)
        {
            _shown ??= new Shown[Capacity];
            Array.Clear(_shown, 0, Capacity);
            for (int i = 0; i < Count; i++) _shown[_names[i]] = new Shown { IsThere = true, Kind = _kinds[i], Place = _positions[i] + _slips[i], Turned = _moodLeft[i], Heading = _headings[i], Age = _ages[i] };

            int count = from.ReadUInt16();
            // Arrays like these are not checked in a real game, so this is.
            if (count > Capacity) throw new InvalidDataException();
            for (int i = 0; i < count; i++)
            {
                int about = from.ReadByte(), kind = about & (1 << MoodShift) - 1;
                float2 place = from.ReadPlace(halfSize);
                ushort name = from.ReadUInt16();
                if (kind >= _stats.Length || name >= Capacity) throw new InvalidDataException();
                _velocities[i] = math.clamp(from.ReadHalf2(), -FastestTold, FastestTold);
                place = math.clamp(place + _velocities[i] * late, -halfSize, halfSize);
                Shown shown = _shown[name];
                bool same = shown.IsThere && shown.Kind == kind && math.distance(shown.Place, place) < Nudged;
                _positions[i] = place;
                _slips[i] = same ? shown.Place - place : float2.zero;
                _headings[i] = same ? shown.Heading : float.NaN;
                _names[i] = name;
                _kinds[i] = (byte)kind;
                _moods[i] = (EnemyMood)(about >> MoodShift);
                _stun[i] = from.ReadShare(LongestTold);
                _hurt[i] = from.ReadShare(LongestHurt);
                bool known = shown.IsThere && shown.Kind == kind && math.distance(shown.Place, place) < Elsewhere;
                _ages[i] = known ? shown.Age : _stun[i] > 0f ? SproutSeconds : 0f;
                float moodLeft = from.ReadShare(LongestTold);
                // For a roller this is how far round it has turned, which nobody else needs to agree with.
                _moodLeft[i] = same && _stats[kind].Trick == EnemyTrick.Roll ? shown.Turned : moodLeft;
                math.sincos(from.ReadShare(math.PI2) - math.PI, out float s, out float c);
                _chargeDirections[i] = new float2(s, c);
                _health[i] = 1f;
            }
            Count = count;
        }
    }
}
