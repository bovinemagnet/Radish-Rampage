using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>Who made the game, and behind that the notices of what other people made. The words are text files in Resources.</summary>
    public sealed class CreditsScreen
    {
        public const string Credits = "Credits", SmallPrint = "Small print";

        // What text editors like to put in by themselves. The game's font has only the plain ones.
        private static readonly (string pretty, string plain)[] Plain =
        {
            ("\r", ""), ("\t", " "), ("\u00a0", " "), ("‘", "'"), ("’", "'"), ("“", "\""), ("”", "\""), ("–", "-"), ("—", "-"), ("…", "...")
        };

        private readonly ScrollView _words;
        private readonly Button _more;
        private bool _smallPrintShown;

        public CreditsScreen(VisualElement screen)
        {
            _words = screen.Q<ScrollView>("credits-words");
            _more = screen.Q<Button>("credits-more");
            _more.clicked += () => Fill(!_smallPrintShown);
        }

        public void Show() => Fill(false);

        /// <summary>The words in groups. A blank line starts a new one.</summary>
        public static string[] Groups(string text)
        {
            foreach ((string pretty, string plain) in Plain) text = text.Replace(pretty, plain);
            return Regex.Split(text, @"\n\s*\n").Select(group => string.Join("\n", group.Split('\n').Select(line => line.Trim())).Trim()).Where(group => group.Length > 0).ToArray();
        }

        private void Fill(bool smallPrint)
        {
            _smallPrintShown = smallPrint;
            _more.text = smallPrint ? Credits : SmallPrint;
            _words.Clear();
            _words.scrollOffset = Vector2.zero;
            foreach (string group in Groups(Resources.Load<TextAsset>(smallPrint ? SmallPrint : Credits).text))
            {
                var block = new VisualElement { focusable = true };
                block.AddToClassList("credits-group");
                // A controller has no finger to drag with, so it walks through the words. A finger must not make them jump.
                block.RegisterCallback<FocusInEvent>(_ => _words.ScrollTo(block));
                block.RegisterCallback<PointerDownEvent>(press => block.focusController.IgnoreEvent(press));
                string[] lines = group.Split(new[] { '\n' }, 2);
                // The first line says what the rest did.
                if (!smallPrint && lines.Length > 1)
                {
                    block.Add(Text(lines[0], "credits-heading"));
                    block.Add(Text(lines[1], "credits-line"));
                }
                else block.Add(Text(group, smallPrint ? "small-print" : "credits-line"));
                _words.Add(block);
            }
        }

        private static Label Text(string text, string style)
        {
            // Plain letters only, so a < in a name or a notice is not taken for a tag.
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList(style);
            return label;
        }
    }
}
