using System.Linq;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>The silly things that can earn a hat. Add new ones at the end.</summary>
    public enum Feat
    {
        /// <summary>Flop within this many seconds.</summary>
        FlopWithin,
        LeaveDroppings,
        DigTunnels,
        BeatABoss,
        MakeARecipe,
        ReachTheStampede
    }

    /// <summary>A hat to earn in one run and wear for ever. Looks only: a run does not know that it is there.</summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Hat")]
    public sealed class HatData : ScriptableObject
    {
        public string Title;
        [Tooltip("How to earn it, for whoever taps it in the Burrow too soon.")] public string Hint;
        public Feat Feat;
        [Tooltip("How many, or how many seconds. Beating a boss, making a recipe and reaching the Stampede do not use it.")] public int Goal;
        [Tooltip("Stands on its own origin, looking along +Z. Radish's head is about 0.75 wide.")] public Mesh Mesh;
        public Texture2D Icon;

        public bool EarnedIn(Run run) => Feat switch
        {
            Feat.FlopWithin => run.Hearts <= 0 && run.Clock < Goal,
            Feat.LeaveDroppings => run.DroppingsMade >= Goal,
            Feat.DigTunnels => run.TunnelsDug >= Goal,
            Feat.BeatABoss => run.BossBeaten,
            Feat.MakeARecipe => Enumerable.Range(0, run.Loadout.Weapons.Count).Any(slot => run.Weapon(slot) is RecipeData),
            _ => run.IsStampede
        };
    }
}
