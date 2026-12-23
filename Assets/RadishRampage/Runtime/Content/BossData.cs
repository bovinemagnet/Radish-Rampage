using System;
using UnityEngine;

namespace RadishRampage
{
    [Serializable]
    public struct BossStats
    {
        public float Health;
        public float Radius;
        public float Speed;
        public float StalkSeconds;
        [Tooltip("Warning before each attack.")] public float WindUpSeconds;
        public float SlamJumpSeconds;
        public float SlamReach;
        public float RingSpeed;
        public float RingReach;
        public float RollSpeed;
        public float RollSeconds;
        [Tooltip("Rest after an attack: the player's chance.")] public float DizzySeconds;
        public int Crumbs;
    }

    [CreateAssetMenu(menuName = "Radish Rampage/Boss")]
    public sealed class BossData : ScriptableObject
    {
        public string Title;
        public Mesh Mesh;
        public Color Salad = Color.green;
        public BossStats Stats;
    }
}
