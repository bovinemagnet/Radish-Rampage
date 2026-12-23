using UnityEngine;

namespace RadishRampage
{
    [CreateAssetMenu(menuName = "Radish Rampage/Enemy")]
    public sealed class EnemyData : ScriptableObject
    {
        public string Title;
        public Mesh Mesh;
        [Tooltip("Colour of the salad it bursts into.")] public Color Salad = Color.green;
        public EnemyStats Stats = EnemyStats.Plain;
        [Tooltip("What its two halves are, if it splits. A half cannot split again.")] public EnemyData SplitsInto;
        [Tooltip("How common it is, compared with the others.")] public int Weight = 10;
        [Tooltip("Share of the run that passes before it appears. 0 is from the start.")] [Range(0f, 1f)] public float FirstSeen;
    }
}
