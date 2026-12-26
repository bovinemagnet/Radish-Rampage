using System;
using System.Collections.Generic;
using System.IO;
using Unity.Mathematics;

namespace RadishRampage
{
    public struct Crumb
    {
        public float2 Position;
        public float Height;
        public int Worth;
        /// <summary>Speed towards Radish, or 0 while it waits on the ground.</summary>
        public float Pull;
        /// <summary>Which mouth it is flying to.</summary>
        internal int To;
    }

    /// <summary>Somebody who eats crumbs.</summary>
    public struct Mouth
    {
        public float3 Radish;
        /// <summary>How near a crumb must be before it flies to her.</summary>
        public float Reach;
        /// <summary>Flopped, or not playing any more. She eats nothing.</summary>
        public bool IsShut;
    }

    /// <summary>The crumbs that defeated vegetables drop. They fly to Radish when she comes close.</summary>
    public sealed class CrumbField
    {
        private const int Most = 400;
        private const float RestHeight = 0.35f;
        private const float FirstPull = 6f;
        private const float PullGain = 45f;
        private const float EatDistance = 0.7f;

        private readonly List<Crumb> _crumbs = new List<Crumb>(Most);

        public IReadOnlyList<Crumb> Crumbs => _crumbs;

        public void Drop(in HeightField ground, float2 position, int worth)
        {
            if (_crumbs.Count == Most)
            {
                // Too many lying about: make an old one worth more instead, so none are lost.
                Crumb oldest = _crumbs[0];
                oldest.Worth += worth;
                _crumbs[0] = oldest;
                return;
            }
            _crumbs.Add(new Crumb { Position = position, Height = ground.Height(position) + RestHeight, Worth = worth });
        }

        /// <summary>Moves the crumbs and returns what was eaten, by all of them together.</summary>
        public int Step(ReadOnlySpan<Mouth> mouths, float dt)
        {
            int eaten = 0;
            for (int i = _crumbs.Count - 1; i >= 0; i--)
            {
                Crumb crumb = _crumbs[i];
                if (crumb.Pull <= 0f || mouths[crumb.To].IsShut)
                {
                    bool flies = crumb.Pull > 0f;
                    int to = Nearest(mouths, crumb.Position, flies);
                    if (to < 0) continue;
                    crumb.To = to;
                    if (!flies) crumb.Pull = FirstPull;
                }
                float3 mouth = mouths[crumb.To].Radish + new float3(0f, 0.6f, 0f);

                crumb.Pull += PullGain * dt;
                float3 at = new float3(crumb.Position.x, crumb.Height, crumb.Position.y);
                float3 toMouth = mouth - at;
                float distance = math.length(toMouth);
                float step = crumb.Pull * dt;
                if (distance <= EatDistance + step)
                {
                    eaten += crumb.Worth;
                    _crumbs.RemoveAt(i);
                    continue;
                }

                at += toMouth / distance * step;
                crumb.Position = at.xz;
                crumb.Height = at.y;
                _crumbs[i] = crumb;
            }
            return eaten;
        }

        /// <summary>Who is nearest and near enough, or -1. A crumb that already flies goes on to the nearest, however far.</summary>
        private static int Nearest(ReadOnlySpan<Mouth> mouths, float2 crumb, bool flies)
        {
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < mouths.Length; i++)
            {
                float distance = math.distancesq(crumb, mouths[i].Radish.xz);
                if (mouths[i].IsShut || distance >= best || !flies && distance > mouths[i].Reach * mouths[i].Reach) continue;
                best = distance;
                nearest = i;
            }
            return nearest;
        }

        /// <summary>For a friend's phone: see Run.Telling.</summary>
        internal void Tell(BinaryWriter to, float halfSize)
        {
            to.Write((ushort)_crumbs.Count);
            foreach (Crumb crumb in _crumbs)
            {
                bool flies = crumb.Pull > 0f;
                to.Write((byte)(flies ? crumb.To + 1 : 0));
                to.WritePlace(crumb.Position, halfSize);
                to.Write((ushort)math.min(crumb.Worth, ushort.MaxValue));
                if (!flies) continue;
                to.WriteHalf(crumb.Height);
                to.WriteHalf(crumb.Pull);
            }
        }

        internal void Hear(BinaryReader from, in HeightField ground, int players)
        {
            _crumbs.Clear();
            for (int count = from.ReadUInt16(); count > 0; count--)
            {
                int to = from.ReadByte();
                if (to > players) throw new InvalidDataException();
                var crumb = new Crumb { Position = from.ReadPlace(ground.HalfSize), Worth = from.ReadUInt16(), To = math.max(0, to - 1) };
                crumb.Height = to > 0 ? from.ReadHalf() : ground.Height(crumb.Position) + RestHeight;
                if (to > 0) crumb.Pull = from.ReadHalf();
                _crumbs.Add(crumb);
            }
        }

        /// <summary>Sends every crumb to whoever is nearest.</summary>
        public void PullAll(ReadOnlySpan<Mouth> mouths)
        {
            for (int i = 0; i < _crumbs.Count; i++)
            {
                Crumb crumb = _crumbs[i];
                if (crumb.Pull <= 0f) crumb.To = math.max(0, Nearest(mouths, crumb.Position, true));
                crumb.Pull = math.max(crumb.Pull, FirstPull);
                _crumbs[i] = crumb;
            }
        }
    }
}
