using UnityEngine;

namespace RadishRampage
{
    /// <summary>A bunny to play as. They look different, and each is best at one thing.</summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Bunny")]
    public sealed class BunnyData : ScriptableObject
    {
        [Tooltip("Shown on the title screen, and when they flop.")] public string Title;
        public BunnyBody Body;
        [Tooltip("Their face, for the list of best runs.")] public Texture2D Icon;
        public BunnyAbility Ability;
    }
}
