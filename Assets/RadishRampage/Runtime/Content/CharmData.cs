using UnityEngine;

namespace RadishRampage
{
    /// <summary>What a charm makes better.</summary>
    public enum CharmStat
    {
        /// <summary>Weapons fire faster. Amount is a share: 0.15 is 15% more shots.</summary>
        FireRate,
        /// <summary>Higher binky. Amount is a share of the take-off speed.</summary>
        Binky,
        /// <summary>More hearts. Amount is whole hearts.</summary>
        Hearts,
        /// <summary>Better finds in crates. Amount is percentage points.</summary>
        ChestLuck,
        /// <summary>Collects crumbs from further away. Amount is a share of the distance.</summary>
        PickUp,
        /// <summary>Bigger attacks. Amount is a share of the width.</summary>
        Size,
        /// <summary>More of everything thrown. Amount is how many more each time: 0.4 is two more in every five throws.</summary>
        Extra,
        /// <summary>Faster, longer slides that knock enemies over. Amount is a share.</summary>
        Slide,
        /// <summary>More enemies, and so more crumbs. Amount is a share of the crowd.</summary>
        Crowd,
        /// <summary>Gets back up once a run. Amount is hearts, on top of the first.</summary>
        Snooze
    }

    [CreateAssetMenu(menuName = "Radish Rampage/Charm")]
    public sealed class CharmData : ScriptableObject
    {
        public string Title;
        [TextArea] public string Blurb;
        public Texture2D Icon;
        [Tooltip("Clover it costs in the Burrow. 0 means Radish has it from the start.")] public int Price;
        [Tooltip("Comes with the full game. Until then the Burrow never shows it, and family seeds always leave it out.")] public bool FullGame;
        public CharmStat Stat;
        public float AmountPerLevel;
    }
}
