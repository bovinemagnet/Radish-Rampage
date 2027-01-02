using System;
using System.Linq;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>The run display and every menu. Shows whichever one the run's state calls for.</summary>
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(100)]
    public sealed class RunScreens : MonoBehaviour
    {
        // Long enough that a thumb still mashing the jump button cannot choose a card.
        private const float CardLockSeconds = 0.4f;
        // Long enough to see the wheelbarrow set off.
        private const float FlopSeconds = 2f;
        // Long enough to see the boss fall asleep.
        private const float WinSeconds = 1.5f;
        // Digits are smaller than a fingertip, so a tap this near counts too.
        private const float ClockRoom = 44f;
        private const float BannerSeconds = 2.6f;
        // Whoever flops sooner than this is asked whether they would like some help.
        private const float EarlySeconds = 180f;
        private const Assists Help = Assists.ExtraHearts | Assists.SlowerEnemies;
        private static readonly Vector2Int Page = new Vector2Int(1280, 720), BigPage = new Vector2Int(1707, 960);
        // So many times a page, a window has dots enough for the big one.
        private const float BigFrom = 1.4f;

        private bool _toldToDig;

        [SerializeField] private RunDriver _driver;
        [SerializeField] private Camera _camera;
        [SerializeField] private Texture2D _heart;
        [SerializeField] private Texture2D _arrow;

        private PanelSettings _panel;
        private VisualElement _root;
        private VisualElement _hud, _hudRow, _cards, _title, _paused, _won, _over, _settings, _burrow, _best, _family, _sliders, _credits, _grownUps;
        private VisualElement[] _keptClear;
        private VisualElement _hearts, _items, _cardRow, _xpFill, _bossBar, _bossFill, _damage;
        private Label _clock, _level, _splats, _banner, _bossName, _cardsTitle, _overTitle, _overLine;
        private ThreatArrows _arrows;
        private SettingsScreen _settingsScreen;
        private CreditsScreen _creditsScreen;
        private BestRunsScreen _bestScreen;
        private TogetherScreen _together;
        private VisualElement _showing;
        // The settings, the credits, the Burrow, the best runs, the family seed or the sliders, opened from another menu.
        private VisualElement _opened;
        private bool _hatsShown;
        private Offer[] _shownOffers;
        private float _shownSince;
        private const float Margin = 30f;

        private float _overSince = -1f;
        private float _wonSince = -1f;
        private float _bannerLeft;
        private int _heartsShown = -1;
        private int _itemsShown = -1;

        private void OnEnable()
        {
            _panel = GetComponent<UIDocument>().panelSettings;
            _root = GetComponent<UIDocument>().rootVisualElement;
            _root.pickingMode = PickingMode.Ignore;
            _hud = _root.Q("hud");
            _hudRow = _hud.Q(className: "hud-row");
            _cards = _root.Q("cards");
            _title = _root.Q("title");
            _keptClear = new[] { _title, _root.Q("arrows") };
            _paused = _root.Q("paused");
            _won = _root.Q("won");
            _over = _root.Q("over");
            _settings = _root.Q("settings");
            _burrow = _root.Q("burrow");
            _best = _root.Q("best");
            _family = _root.Q("family");
            _sliders = _root.Q("sliders");
            _credits = _root.Q("credits");
            _grownUps = _root.Q("grown-ups");
            _hearts = _root.Q("hearts");
            _items = _root.Q("items");
            _cardRow = _root.Q("card-row");
            _xpFill = _root.Q("xp-fill");
            _bossBar = _root.Q("boss-bar");
            _bossFill = _root.Q("boss-fill");
            _damage = _root.Q("damage");
            _clock = _root.Q<Label>("clock");
            _level = _root.Q<Label>("level");
            _splats = _root.Q<Label>("splats");
            _banner = _root.Q<Label>("banner");
            _cardsTitle = _root.Q<Label>("cards-title");
            _overTitle = _root.Q<Label>("over-title");
            _overLine = _root.Q<Label>("over-line");
            _bossName = _root.Q<Label>("boss-name");
            _arrows = new ThreatArrows(_root.Q("arrows"), _arrow);

            _driver.ClosePage = ClosePage;
            OnClick("resume", _driver.CarryOn);
            OnClick("play", () => _driver.Play(Run.FullLength));
            OnClick("quick", () => _driver.Play(Run.QuickHopLength));
            OnClick("bunny-before", () => SwapBunny(-1));
            OnClick("bunny-after", () => SwapBunny(1));
            OnClick("title-map", () =>
            {
                _driver.SwapMap();
                SetTitle(_driver.Run);
            });
            OnClick("carry-on", _driver.CarryOn);
            OnClick("give-up", _driver.GoToTitle);
            OnClick("stay", () => _driver.Run.StayForStampede());
            OnClick("go-home", () => _driver.Run.GoHome());
            OnClick("again", _driver.PlayAgain);
            OnClick("over-help", () =>
            {
                _driver.Settings.Assists |= Help;
                _driver.KeepSettings();
                _driver.PlayAgain();
            });
            OnClick("home", _driver.GoToTitle);
            _settingsScreen = new SettingsScreen(_settings, _driver);
            OnClick("title-settings", () => _opened = _settings);
            OnClick("paused-settings", () => _opened = _settings);
            OnClick("settings-done", () => _opened = null);
            _root.Q("settings-sliders").style.display = FamilyBuild.Is ? DisplayStyle.Flex : DisplayStyle.None;
            new DialScreen(_sliders, _driver.Dials);
            OnClick("settings-sliders", () => _opened = _sliders);
            OnClick("dials-done", () => _opened = _settings);
            _creditsScreen = new CreditsScreen(_credits);
            OnClick("settings-credits", () => OpenCredits(CreditsScreen.Credits));
            OnClick("settings-about", () => OpenCredits(CreditsScreen.About));
            OnClick("credits-done", () => _opened = _settings);
            OnClick("title-burrow", () => _opened = _burrow);
            OnClick("over-burrow", () => _opened = _burrow);
            OnClick("burrow-hats", () => FillShelf(!_hatsShown));
            OnClick("burrow-done", () => _opened = null);
            _bestScreen = new BestRunsScreen(_best, _driver);
            OnClick("burrow-best", () => _opened = _best);
            OnClick("best-done", () => _opened = _burrow);
            var grownUps = new GrownUpsScreen(_grownUps, _driver);
            OnClick("title-grown-ups", () =>
            {
                grownUps.Open();
                _opened = _grownUps;
            });
            OnClick("gate-back", () => _opened = null);
            OnClick("offer-done", () => _opened = null);
            OnClick("title-family", () => _opened = _family);
            OnClick("seed-back", () => _opened = null);
            new FamilySeedScreen(_family, words => _driver.PlayFamily(FamilySeed.From(words)));
            _together = new TogetherScreen(_root, _driver, _heart, page => _opened = page);
        }

        /// <summary>Closes the page on top. Returns false when there is none.</summary>
        private bool ClosePage()
        {
            bool open = _opened != null;
            _opened = null;
            _together.HangUp();
            return open;
        }

        /// <summary>How far in from each side things are drawn, to stay clear of a notch.</summary>
        public static (float left, float right) Margins(Rect safe, float screenWidth, float panelWidth) =>
            (math.max(Margin, safe.xMin * panelWidth / screenWidth), math.max(Margin, (screenWidth - safe.xMax) * panelWidth / screenWidth));

        /// <summary>What is big enough for a thumb on a phone is far too big on a large screen, where there is a mouse.</summary>
        private void FitWindow()
        {
            RenderTexture picture = _panel.targetTexture;
            float2 window = picture != null ? new float2(picture.width, picture.height) : new float2(Screen.width, Screen.height);
            bool big = Desk.Is && math.cmin(window / new float2(Page.x, Page.y)) >= BigFrom;
            _panel.referenceResolution = big ? BigPage : Page;
            _root.EnableInClassList("big", big);
        }

        private void OnClick(string button, Action action) => _root.Q<Button>(button).clicked += action;

        private void LateUpdate()
        {
            FitWindow();
            Run run = _driver.Run;
            _overSince = !_driver.OnTitle && run.Phase == RunPhase.Over ? (_overSince < 0f ? Time.unscaledTime : _overSince) : -1f;
            _wonSince = !_driver.OnTitle && run.Phase == RunPhase.Won ? (_wonSince < 0f ? Time.unscaledTime : _wonSince) : -1f;

            if (!_driver.OnTitle && !_driver.Paused && run.Phase != RunPhase.Over) _opened = null;
            Show(WantedScreen(run), run);
            _hud.style.display = _driver.OnTitle || _showing == _over || _opened == _burrow || _opened == _best || _opened == _sliders || _opened == _settings || _opened == _credits ? DisplayStyle.None : DisplayStyle.Flex;

            // The phone can be turned round at any time.
            (float left, float right) = Margins(Screen.safeArea, Screen.width, _root.layout.width);
            _hudRow.style.marginLeft = left;
            _hudRow.style.marginRight = right;
            // The title's corner buttons and the arrows are a margin in from the sides already.
            foreach (VisualElement layer in _keptClear)
            {
                layer.style.left = left - Margin;
                layer.style.right = right - Margin;
            }
            if (_driver.OnTitle) return;

            UpdateHud(run);
            _arrows.Update(_driver, _camera);
            if (_showing == _cards && Time.unscaledTime - _shownSince >= CardLockSeconds) UnlockCards();
        }

        private VisualElement WantedScreen(Run run)
        {
            VisualElement together = _together.Wanted(run);
            if (_opened != null) return _opened;
            if (_wonSince >= 0f && !_driver.Paused && Time.unscaledTime - _wonSince < WinSeconds) return null;
            if (together != null) return together;
            if (_driver.OnTitle) return _title;
            if (_driver.Paused) return _paused;
            switch (run.Phase)
            {
                // Somebody else may be the one who has cards, or who decides.
                case RunPhase.Choosing: return run.Me.IsChoosing ? _cards : null;
                case RunPhase.Won: return run.IsCopy ? null : _won;
                case RunPhase.Over: return run.Hearts > 0 || Time.unscaledTime - _overSince > FlopSeconds ? _over : null;
                default: return null;
            }
        }

        private void Show(VisualElement screen, Run run)
        {
            bool newCards = screen == _cards && _shownOffers != run.Offers;
            if (screen == _showing && !newCards) return;

            _showing?.AddToClassList("hidden");
            _showing = screen;
            _shownSince = Time.unscaledTime;
            if (screen == null) return;
            if (screen == _cards) DealCards(run);
            if (screen == _won) _root.Q<Label>("won-title").text = $"{run.BossKind.Ending}!";
            if (screen == _won) _root.Q<Label>("won-line").text = _driver.IsShared ? $"{run.Defeats} splats together" : Splats(run, run.Defeats > _driver.Burrow.Best);
            if (screen == _over) SumUp(run);
            if (screen == _over) SaySeed("over-seed", run);
            if (screen == _paused) SaySeed("paused-seed", run);
            if (screen == _title) SetTitle(run);
            if (screen == _settings) _settingsScreen.Show();
            if (screen == _burrow) FillShelf(false);
            if (screen == _best) _bestScreen.Show();
            _together.Shown(screen);
            screen.RemoveFromClassList("hidden");
            // Gives a controller somewhere to start. Cards wait until they unlock. Not the offer of help, which somebody who
            // is still pressing the jump button would take by mistake.
            if (screen != _cards) screen.Query<Button>().Where(button => button.style.display != DisplayStyle.None && button.name != "over-help").First()?.Focus();
        }

        private void OpenCredits(string page)
        {
            _creditsScreen.Show(page);
            _opened = _credits;
        }

        private void SaySeed(string label, Run run)
        {
            bool family = FamilySeed.Is(run.Seed);
            _root.Q(label).style.display = family ? DisplayStyle.Flex : DisplayStyle.None;
            if (family) _root.Q<Label>(label).text = $"Family seed:  {FamilySeed.Say(run.Seed)}";
        }

        private void SetTitle(Run run)
        {
            bool waiting = _driver.CanCarryOn;
            var resume = _root.Q<Button>("resume");
            var play = _root.Q<Button>("play");
            resume.style.display = waiting ? DisplayStyle.Flex : DisplayStyle.None;
            resume.text = $"Carry on  {Clock(run.Clock)}";
            play.text = waiting ? "New run" : "Play";
            play.EnableInClassList("quiet-button", waiting);
            _root.Q("picker").style.display = _driver.Content.Bunnies.Length > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            ShowBunny();
            ShowMap();
            _root.Q<Label>("title-moves").text = Desk.Moves(_driver.Settings.LeftHanded);
        }

        /// <summary>Whoever has only one map is not told that there are more.</summary>
        private void ShowMap()
        {
            var map = _root.Q<Button>("title-map");
            map.style.display = _driver.Burrow.HasFullGame ? DisplayStyle.Flex : DisplayStyle.None;
            map.text = $"Map: {_driver.NextMap.Title}";
        }

        private string BunnyName => _driver.Content.Bunnies[_driver.Bunny].Title;

        private void SwapBunny(int step)
        {
            _driver.SwapBunny(step);
            ShowBunny();
        }

        private void ShowBunny()
        {
            BunnyAbility ability = _driver.Content.Bunnies[_driver.Bunny].Ability;
            _root.Q<Label>("bunny-name").text = $"{BunnyName}: {ability.Title}";
            _root.Q<Label>("bunny-ability").text = ability.Blurb;
        }

        private string NextOnTheShelf()
        {
            if (!_driver.Burrow.TryFindNext(_driver.Content, out ShelfItem next)) return "The shelf is empty!";
            int missing = next.Price - _driver.Burrow.Clover;
            return missing <= 0 ? $"Enough for {next.Title}!" : $"{missing} more for {next.Title}";
        }

        /// <summary>Fills the Burrow with things for Clover, or with hats.</summary>
        private void FillShelf(bool hats)
        {
            _hatsShown = hats;
            _root.Q<Button>("burrow-hats").text = hats ? "Shelf" : "Hats";
            var shelf = _root.Q<ScrollView>("shelf");
            shelf.Clear();
            if (hats)
                foreach (HatData hat in _driver.Content.Hats) AddTile(hat.name, hat.Title, hat.Icon, () => TapHat(hat));
            else
                foreach (ShelfItem item in _driver.Burrow.Shelf(_driver.Content)) AddTile(item.Key, item.Title, item.Icon, () => TapShelf(item)).Add(Price(item.Price));
            MarkShelf(hats ? $"Silly things earn hats. {Desk.Tap} one to see what" : $"{Desk.Tap} something to see what it does");

            Button AddTile(string key, string title, Texture2D picture, Action tap)
            {
                var tile = new Button(tap) { name = key, text = "" };
                tile.AddToClassList("tile");
                // A controller can walk past the edge of what is showing.
                tile.RegisterCallback<FocusInEvent>(_ => shelf.ScrollTo(tile));
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("tile-icon");
                icon.style.backgroundImage = picture;
                tile.Add(icon);
                tile.Add(Text(title, "tile-title"));
                shelf.Add(tile);
                return tile;
            }
        }

        /// <summary>Shows what is Radish's, and what she could buy.</summary>
        private void MarkShelf(string hint)
        {
            _root.Q<Label>("clover").text = _driver.Burrow.Clover.ToString();
            _root.Q<Label>("shelf-hint").text = hint;
            if (_hatsShown)
            {
                foreach (HatData hat in _driver.Content.Hats)
                {
                    var tile = _root.Q<Button>(hat.name);
                    tile.EnableInClassList("tile-locked", !_driver.Burrow.Has(hat));
                    tile.EnableInClassList("tile-worn", _driver.Hat == hat);
                }
                return;
            }
            foreach (ShelfItem item in _driver.Burrow.Shelf(_driver.Content))
            {
                bool has = _driver.Burrow.Has(item);
                var tile = _root.Q<Button>(item.Key);
                tile.EnableInClassList("tile-locked", !has);
                tile.EnableInClassList("tile-ready", !has && _driver.Burrow.Clover >= item.Price);
            }
        }

        private static VisualElement Price(int clover)
        {
            var price = new VisualElement { pickingMode = PickingMode.Ignore };
            price.AddToClassList("price");
            var leaf = new VisualElement { pickingMode = PickingMode.Ignore };
            leaf.AddToClassList("clover-leaf");
            price.Add(leaf);
            price.Add(Text(clover.ToString(), "price-text"));
            return price;
        }

        private void TapShelf(ShelfItem item)
        {
            string hint;
            if (_driver.Burrow.Has(item)) hint = _driver.Burrow.Rumour(_driver.Content, item) is string rumour ? $"{item.Blurb}. {rumour}" : item.Blurb;
            else if (_driver.Burrow.TryBuy(item)) hint = $"{item.Title} is yours! Look out for it in your next run";
            else hint = $"{item.Blurb}. {item.Price - _driver.Burrow.Clover} more Clover needed";
            MarkShelf(hint);
        }

        /// <summary>Puts a hat on, or takes it off again. One that is not earned yet says how to.</summary>
        private void TapHat(HatData hat)
        {
            if (!_driver.Burrow.Has(hat))
            {
                MarkShelf($"To earn it: {hat.Hint}");
                return;
            }
            _driver.PutOn(_driver.Hat == hat ? null : hat);
            MarkShelf(_driver.Hat == hat ? $"{hat.Title}: on! {Desk.Tap} it again to take it off" : "Bare ears again");
        }

        private void DealCards(Run run)
        {
            _shownOffers = run.Offers;
            _cardsTitle.text = run.ShrineCards ? "The scarecrow owes you one!" : $"Level {run.Experience.Level}!";
            _cardRow.Clear();
            for (int i = 0; i < run.Offers.Length; i++)
            {
                int index = i;
                var card = new Button(() => PickCard(index)) { text = "" };
                card.AddToClassList("card");
                FillCard(card, run.Offers[i]);
                _cardRow.Add(card);
            }
        }

        private void FillCard(VisualElement card, in Offer offer)
        {
            Texture2D picture;
            string name, tag, blurb;
            if (offer.Treat != Treat.None)
            {
                picture = _heart;
                tag = "Treat";
                (name, blurb) = offer.Treat switch
                {
                    Treat.Nibble => ("Nibble", "Heals one heart"),
                    Treat.BigSneeze => ("Big Sneeze", "Blows everyone nearby away"),
                    _ => ("Fresh Paws", "Thump or dig again, right away")
                };
            }
            else if (offer.Kind == ItemKind.Weapon)
            {
                WeaponData weapon = _driver.Content.Weapons[offer.Id];
                (picture, name, blurb) = (weapon.Icon, weapon.Title, weapon.DescribeLevel(offer.NextLevel));
                tag = Tag(offer);
            }
            else
            {
                CharmData charm = _driver.Content.Charms[offer.Id];
                (picture, name, blurb) = (charm.Icon, charm.Title, charm.Blurb);
                tag = Tag(offer);
            }

            RecipeData recipe = _driver.Run.RecipeFrom(offer);
            if (recipe != null) (tag, blurb) = ("Recipe!", $"Turns {recipe.From.Title} into {recipe.Title}");

            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("card-icon");
            icon.style.backgroundImage = picture;
            if (offer.Treat != Treat.None) icon.style.unityBackgroundImageTintColor = new Color(0.93f, 0.25f, 0.33f);
            card.Add(icon);
            card.Add(Text(name, "card-title"));
            Label tagLabel = Text(tag, "card-tag");
            tagLabel.EnableInClassList("card-new", offer.Treat == Treat.None && offer.NextLevel == 1);
            tagLabel.EnableInClassList("card-recipe", recipe != null);
            card.Add(tagLabel);
            card.Add(Text(blurb, "card-blurb"));
        }

        private static string Tag(in Offer offer) =>
            offer.NextLevel == 1 ? "New!" : offer.NextLevel == Loadout.MaxLevel ? "Level 5, the best!" : $"Level {offer.NextLevel}";

        internal static Label Text(string text, string style)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }

        private void UnlockCards()
        {
            if (_cardRow[0].ClassListContains("card-ready")) return;
            foreach (VisualElement card in _cardRow.Children()) card.AddToClassList("card-ready");
            _cardRow[0].Focus();
        }

        private void PickCard(int index)
        {
            if (Time.unscaledTime - _shownSince < CardLockSeconds || _driver.Run.Phase != RunPhase.Choosing) return;
            _driver.Choose(index);
        }

        private string Splats(Run run, bool best) => $"{run.Defeats} splats" + (best ? ", the best yet!" : $" (best {_driver.Burrow.Best})");

        private void SumUp(Run run)
        {
            bool shared = _driver.IsShared, home = shared ? run.Players.Any(player => player.IsUp) : run.Hearts > 0;
            _overTitle.text = home ? "Home for tea!" : shared ? "Everybody flopped!" : $"{BunnyName} flopped!";
            string ending = run.BossBeaten ? run.BossKind.Ending : home ? "The vegetables will wait" : "Home in the wheelbarrow";
            string splats = shared ? $"{run.Defeats} splats, {run.Me.Defeats} of them yours" : Splats(run, _driver.IsNewBest);
            _overLine.text = $"{ending}.  {Clock(run.Clock)}  ·  {splats}  ·  Level {run.Experience.Level}";

            // Only the host can start another run together.
            bool follows = shared && !(_driver.Party is HostParty);
            _root.Q("again").style.display = follows ? DisplayStyle.None : DisplayStyle.Flex;
            var place = _root.Q<Label>("over-place");
            place.style.display = _driver.Place > 0 || follows ? DisplayStyle.Flex : DisplayStyle.None;
            place.text = follows ? "Stay here for another. The host starts it" : $"Number {_driver.Place} on {run.MapKind.Title}!";

            var newHat = _root.Q<Label>("over-hat");
            newHat.style.display = _driver.NewHats.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            newHat.text = $"New hat! {string.Join(", ", _driver.NewHats.Select(hat => hat.Title))}. Put it on in the Burrow";

            bool tricky = !shared && !home && run.Clock < EarlySeconds && (_driver.Settings.Assists & Help) != Help;
            _root.Q("over-tricky").style.display = tricky ? DisplayStyle.Flex : DisplayStyle.None;

            _root.Q<Label>("over-clover").text = $"+{run.Clover}";
            _root.Q<Label>("over-next").text = NextOnTheShelf();

            _damage.Clear();
            float most = math.max(1f, run.DroppingDamage);
            for (int slot = 0; slot < run.Loadout.Weapons.Count; slot++) most = math.max(most, run.DamageBy(slot));
            for (int slot = 0; slot < run.Loadout.Weapons.Count; slot++)
                AddDamageRow(run.Weapon(slot).Title, run.DamageBy(slot));
            if (run.DroppingDamage > 0f) AddDamageRow("Bunny poo", run.DroppingDamage);

            void AddDamageRow(string name, float damage)
            {
                var row = new VisualElement();
                row.AddToClassList("damage-row");
                row.Add(Text(name, "damage-name"));
                var track = new VisualElement();
                track.AddToClassList("damage-track");
                var bar = new VisualElement();
                bar.AddToClassList("damage-bar");
                bar.style.width = Length.Percent(100f * damage / most);
                track.Add(bar);
                row.Add(track);
                _damage.Add(row);
            }
        }

        private void UpdateHud(Run run)
        {
            _clock.text = Clock(run.Clock);
            _clock.EnableInClassList("clock-stampede", run.IsStampede);
            Rect clock = _clock.worldBound;
            float scale = Screen.height / _root.layout.height;
            _driver.ClockArea = new Rect((clock.xMin - ClockRoom) * scale, Screen.height - (clock.yMax + ClockRoom) * scale,
                (clock.width + ClockRoom * 2f) * scale, (clock.height + ClockRoom * 2f) * scale);
            _level.text = $"Level {run.Experience.Level}";
            _splats.text = run.Defeats == 1 ? "1 splat" : $"{run.Defeats} splats";
            _xpFill.style.width = Length.Percent(100f * run.Experience.Crumbs / run.Experience.Needed);

            bool boss = run.Boss != null && !run.BossBeaten;
            _bossBar.style.display = boss ? DisplayStyle.Flex : DisplayStyle.None;
            if (boss)
            {
                _bossName.text = run.BossKind.Title;
                _bossFill.style.width = Length.Percent(100f * run.Boss.Health / run.Boss.MaxHealth);
            }

            ShowHearts(run);
            ShowItems(run);
            _together.ShowFriends(run);
            if (_driver.Stepped) Announce(run);
            // A page over the garden has its own words in the same place, and the tip waits until it has gone.
            _banner.visible = _driver.Moving;
            if (_driver.Moving) _bannerLeft -= Time.unscaledDeltaTime;
            // Whoever lies there has nothing else to look at.
            _banner.EnableInClassList("banner-shown", _bannerLeft > 0f || run.Me.IsDown);
        }

        private void ShowHearts(Run run)
        {
            int state = run.MaxHearts * 100 + run.Hearts;
            if (state == _heartsShown) return;
            _heartsShown = state;
            _hearts.Clear();
            for (int i = 0; i < run.MaxHearts; i++)
            {
                var heart = new VisualElement { pickingMode = PickingMode.Ignore };
                heart.AddToClassList("heart");
                heart.EnableInClassList("heart-empty", i >= run.Hearts);
                heart.style.backgroundImage = _heart;
                _hearts.Add(heart);
            }
        }

        private void ShowItems(Run run)
        {
            int state = 0;
            foreach (HeldItem item in run.Loadout.Weapons) state = state * 7 + item.Level;
            foreach (HeldItem item in run.Loadout.Charms) state = state * 7 + item.Level;
            state = state * 7 + run.Loadout.Weapons.Count;
            if (state == _itemsShown) return;
            _itemsShown = state;
            _items.Clear();
            for (int slot = 0; slot < run.Loadout.Weapons.Count; slot++) AddItem(run.Weapon(slot).Icon, run.Loadout.Weapons[slot].Level, run.Weapon(slot) is RecipeData);
            foreach (HeldItem item in run.Loadout.Charms) AddItem(_driver.Content.Charms[item.Id].Icon, item.Level);
        }

        private void AddItem(Texture2D icon, int level, bool recipe = false)
        {
            var item = new VisualElement { pickingMode = PickingMode.Ignore };
            item.AddToClassList("item");
            item.style.backgroundImage = icon;
            item.EnableInClassList("item-recipe", recipe);
            if (!recipe) item.Add(Text(level.ToString(), "item-level"));
            _items.Add(item);
        }

        private void Announce(Run run)
        {
            RunEvents events = run.Events;
            string friends = _together.News(run);
            if (friends != null) Banner(friends);
            else if (run.Me.IsDown) return;
            else if ((events & RunEvents.Snooze) != 0) Banner("Five more minutes! Up she gets");
            else if ((events & RunEvents.Combined) != 0) Banner($"You made {run.LastRecipe.Title}!");
            else if ((events & RunEvents.Stampede) != 0) Banner("The Stampede begins!");
            else if ((events & RunEvents.BossWoke) != 0) Banner(run.BossKind.Hello);
            else if ((events & RunEvents.ShrineWoke) != 0) Banner("The scarecrow called them over!");
            else if ((events & RunEvents.ChestOpened) != 0) Banner(Describe(run.LastFind));
            else if ((events & RunEvents.PoppedUp) != 0 && run.Tunnels.MostInARun > 0)
                Banner(run.TunnelsLeft == 0 ? "That was your last tunnel" : run.TunnelsLeft == 1 ? "1 tunnel left" : $"{run.TunnelsLeft} tunnels left");
            else if ((events & RunEvents.Thump) != 0 && !_toldToDig && run.TunnelsLeft > 0)
            {
                _toldToDig = true;
                Banner($"Next time, hold {Desk.Paw} to dig a tunnel!");
            }
            else if ((events & RunEvents.Plop) != 0 && run.DroppingsMade == 1) Banner("Plop! Someone will tread in that");
        }

        private string Describe(in Find find)
        {
            if (find.Kind == FindKind.Crumbs) return "A crate of crumbs!";
            if (find.Kind == FindKind.Hearts) return "A snack! Two hearts";
            string name = find.Offer.Kind == ItemKind.Weapon ? _driver.Content.Weapons[find.Offer.Id].Title : _driver.Content.Charms[find.Offer.Id].Title;
            return find.Offer.NextLevel == 1 ? $"You found {name}!" : $"{name} is now level {find.Offer.NextLevel}";
        }

        private void Banner(string text)
        {
            _banner.text = text;
            _bannerLeft = BannerSeconds;
        }

        internal static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";
    }
}
