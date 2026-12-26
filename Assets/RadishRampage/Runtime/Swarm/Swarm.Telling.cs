using System.IO;
using Unity.Mathematics;

namespace RadishRampage
{
    // What a friend's phone has to know about the crowd: see Run.Telling. About 12 bytes for each vegetable.
    public sealed partial class Swarm
    {
        private const int MoodShift = 6;
        private const float FastestTold = 32f;
        private const float LongestTold = 5f;
        private const float LongestHurt = 0.2f;
        // Nearer than this, a vegetable is on its way to where it should be. Further off, it is another one or was thrown.
        private const float Nudged = 1.5f;

        internal void Tell(BinaryWriter to, float halfSize)
        {
            to.Write((ushort)Count);
            for (int i = 0; i < Count; i++)
            {
                to.Write((byte)(_kinds[i] | (int)_moods[i] << MoodShift));
                to.WritePlace(_positions[i], halfSize);
                float2 speed = math.clamp(_velocities[i] / FastestTold, -1f, 1f) * sbyte.MaxValue;
                to.Write((sbyte)math.round(speed.x));
                to.Write((sbyte)math.round(speed.y));
                to.WriteShare(_stun[i], LongestTold);
                to.WriteShare(_hurt[i], LongestHurt);
                to.WriteShare(_moodLeft[i], LongestTold);
                to.WriteShare(math.atan2(_chargeDirections[i].x, _chargeDirections[i].y) + math.PI, math.PI2);
            }
        }

        /// <summary>
        /// Takes on the host's crowd, in the host's order. This one has been walking on by itself, so whoever is only
        /// a little way off is moved half way there and does not jump.
        /// </summary>
        internal void Hear(BinaryReader from, float halfSize)
        {
            int before = Count, count = from.ReadUInt16();
            // Arrays like these are not checked in a real game, so this is.
            if (count > Capacity) throw new InvalidDataException();
            for (int i = 0; i < count; i++)
            {
                int about = from.ReadByte(), kind = about & (1 << MoodShift) - 1;
                if (kind >= _stats.Length) throw new InvalidDataException();
                float2 place = from.ReadPlace(halfSize);
                bool same = i < before && _kinds[i] == kind;
                _positions[i] = same && math.distance(_positions[i], place) < Nudged ? math.lerp(_positions[i], place, 0.5f) : place;
                _kinds[i] = (byte)kind;
                _moods[i] = (EnemyMood)(about >> MoodShift);
                _velocities[i] = new float2(from.ReadSByte(), from.ReadSByte()) / sbyte.MaxValue * FastestTold;
                _stun[i] = from.ReadShare(LongestTold);
                _hurt[i] = from.ReadShare(LongestHurt);
                float moodLeft = from.ReadShare(LongestTold);
                // For a roller this is how far round it has turned, which nobody else needs to agree with.
                if (!same || _stats[kind].Trick != EnemyTrick.Roll) _moodLeft[i] = moodLeft;
                math.sincos(from.ReadShare(math.PI2) - math.PI, out float s, out float c);
                _chargeDirections[i] = new float2(s, c);
                _health[i] = 1f;
            }
            Count = count;
        }
    }
}
