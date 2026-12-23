using System.Collections.Generic;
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

        /// <summary>Moves the crumbs and returns what Radish ate.</summary>
        public int Step(float3 radish, float pickUpRadius, float dt)
        {
            int eaten = 0;
            float3 mouth = radish + new float3(0f, 0.6f, 0f);
            for (int i = _crumbs.Count - 1; i >= 0; i--)
            {
                Crumb crumb = _crumbs[i];
                if (crumb.Pull <= 0f)
                {
                    if (math.distancesq(crumb.Position, radish.xz) > pickUpRadius * pickUpRadius) continue;
                    crumb.Pull = FirstPull;
                }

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

        public void PullAll()
        {
            for (int i = 0; i < _crumbs.Count; i++)
            {
                Crumb crumb = _crumbs[i];
                crumb.Pull = math.max(crumb.Pull, FirstPull);
                _crumbs[i] = crumb;
            }
        }
    }
}
