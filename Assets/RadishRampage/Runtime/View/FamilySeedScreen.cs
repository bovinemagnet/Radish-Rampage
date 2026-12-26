using System;
using System.Collections.Generic;
using RadishRampage.Rules;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>Four words to tap, so two phones can play the same garden, or find each other.</summary>
    internal sealed class FamilySeedScreen
    {
        private readonly List<int> _picked = new List<int>();
        private readonly VisualElement _slots;
        private readonly Button _play, _undo;

        public FamilySeedScreen(VisualElement root, Action<ulong> play)
        {
            _slots = root.Q("seed-slots");
            _play = root.Q<Button>("seed-play");
            _undo = root.Q<Button>("seed-undo");
            VisualElement words = root.Q("seed-words");
            for (int i = 0; i < FamilySeed.Words.Length; i++)
            {
                int word = i;
                var button = new Button(() => Pick(word)) { name = FamilySeed.Words[i], text = FamilySeed.Words[i] };
                button.AddToClassList("word");
                words.Add(button);
            }
            for (int i = 0; i < FamilySeed.Length; i++)
            {
                var slot = new Label { pickingMode = PickingMode.Ignore };
                slot.AddToClassList("slot");
                _slots.Add(slot);
            }

            _play.clicked += () => play(FamilySeed.From(_picked.ToArray()));
            _undo.clicked += () =>
            {
                _picked.RemoveAt(_picked.Count - 1);
                Refresh();
            };
            // A friend's words cannot be guessed.
            if (root.Q<Button>("seed-surprise") is Button surprise) surprise.clicked += Surprise;
            Refresh();
        }

        private void Pick(int word)
        {
            if (_picked.Count == FamilySeed.Length) return;
            _picked.Add(word);
            Refresh();
        }

        private void Surprise()
        {
            var random = new SeededRandom((ulong)DateTime.UtcNow.Ticks, 0);
            _picked.Clear();
            while (_picked.Count < FamilySeed.Length) _picked.Add(random.NextInt(FamilySeed.Words.Length));
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < FamilySeed.Length; i++)
            {
                var slot = (Label)_slots[i];
                slot.text = i < _picked.Count ? FamilySeed.Words[_picked[i]] : "";
                slot.EnableInClassList("slot-full", i < _picked.Count);
            }
            _play.SetEnabled(_picked.Count == FamilySeed.Length);
            _undo.SetEnabled(_picked.Count > 0);
        }
    }
}
