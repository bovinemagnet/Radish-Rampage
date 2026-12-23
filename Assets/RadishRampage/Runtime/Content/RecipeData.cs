using UnityEngine;

namespace RadishRampage
{
    /// <summary>
    /// What a weapon turns into at its best level when Radish has the right charm as well. It is a weapon in its
    /// own right, so it can look, sound and behave quite differently. It has only the one level.
    /// </summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Recipe")]
    public sealed class RecipeData : WeaponData
    {
        [Tooltip("The weapon that turns into this. It must be at its best level.")] public WeaponData From;
        [Tooltip("The charm it needs. Any level will do, and Radish keeps it.")] public CharmData With;

        /// <summary>True when either half comes only with the full game.</summary>
        public bool NeedsFullGame => From.FullGame || With.FullGame;

        public override WeaponStats AtLevel(int level) => LevelOne;
    }
}
