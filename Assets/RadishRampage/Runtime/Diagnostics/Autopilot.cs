#if UNITY_EDITOR || RADISH_BENCHMARK
using System;
using RadishRampage.Rules;
using UnityEngine;

namespace RadishRampage
{
    /// <summary>Lets <see cref="RunBot"/> play the real scene, cards and all, for captures and benchmarks.</summary>
    public sealed class Autopilot : MonoBehaviour
    {
        private const float CardSeconds = 1f;
        /// <summary>The build that puts the most on the screen.</summary>
        private static readonly string[] Busiest = { "Bee Escort", "Garden Gnome", "Wheelie Bin", "Extra Helping", "Giant Seeds", "Alarm Clock" };

        private RunDriver _driver;
        private float _choosing;

        /// <summary>Starts a run with the bot at the controls.</summary>
        /// <param name="fullBuild">Every weapon and charm at its best from the start.</param>
        public static Autopilot Begin(float length, bool fullBuild)
        {
            var pilot = new GameObject("Autopilot").AddComponent<Autopilot>();
            pilot._driver = FindAnyObjectByType<RunDriver>();
            pilot.Play(length, fullBuild);
            return pilot;
        }

        public void Play(float length, bool fullBuild)
        {
            _driver.Play(length);
            if (fullBuild) FillLoadout(_driver.Run.Loadout, _driver.Content, Busiest);
            _driver.Bot?.Dispose();
            _driver.Bot = new RunBot(_driver.Run) { SeekGateAt = length * 0.25f };
        }

        /// <summary>Fills every slot with things at their best.</summary>
        /// <param name="wanted">Titles to take first. Whatever is left over goes to the first things in the lists.</param>
        public static void FillLoadout(Loadout loadout, RunContent content, params string[] wanted)
        {
            for (int level = 0; level < Loadout.MaxLevel; level++)
            {
                for (int id = 0; id < content.Weapons.Length; id++)
                    if (Array.IndexOf(wanted, content.Weapons[id].Title) >= 0 && loadout.CanTake(ItemKind.Weapon, id)) loadout.Take(ItemKind.Weapon, id);
                for (int id = 0; id < content.Charms.Length; id++)
                    if (Array.IndexOf(wanted, content.Charms[id].Title) >= 0 && loadout.CanTake(ItemKind.Charm, id)) loadout.Take(ItemKind.Charm, id);
            }
            for (int level = 0; level < Loadout.MaxLevel; level++)
            {
                for (int id = 0; id < content.Weapons.Length; id++)
                    if (loadout.CanTake(ItemKind.Weapon, id)) loadout.Take(ItemKind.Weapon, id);
                for (int id = 0; id < content.Charms.Length; id++)
                    if (loadout.CanTake(ItemKind.Charm, id)) loadout.Take(ItemKind.Charm, id);
            }
        }

        private void Update()
        {
            if (_driver.Run.Phase == RunPhase.Won) _driver.Run.StayForStampede();
            _choosing = _driver.Run.Phase == RunPhase.Choosing ? _choosing + Time.unscaledDeltaTime : 0f;
            if (_choosing >= CardSeconds) _driver.Run.Choose(_driver.Bot.PickCard());
        }

        private void OnDestroy()
        {
            _driver.Bot.Dispose();
            _driver.Bot = null;
        }
    }
}
#endif
