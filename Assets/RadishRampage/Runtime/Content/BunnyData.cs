using UnityEngine;

namespace RadishRampage
{
    /// <summary>A bunny to play as. Looks only: they all move, fight and find things alike.</summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Bunny")]
    public sealed class BunnyData : ScriptableObject
    {
        [Tooltip("Shown on the title screen, and when they flop.")] public string Title;
        public BunnyBody Body;
    }
}
