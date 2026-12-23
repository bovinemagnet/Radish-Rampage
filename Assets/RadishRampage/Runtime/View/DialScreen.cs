using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>Sliders for the family to balance the game with. They are never in a build for the stores.</summary>
    public sealed class DialScreen
    {
#if UNITY_EDITOR || RADISH_SLIDERS
        public const bool Allowed = true;
#else
        public const bool Allowed = false;
#endif
        private const int Step = 10;

        private static readonly (Dial dial, string name)[] Names =
        {
            (Dial.HowMany, "How many vegetables"),
            (Dial.VegetableHealth, "How tough they are"),
            (Dial.VegetableSpeed, "How fast they are"),
            (Dial.BossHealth, "How tough the boss is"),
            (Dial.WeaponDamage, "How hard weapons hit"),
            (Dial.Crumbs, "How much crumbs are worth"),
            (Dial.RadishSpeed, "How fast Radish runs"),
            (Dial.BinkyHeight, "How high she binkies")
        };

        private readonly Dials _dials;
        private readonly Action[] _show = new Action[Names.Length];

        public DialScreen(VisualElement screen, Dials dials)
        {
            _dials = dials;
            VisualElement rows = screen.Q("dials");
            for (int i = 0; i < Names.Length; i++) rows.Add(Row(i));
            screen.Q<Button>("dials-reset").clicked += () =>
            {
                _dials.Reset();
                Show();
            };
            Show();
        }

        private void Show()
        {
            foreach (Action show in _show) show();
        }

        private VisualElement Row(int index)
        {
            (Dial dial, string name) = Names[index];
            var row = new VisualElement();
            row.AddToClassList("dial");
            var label = new Label();
            label.AddToClassList("dial-name");
            var slider = new SliderInt(Dials.Least, Dials.Most) { name = dial.ToString(), pageSize = Step };
            slider.AddToClassList("dial-slider");
            slider.RegisterValueChangedCallback(change =>
            {
                _dials[dial] = Mathf.RoundToInt((float)change.newValue / Step) * Step;
                _show[index]();
            });
            row.Add(label);
            row.Add(slider);

            _show[index] = () =>
            {
                label.text = $"{name}:  {_dials[dial]}%";
                // So that whatever has been changed is easy to spot, and to write down.
                label.EnableInClassList("dial-changed", _dials[dial] != Dials.Normal);
                slider.SetValueWithoutNotify(_dials[dial]);
            };
            return row;
        }
    }
}
