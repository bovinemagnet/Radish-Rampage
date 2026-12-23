using System;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>A bunny's model. It stands on its own origin and looks along +Z.</summary>
    public sealed class BunnyBody : MonoBehaviour
    {
        [Serializable]
        public struct Ear
        {
            public Transform Pivot;
            [Tooltip("In the pivot's own space. Turning back about it takes the tip of the ear backwards.")] public Vector3 Axis;
            [Tooltip("How much of the swing this part takes.")] public float Share;
        }

        public Ear[] Ears;
        [Tooltip("Where a hat stands. Empty until one is put on.")] public MeshFilter Hat;

        private Quaternion[] _rest;

        /// <summary>Swings the ears back by this many degrees from how they hang at rest.</summary>
        public void SwingEars(float degrees)
        {
            _rest ??= Array.ConvertAll(Ears, ear => ear.Pivot.localRotation);
            for (int i = 0; i < Ears.Length; i++)
                Ears[i].Pivot.localRotation = _rest[i] * Quaternion.AngleAxis(-degrees * Ears[i].Share, Ears[i].Axis);
        }
    }
}
