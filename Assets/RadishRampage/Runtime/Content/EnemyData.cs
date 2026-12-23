using System;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Something left lying on the ground that Radish should run round or hop over.</summary>
    [Serializable]
    public struct PatchStats
    {
        [Tooltip("How far it reaches, in metres. 0 for a vegetable that leaves nothing.")] public float Radius;
        [Tooltip("Seconds before it is gone.")] public float Seconds;
        [Tooltip("Seconds between one and the next, for a trail. 0 leaves a single one, where the vegetable bursts.")] public float Every;
        [Tooltip("How much of her speed Radish loses in it. 0.45 leaves her a little over half.")] [Range(0f, 0.8f)] public float Slows;
        [Tooltip("Costs a heart, like being touched.")] public bool Hurts;
        [Tooltip("One metre in radius and low, so that it never hides anybody.")] public Mesh Mesh;
        [Tooltip("How near Radish must be for the vegetable to throw it at where she is standing. 0 leaves it where the vegetable is.")] public float Throws;
        [Tooltip("Seconds in the air, which is how long she has to move. The other seconds start when it lands.")] public float Flight;
        [Tooltip("What flies through the air.")] public Mesh Thrown;
        [Tooltip("Shows where it will land. A flat ring, one metre in radius.")] public Mesh Mark;
    }

    [CreateAssetMenu(menuName = "Radish Rampage/Enemy")]
    public sealed class EnemyData : ScriptableObject
    {
        public string Title;
        public Mesh Mesh;
        [Tooltip("Colour of the salad it bursts into.")] public Color Salad = Color.green;
        public EnemyStats Stats = EnemyStats.Plain;
        [Tooltip("What its two halves are, if it splits. A half cannot split again.")] public EnemyData SplitsInto;
        public PatchStats Leaves;
        [Tooltip("How common it is, compared with the others.")] public int Weight = 10;
        [Tooltip("Share of the run that passes before it appears. 0 is from the start.")] [Range(0f, 1f)] public float FirstSeen;
    }
}
