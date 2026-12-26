using System;
using System.Linq;
using RadishRampage.Rules;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>
    /// The one place where anything is sold, and where friends are let in over the internet. A sum comes first, every
    /// time. No other screen may mention the full game, and there is no way here from a run or its end.
    /// </summary>
    internal sealed class GrownUpsScreen
    {
        private readonly RunDriver _driver;
        private readonly VisualElement _gate, _offer, _farPage;
        private readonly Label _question, _typed, _gateHint, _offerTitle, _answer, _farLine;
        private readonly Button _buy, _restore, _far, _toFar;
        private GrownUpCheck _check;

        public GrownUpsScreen(VisualElement root, RunDriver driver)
        {
            _driver = driver;
            _gate = root.Q("gate");
            _offer = root.Q("offer");
            _question = root.Q<Label>("gate-question");
            _typed = root.Q<Label>("gate-typed");
            _gateHint = root.Q<Label>("gate-hint");
            _offerTitle = root.Q<Label>("offer-title");
            _answer = root.Q<Label>("offer-answer");
            _buy = root.Q<Button>("buy");
            _restore = root.Q<Button>("restore");

            VisualElement keys = root.Q("gate-keys");
            foreach (int digit in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 0 })
            {
                var key = new Button(() => Type(() => _check.Type(digit))) { name = $"key-{digit}", text = digit.ToString() };
                key.AddToClassList("word");
                key.AddToClassList("key");
                keys.Add(key);
            }
            root.Q<Button>("gate-undo").clicked += () => Type(() => _check.Undo());
            root.Q<Button>("gate-check").clicked += Check;

            WeaponData[] weapons = driver.Content.Weapons.Where(weapon => weapon.FullGame).ToArray();
            CharmData[] charms = driver.Content.Charms.Where(charm => charm.FullGame).ToArray();
            MapData[] maps = driver.Content.FullGameMaps;
            int bosses = driver.Content.Map.Bosses.Count(boss => boss.FullGame) + maps.Sum(map => map.Bosses.Length);
            root.Q<Label>("offer-what").text = $"{More(maps.Length, "map")}, {More(bosses, "boss", "es")}, {More(weapons.Length, "weapon")} and {More(charms.Length, "charm")}";
            VisualElement icons = root.Q("offer-icons");
            foreach (UnityEngine.Texture2D icon in weapons.Select(weapon => weapon.Icon).Concat(charms.Select(charm => charm.Icon)))
            {
                var picture = new VisualElement();
                picture.AddToClassList("offer-icon");
                picture.style.backgroundImage = icon;
                icons.Add(picture);
            }

            _farPage = root.Q("far");
            _farLine = root.Q<Label>("far-line");
            _toFar = root.Q<Button>("grown-ups-far");
            _toFar.clicked += () => Turn(_farPage);
            root.Q<Button>("far-back").clicked += () => Turn(_offer);
            _far = root.Q<Button>("far-friends");
            _far.clicked += () =>
            {
                _driver.Settings.FarFriends = !_driver.Settings.FarFriends;
                _driver.KeepSettings();
                ShowFar();
            };
            _buy.clicked += () => Ask(_driver.Shop.Buy, "Nothing was bought");
            _restore.clicked += () => Ask(_driver.Shop.Restore, "The shop has no record of it for this account");
        }

        private static string More(int count, string what, string plural = "s") => count == 1 ? $"another {what}" : $"{count} more {what}{plural}";

        /// <summary>Starts again from the sum.</summary>
        public void Open()
        {
            _check = new GrownUpCheck((ulong)DateTime.UtcNow.Ticks);
            _gateHint.text = "This page is for grown-ups. Do the sum to go in";
            Turn(_gate);
            ShowSum();
        }

        private void Turn(VisualElement page)
        {
            foreach (VisualElement one in new[] { _gate, _offer, _farPage }) one.style.display = one == page ? DisplayStyle.Flex : DisplayStyle.None;
            // A build that knows of no relay does not mention it.
            _toFar.style.display = page == _offer && OurRelay.Address != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (page == _farPage) ShowFar();
        }

        private void Type(Action change)
        {
            change();
            ShowSum();
        }

        private void ShowSum()
        {
            _question.text = _check.Question;
            _typed.text = _check.Typed;
        }

        private void Check()
        {
            if (!_check.Check())
            {
                _gateHint.text = "Not quite. Here is another one";
                ShowSum();
                return;
            }
            Turn(_offer);
            _answer.text = "";
            ShowOffer(false);
            (_driver.Burrow.HasFullGame ? _offer.Q<Button>("offer-done") : _buy).Focus();
        }

        private void ShowFar()
        {
            _farLine.text = $"The game then goes over the internet, through {OurRelay.Address.Host}. That sees the internet address of each home and when they play, but not what is in the game.";
            _far.text = $"Friends over the internet:  {(_driver.Settings.FarFriends ? "On" : "Off")}";
            _far.EnableInClassList("quiet-button", !_driver.Settings.FarFriends);
        }

        private void Ask(Action<Action<ShopAnswer>> question, string no)
        {
            _answer.text = "Asking the shop…";
            ShowOffer(true);
            question(answer =>
            {
                if (answer == ShopAnswer.Theirs) _driver.Burrow.HasFullGame = true;
                _answer.text = answer == ShopAnswer.Theirs ? "Thank you! It is all in the Burrow" : answer == ShopAnswer.NotTheirs ? no : "The shop cannot be reached. Try again later";
                ShowOffer(false);
            });
        }

        private void ShowOffer(bool waiting)
        {
            bool has = _driver.Burrow.HasFullGame;
            string price = _driver.Shop.Price;
            _offerTitle.text = has ? "You have the full game" : "The full game";
            _buy.text = price == null ? "Not on sale yet" : $"Unlock for {price}";
            _buy.style.display = _restore.style.display = has ? DisplayStyle.None : DisplayStyle.Flex;
            _buy.SetEnabled(!waiting && price != null);
            _restore.SetEnabled(!waiting);
        }
    }
}
