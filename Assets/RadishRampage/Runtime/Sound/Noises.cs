using System.Collections.Generic;
using System.Linq;

namespace RadishRampage
{
    /// <summary>
    /// The name of every noise in the game. A weapon, vegetable or boss is called by its title, and the rest are
    /// here. A sound file with the same name is what plays.
    /// </summary>
    public static class Noises
    {
        public const string Binky = "Binky";
        public const string Twist = "Twist";
        public const string Thump = "Thump";
        public const string Dig = "Dig";
        /// <summary>Radish coming out of a tunnel.</summary>
        public const string PopUp = "Pop up";
        public const string CaveIn = "Cave in";
        public const string Plop = "Plop";
        /// <summary>A dropping or a dandelion going off.</summary>
        public const string Burst = "Burst";
        public const string Ouch = "Ouch";
        public const string Flop = "Flop";
        public const string Heart = "Heart";
        public const string LevelUp = "Level up";
        public const string Crate = "Crate";
        public const string Scarecrow = "Scarecrow";
        public const string Stampede = "Stampede";
        public const string BossBeaten = "Boss beaten";
        public const string Snooze = "Snooze";
        /// <summary>A weapon and a charm turning into something new.</summary>
        public const string Recipe = "Recipe";
        /// <summary>Radish running into an onion's cloud.</summary>
        public const string Sniff = "Sniff";
        /// <summary>Something thrown landing near her.</summary>
        public const string Splat = "Splat";
        /// <summary>A weapon stopped by a shield.</summary>
        public const string Clang = "Clang";
        public const string Button = "Button";

        public static readonly string[] Moments =
        {
            Binky, Twist, Thump, Dig, PopUp, CaveIn, Plop, Burst, Ouch, Flop, Heart, LevelUp, Crate, Scarecrow, Stampede, BossBeaten, Snooze, Recipe, Sniff, Splat, Clang, Button
        };

        /// <summary>Every noise that this content needs.</summary>
        public static IEnumerable<string> All(RunContent content)
        {
            foreach (string moment in Moments) yield return moment;
            foreach (WeaponData weapon in content.Weapons)
                if (weapon != null) yield return weapon.Title;
            foreach (RecipeData recipe in content.Recipes)
                if (recipe != null) yield return recipe.Title;
            foreach (EnemyData enemy in content.Enemies)
                if (enemy != null) yield return enemy.Title;
            foreach (BossData boss in content.Maps.SelectMany(map => map.Bosses))
                if (boss != null) yield return boss.Title;
        }
    }
}
