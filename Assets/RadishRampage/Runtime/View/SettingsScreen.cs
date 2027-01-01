using System;
using System.Collections.Generic;
using RadishRampage.Rules;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>Everything a player can change. Each button moves on to its next choice when tapped, and counts at once.</summary>
    public sealed class SettingsScreen
    {
        private readonly RunDriver _driver;
        private readonly List<Action> _show = new List<Action>();

        public SettingsScreen(VisualElement screen, RunDriver driver)
        {
            _driver = driver;
            Settings settings = driver.Settings;
            VisualElement left = screen.Q("settings-left"), right = screen.Q("settings-right");

            AddHeading(left, "Want some help?");
            AddHelp(left, "more-hearts", $"{driver.Content.Tuning.AssistHearts} more hearts", Assists.ExtraHearts);
            AddHelp(left, "slower", "Slower vegetables", Assists.SlowerEnemies);
            AddHelp(left, "jump-for-me", "Jump the rings for me", Assists.AutoJump);
            AddHeading(left, "Sound");
            Add(left, "volume", "Noises", 100, () => settings.VolumePercent, value => settings.VolumePercent = value,
                (100, "Loud"), (35, "Quiet"), (0, "Off"));
            Add(left, "music", "Music", 100, () => settings.MusicPercent, value => settings.MusicPercent = value,
                (100, "Loud"), (35, "Quiet"), (0, "Off"));

            TunnelRules usual = driver.Content.Tuning.Tunnels;
            AddHeading(right, "Tunnels");
            AddTunnel(right, "tunnel-after", "Old tunnels", (int)usual.After, rules => (int)rules.After,
                (rules, value) => { rules.After = (TunnelEnd)value; return rules; },
                ((int)TunnelEnd.FillsIn, "Fill in"), ((int)TunnelEnd.CavesIn, "Cave in"));
            AddTunnel(right, "tunnel-most", "How many in a run", usual.MostInARun, rules => rules.MostInARun,
                (rules, value) => { rules.MostInARun = value; return rules; },
                (TunnelRules.NoLimit, "No limit"), (10, "10"), (5, "5"), (3, "3"), (0, "None"));
            AddTunnel(right, "tunnel-length", "Length", usual.LengthPercent, rules => rules.LengthPercent,
                (rules, value) => { rules.LengthPercent = value; return rules; },
                (50, "Short"), (100, "Normal"), (150, "Long"));

            // A computer has no buttons on the screen, and a phone has no mouse.
            if (Desk.Is)
            {
                AddHeading(right, "Mouse");
                Add(right, "mouse-speed", "Looking round", 100, () => settings.MousePercent, value => settings.MousePercent = value,
                    (100, "Normal"), (160, "Fast"), (60, "Slow"));
                return;
            }
            AddHeading(right, "Buttons");
            Add(right, "hand", "On the", 0, () => settings.LeftHanded ? 1 : 0, value => settings.LeftHanded = value == 1,
                (0, "Right"), (1, "Left"));
            Add(right, "button-size", "Size", 100, () => settings.ButtonPercent, value => settings.ButtonPercent = value,
                (100, "Normal"), (125, "Big"), (80, "Small"));
        }

        public void Show()
        {
            foreach (Action show in _show) show();
        }

        private static void AddHeading(VisualElement column, string text)
        {
            var heading = new Label(text);
            heading.AddToClassList("settings-heading");
            column.Add(heading);
        }

        private void AddHelp(VisualElement column, string name, string label, Assists assist) =>
            Add(column, name, label, 0, () => (_driver.Settings.Assists & assist) != 0 ? 1 : 0, _ => _driver.Settings.Assists ^= assist, (0, "Off"), (1, "On"));

        private void AddTunnel(VisualElement column, string name, string label, int usual, Func<TunnelRules, int> get, Func<TunnelRules, int, TunnelRules> set, params (int value, string name)[] choices) =>
            Add(column, name, label, usual, () => get(_driver.Tunnels), value => _driver.Settings.Tunnels = set(_driver.Tunnels, value), choices);

        private void Add(VisualElement column, string name, string label, int usual, Func<int> get, Action<int> set, params (int value, string name)[] choices)
        {
            var button = new Button { name = name };
            button.AddToClassList("big-button");
            button.AddToClassList("setting");
            // The game's data may ask for something that is not in the list. Then it shows as a number.
            int Chosen() => Array.FindIndex(choices, choice => choice.value == get());
            button.clicked += () =>
            {
                set(choices[(Chosen() + 1) % choices.Length].value);
                _driver.KeepSettings();
                Show();
            };
            _show.Add(() =>
            {
                int chosen = Chosen();
                button.text = $"{label}:  {(chosen < 0 ? get().ToString() : choices[chosen].name)}";
                // Pink for whatever is not as it usually is, so that it is easy to put back.
                button.EnableInClassList("quiet-button", get() == usual);
            });
            column.Add(button);
        }
    }
}
