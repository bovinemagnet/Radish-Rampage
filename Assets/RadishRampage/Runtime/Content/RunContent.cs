using System;
using System.Collections.Generic;
using System.Linq;
using RadishRampage.Rules;
using UnityEngine;

namespace RadishRampage
{
    [Serializable]
    public struct RunTuning
    {
        public int Hearts;
        [Tooltip("Hearts healed by every level-up.")] public int HeartsPerLevel;
        [Tooltip("Seconds of safety after being hit.")] public float SafeSeconds;
        public float PickUpRadius;
        [Tooltip("Defeats needed to charge a Thump.")] public int ThumpDefeats;
        public float ThumpRadius;
        public float ThumpDamage;
        public float ThumpStun;
        public float TwistRadius;
        public float TwistDamage;
        public float TwistPush;
        [Tooltip("Seconds of stillness before a Loaf starts to heal.")] public float LoafDelay;
        [Tooltip("Seconds of Loaf for each heart.")] public float LoafSecondsPerHeart;
        [Tooltip("Seconds in one spot before the vegetables start to dig their heels in.")] public float HeelsDelay;
        [Tooltip("Seconds after that until weapons no longer shove them at all.")] public float HeelsSeconds;
        public float ShrineRadius;
        [Tooltip("Seconds inside a shrine's ring before it wakes.")] public float ShrineSeconds;
        [Tooltip("Seconds of stillness before Radish starts to graze.")] public float GrazeDelay;
        [Tooltip("Seconds of grazing for each dropping.")] public float GrazeSeconds;
        [Tooltip("Droppings that can lie about at once. After that the oldest goes.")] public int MostDroppings;
        [Tooltip("How far a bursting dropping reaches.")] public float DroppingBlast;
        public float DroppingDamage;
        public float DroppingPush;
        [Tooltip("Seconds of digging before Radish is out of reach.")] public float DigInSeconds;
        [Tooltip("The longest she stays under.")] public float DigSeconds;
        [Tooltip("How fast she tunnels, in metres a second.")] public float DigSpeed;
        [Tooltip("What tunnels do until a player changes it in Settings. Most In A Run is -1 for no limit, and Length Percent is a share of Dig Seconds.")] public TunnelRules Tunnels;
        [Tooltip("Extra hearts for a player who asks for them.")] public int AssistHearts;
        [Tooltip("How fast time runs for enemies when a player asks for slower ones. 1 is normal.")] public float AssistEnemyPace;

        public static RunTuning Default => new RunTuning
        {
            Hearts = 5,
            HeartsPerLevel = 1,
            SafeSeconds = 1.5f,
            PickUpRadius = 4f,
            ThumpDefeats = 25,
            ThumpRadius = 8f,
            ThumpDamage = 25f,
            ThumpStun = 2.5f,
            TwistRadius = 3.5f,
            TwistDamage = 5f,
            TwistPush = 16f,
            LoafDelay = 2f,
            LoafSecondsPerHeart = 3f,
            HeelsDelay = 10f,
            HeelsSeconds = 10f,
            ShrineRadius = 3f,
            ShrineSeconds = 2f,
            GrazeDelay = 0.25f,
            GrazeSeconds = 0.5f,
            MostDroppings = 12,
            DroppingBlast = 2.6f,
            DroppingDamage = 14f,
            DroppingPush = 9f,
            DigInSeconds = 0.3f,
            DigSeconds = 2f,
            DigSpeed = 11f,
            Tunnels = new TunnelRules { After = TunnelEnd.FillsIn, MostInARun = TunnelRules.NoLimit, LengthPercent = 100 },
            AssistHearts = 5,
            AssistEnemyPace = 0.7f
        };
    }

    /// <summary>Everything a run is made of. Order matters: the first weapon is the starter.</summary>
    [CreateAssetMenu(menuName = "Radish Rampage/Run content")]
    public sealed class RunContent : ScriptableObject
    {
        public WeaponData[] Weapons;
        public CharmData[] Charms;
        [Tooltip("What a weapon at its best turns into when Radish has the right charm.")] public RecipeData[] Recipes;
        [Tooltip("Every vegetable in the game. A map says which of them grow on it.")] public EnemyData[] Enemies;
        [Tooltip("The map that everybody has.")] public MapData Map;
        [Tooltip("The maps that come with the full game.")] public MapData[] FullGameMaps;
        [Tooltip("Who can be played. Add new ones at the end, because a player's choice is kept by number.")] public BunnyData[] Bunnies;
        [Tooltip("What silly things can earn. The free game has them all.")] public HatData[] Hats;
        public RabbitTuning Rabbit = RabbitTuning.Default;
        public RunTuning Tuning = RunTuning.Default;

        public IEnumerable<MapData> Maps => FullGameMaps.Prepend(Map);
    }
}
