using Unity.Mathematics;

namespace RadishRampage
{
    /// <summary>
    /// Something that hurts or shoves whatever stands in it this frame. Everything Radish does to the
    /// crowd is one of these, whichever weapon or move it came from.
    /// </summary>
    public struct HitCircle
    {
        public float2 Centre;
        public float Radius;
        public float Damage;
        /// <summary>Speed given to whatever is hit. Outwards, unless <see cref="PushDirection"/> is set.</summary>
        public float Push;
        public float2 PushDirection;
        public float Stun;
        /// <summary>Which weapon or move this is, from 0 up to <see cref="Swarm.Sources"/>.</summary>
        public int Source;
        /// <summary>
        /// Rises with every new swing or pass. A source hits an enemy only with a serial newer than the
        /// last one that hit it, so a circle that lingers for many frames still hits once.
        /// </summary>
        public int Serial;
        /// <summary>Thrown, planted or carried, and not something Radish does herself. Only these stop at a shield.</summary>
        public bool FromWeapon;
        /// <summary>Stop after this many enemies. 0 means no limit.</summary>
        public int MaxHits;
    }

    public struct Defeat
    {
        public int Index;
        public int Kind;
        public float2 Position;
    }
}
