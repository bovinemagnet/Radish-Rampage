using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using RadishRampage.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace RadishRampage
{
    /// <summary>Playing with friends: the pages before a run, and what a player sees of the others during one.</summary>
    internal sealed class TogetherScreen
    {
        private const float CallSeconds = 12f;
        // Shorter waits than this are not worth a page.
        private const float PatienceSeconds = 0.4f;
        // At the start nobody has a rest. The others lay out their gardens, which takes a slow phone a while.
        private const float PatienceAtTheStart = 3f;

        private readonly RunDriver _driver;
        private readonly Texture2D _heart;
        private readonly Action<VisualElement> _open;
        private readonly VisualElement _start, _join, _lobby, _waiting, _parted, _keySlots, _places, _friends, _words;
        private readonly Label _startHint, _joinHint, _lobbyHint, _waitingTitle, _waitingLine, _pausedLine;
        private readonly Button _far, _set, _quick, _map, _goOn;
        private readonly bool[] _wasDown = new bool[Run.MostPlayers];
        private PatientCall _call;
        // Until the relay has a room for it.
        private RelayDoor _door;
        private ulong _key;
        // How to call the host, for so many seconds.
        private Func<float, PatientCall> _host;
        private string _shownLobby;
        private string _shownFriends;
        private float _waitingSince = -1f;

        /// <param name="open">Opens a page over the title, or none for null.</param>
        public TogetherScreen(VisualElement root, RunDriver driver, Texture2D heart, Action<VisualElement> open)
        {
            _driver = driver;
            _heart = heart;
            _open = open;
            _start = root.Q("together");
            _join = root.Q("join");
            _lobby = root.Q("lobby");
            _waiting = root.Q("waiting");
            _parted = root.Q("parted");
            _friends = root.Q("friends");
            _startHint = root.Q<Label>("together-hint");
            _joinHint = root.Q<Label>("join-hint");
            _lobbyHint = root.Q<Label>("lobby-hint");
            _waitingTitle = root.Q<Label>("waiting-title");
            _waitingLine = root.Q<Label>("waiting-line");
            _pausedLine = root.Q<Label>("paused-together");
            _keySlots = root.Q("lobby-key");
            _places = root.Q("lobby-places");
            _words = _join.Q("seed-words");

            var title = root.Q<Button>("title-together");
            title.style.display = TogetherBuild.Is ? DisplayStyle.Flex : DisplayStyle.None;
            title.clicked += () => Open(_start);
            root.Q<Button>("together-host").clicked += Host;
            _far = root.Q<Button>("together-far");
            _far.clicked += HostFar;
            root.Q<Button>("together-join").clicked += () => Open(_join);
            root.Q<Button>("together-back").clicked += () => Open(null);
            new FamilySeedScreen(_join, words => Call(GameKey.From(words)), () => OurRelay.Address != null);
            _join.Q<Button>("seed-back").clicked += () => Open(_start);

            _set = root.Q<Button>("lobby-start");
            _quick = root.Q<Button>("lobby-quick");
            _map = root.Q<Button>("lobby-map");
            _set.clicked += () => _driver.PlayTogether(Run.FullLength);
            _quick.clicked += () => _driver.PlayTogether(Run.QuickHopLength);
            _map.clicked += _driver.SwapMap;
            root.Q<Button>("lobby-leave").clicked += _driver.GoToTitle;
            _goOn = root.Q<Button>("waiting-go-on");
            _goOn.clicked += GoOnWithoutThem;
            root.Q<Button>("waiting-home").clicked += _driver.GoToTitle;
            root.Q<Button>("parted-done").clicked += () => _driver.Parted = PartyEnd.None;
        }

        /// <summary>The way to friends in other homes, or null when there is none or no grown-up has allowed it.</summary>
        private Relay Far => _driver.Settings.FarFriends ? OurRelay.Address : null;

        private bool IsFar => GameKey.IsFar(_key);

        /// <summary>The page that playing together calls for now, or null.</summary>
        public VisualElement Wanted(Run run)
        {
            if (_call != null) Listen();
            if (_door != null) WaitForRoom();
            if (_driver.Parted != PartyEnd.None) return _parted;
            if (_driver.InLobby)
            {
                ShowLobby();
                return _lobby;
            }
            _shownLobby = null;
            bool waits = _driver.IsShared && !_driver.Paused && ShowWaiting(run);
            if (!waits) _waitingSince = -1f;
            else if (_waitingSince < 0f) _waitingSince = Time.unscaledTime;
            return waits && Time.unscaledTime - _waitingSince >= (run.Clock > 0f ? PatienceSeconds : PatienceAtTheStart) ? _waiting : null;
        }

        /// <summary>Fills in a page that has just opened.</summary>
        public void Shown(VisualElement page)
        {
            if (page == _parted) _parted.Q<Label>("parted-line").text = Why(_driver.Parted);
            bool isWaitedFor = _driver.IsShared && _driver.Run.Players.Any(player => player != _driver.Run.Me && !player.HasLeft);
            _pausedLine.style.display = isWaitedFor ? DisplayStyle.Flex : DisplayStyle.None;
            _pausedLine.text = _driver.Party is HostParty ? "Everybody is waiting for you. If you go home, the game ends for all of you" : "Everybody is waiting for you";
        }

        private void Open(VisualElement page)
        {
            HangUp();
            _far.style.display = Far != null ? DisplayStyle.Flex : DisplayStyle.None;
            _startHint.text = Far != null ? "Up to four bunnies in one garden, on the same Wi-Fi or far and wide over the internet"
                : OurRelay.Address != null ? "Up to four bunnies in one garden, on the same Wi-Fi. For friends far away, ask a grown-up"
                : "Up to four bunnies in one garden, for friends on the same Wi-Fi";
            _joinHint.text = Far != null ? "Pick the four or six words that are on your friend's screen" : "Pick the four words that are on your friend's screen";
            _open(page);
        }

        /// <summary>Stops looking for a friend, or for a room.</summary>
        public void HangUp()
        {
            _call?.Dispose();
            _call = null;
            _door?.Dispose();
            _door = null;
            _words.SetEnabled(true);
        }

        private void Host()
        {
            HangUp();
            List<LocalHome> mine = LocalNetwork.Homes();
            if (mine.Count == 0)
            {
                _startHint.text = $"This {Desk.Device} is not on Wi-Fi, so nobody could find it";
                return;
            }
            LocalDoor door;
            try
            {
                door = new LocalDoor();
            }
            catch (SocketException)
            {
                _startHint.text = $"This {Desk.Device} will not let friends in just now. Close the game, and try again";
                return;
            }
            Let(door, GameKey.ForHost(mine[0].Address.GetAddressBytes()[3], RandomNumberGenerator.GetInt32(GameKey.Locks)));
        }

        private void HostFar()
        {
            HangUp();
            _startHint.text = "Opening the garden gate...";
            _door = new RelayDoor(Far, () => RandomNumberGenerator.GetInt32(GameKey.Rooms));
        }

        private void WaitForRoom()
        {
            if (_door.HasRoom)
            {
                RelayDoor door = _door;
                _door = null;
                Let(door, GameKey.ForRoom(door.Room, RandomNumberGenerator.GetInt32(GameKey.FarLocks)));
            }
            else if (_door.HasFailed)
            {
                HangUp();
                _startHint.text = $"The gate to the internet will not open. Is this {Desk.Device} online, and is the relay switched on?";
            }
        }

        /// <summary>Opens the lobby to whoever knows the words.</summary>
        private void Let(IDoor door, ulong key)
        {
            _key = key;
            _keySlots.Clear();
            _keySlots.EnableInClassList("slots-six", IsFar);
            foreach (string word in GameKey.Say(key).Split(' '))
            {
                Label slot = RunScreens.Text(word, "slot");
                slot.AddToClassList("slot-full");
                _keySlots.Add(slot);
            }
            var party = new HostParty(_driver.Content, Application.version, _driver.Self, door, key);
            party.GoTo(_driver.NextMap);
            _driver.Join(party);
            _open(null);
        }

        private void Call(ulong key)
        {
            HangUp();
            _key = key;
            if (IsFar)
            {
                Relay far = Far;
                int room = GameKey.RoomOf(key);
                if (far == null) _joinHint.text = "Six words lead to a friend far away. A grown-up has to switch that on first";
                else Call(seconds => far.Call(room, seconds));
                return;
            }
            List<LocalHome> mine = LocalNetwork.Homes();
            List<IPAddress> hosts = LocalNetwork.WhereIs(GameKey.HostOf(key), mine);
            if (mine.Count == 0) _joinHint.text = $"This {Desk.Device} is not on Wi-Fi";
            else Call(seconds => LocalNetwork.Call(hosts, seconds));
        }

        private void Call(Func<float, PatientCall> host)
        {
            _joinHint.text = "Looking for your friend...";
            _words.SetEnabled(false);
            _host = host;
            _call = host(CallSeconds);
        }

        private void Listen()
        {
            if (_call.TryTake(out ILink link))
            {
                HangUp();
                Func<float, PatientCall> host = _host;
                _driver.Join(new GuestParty(_driver.Content, Application.version, _driver.Self, link, _key, () => host(Party.Lost)));
                _open(null);
            }
            else if (_call.HasFailed)
            {
                HangUp();
                _joinHint.text = IsFar ? "Nobody answered. Are the words right, and are you both online?" : "Nobody answered. Are the words right, and are you both on the same Wi-Fi?";
            }
        }

        private void ShowLobby()
        {
            Party party = _driver.Party;
            bool hosts = party is HostParty, locked = party is HostParty { IsLocked: true };
            IReadOnlyList<Friend> friends = party.Friends;
            // Only when something has changed, because every change makes new pictures.
            string lobby = $"{hosts} {locked} {party.Me} {party.Map.Title} {string.Join(",", friends.Select(friend => friend.Bunny))}";
            if (lobby == _shownLobby) return;
            _shownLobby = lobby;

            _keySlots.style.display = _set.style.display = _quick.style.display = hosts ? DisplayStyle.Flex : DisplayStyle.None;
            _map.style.display = hosts && _driver.Burrow.HasFullGame ? DisplayStyle.Flex : DisplayStyle.None;
            _map.text = $"Map: {party.Map.Title}";
            _set.SetEnabled(friends.Count > 1);
            _quick.SetEnabled(friends.Count > 1);
            _lobbyHint.text = locked ? "Somebody keeps trying wrong words, so nobody else can come in. For new words, leave and open it again"
                : hosts && IsFar ? "Tell these six words only to your friends. They pick: Play together, Join a friend"
                : hosts ? "Your friends pick: Play together, Join a friend, and these four words"
                : friends.Count == 0 ? "Knocking..." : $"{party.Map.Title}. The game starts when the host is ready";

            _places.Clear();
            for (int i = 0; i < Run.MostPlayers; i++)
            {
                bool here = i < friends.Count, mine = here && i == party.Me;
                VisualElement tile = mine ? new Button(() => _driver.SwapBunny(1)) { text = "" } : new VisualElement();
                tile.AddToClassList("tile");
                tile.EnableInClassList("tile-worn", mine);
                tile.EnableInClassList("tile-empty", !here);
                if (here)
                {
                    BunnyData bunny = _driver.Content.Bunnies[friends[i].Bunny];
                    var picture = new VisualElement { pickingMode = PickingMode.Ignore };
                    picture.AddToClassList("tile-icon");
                    picture.style.backgroundImage = bunny.Icon;
                    tile.Add(picture);
                    tile.Add(RunScreens.Text(mine ? $"You: {bunny.Title}" : bunny.Title, "tile-title"));
                    tile.Add(RunScreens.Text(mine ? $"{Desk.Tap} to change" : bunny.Ability.Title, "tile-line"));
                }
                _places.Add(tile);
            }
        }

        /// <summary>Says who everybody is waiting for. False when it is nobody, or only this player.</summary>
        private bool ShowWaiting(Run run)
        {
            Party party = _driver.Party;
            bool hosts = party is HostParty;
            // Whoever has something to pick may do that first.
            if (run.Phase == RunPhase.Over || run.Me.IsChoosing) return false;

            string held = Names(run, player => party.IsHeldBy(player.Index));
            _goOn.style.display = hosts && held != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (held != null)
            {
                _waitingTitle.text = $"Waiting for {held}";
                _waitingLine.text = $"Having a little rest, or the {(IsFar ? "internet" : "Wi-Fi")} is";
                return true;
            }
            if (run.Phase == RunPhase.Choosing && Names(run, player => player.IsChoosing) is string choosing)
            {
                _waitingTitle.text = $"Waiting for {choosing}";
                _waitingLine.text = "Still picking a card";
                return true;
            }
            if (run.Phase == RunPhase.Won && !hosts)
            {
                _waitingTitle.text = $"{run.BossKind.Ending}!";
                _waitingLine.text = "You won! The host picks: home for tea, or the Stampede";
                return true;
            }
            return false;
        }

        private void GoOnWithoutThem()
        {
            var host = (HostParty)_driver.Party;
            for (int player = 1; player < host.Friends.Count; player++)
                if (host.IsHeldBy(player)) host.GoOnWithout(player);
        }

        private string NameOf(int player) => _driver.Content.Bunnies[_driver.Party.Friends[player].Bunny].Title;

        /// <summary>The others of whom something is true, or null when there are none.</summary>
        private string Names(Run run, Func<RunPlayer, bool> which)
        {
            string[] names = run.Players.Where(player => player != run.Me && !player.HasLeft && which(player)).Select(player => NameOf(player.Index)).ToArray();
            if (names.Length < 2) return names.FirstOrDefault();
            return $"{string.Join(", ", names.Take(names.Length - 1))} and {names[names.Length - 1]}";
        }

        /// <summary>Shows the others' hearts beside the run.</summary>
        public void ShowFriends(Run run)
        {
            string friends = _driver.IsShared ? string.Join(",", run.Players.Select(player => player.HasLeft ? "-" : player.IsDown ? "down" : player.Hearts.ToString())) : "";
            if (friends == _shownFriends) return;
            _shownFriends = friends;
            _friends.Clear();
            if (!_driver.IsShared) return;
            foreach (RunPlayer player in run.Players)
            {
                if (player == run.Me || player.HasLeft) continue;
                var chip = new VisualElement { pickingMode = PickingMode.Ignore };
                chip.AddToClassList("friend");
                chip.EnableInClassList("friend-down", player.IsDown);
                chip.Add(RunScreens.Text(player.IsDown ? "Help!" : player.Hearts.ToString(), "friend-hearts"));
                if (!player.IsDown)
                {
                    var heart = new VisualElement { pickingMode = PickingMode.Ignore };
                    heart.AddToClassList("friend-heart");
                    heart.style.backgroundImage = _heart;
                    chip.Add(heart);
                }
                var picture = new VisualElement { pickingMode = PickingMode.Ignore };
                picture.AddToClassList("friend-picture");
                picture.style.backgroundImage = _driver.Content.Bunnies[_driver.Party.Friends[player.Index].Bunny].Icon;
                chip.Add(picture);
                _friends.Add(chip);
            }
        }

        /// <summary>Something to say about who has flopped and who is up again, or null.</summary>
        public string News(Run run)
        {
            string news = null;
            foreach (RunPlayer player in run.Players)
            {
                bool wasDown = _wasDown[player.Index], down = _wasDown[player.Index] = _driver.IsShared && player.IsDown && !player.HasLeft;
                if (down == wasDown || !_driver.IsShared || player.HasLeft) continue;
                if (player == run.Me) return down ? "You flopped! A friend can help you up" : "Up you get! That's what friends are for";
                // Whoever lies there needs to know what to do, and nothing else.
                if (!run.Me.IsDown) news = down ? $"{NameOf(player.Index)} flopped! Stand close to help" : $"{NameOf(player.Index)} is up again!";
            }
            return news;
        }

        private string Why(PartyEnd end) => end switch
        {
            PartyEnd.HostLeft => "The host has gone home",
            PartyEnd.LeftBehind => "The others went on without you",
            PartyEnd.Full => "There is no room. Four bunnies are in already",
            PartyEnd.AlreadyPlaying => "They are playing already. Try again when their run is over",
            PartyEnd.WrongWords => "Those are not the right words. Have another look at your friend's screen",
            PartyEnd.Locked => "Too many wrong words have been tried. Ask your friend to open the garden again",
            PartyEnd.OtherVersion => "You have different versions of the game. Put the same one on both",
            _ => $"Your friend cannot be heard any more. Are you both still {(IsFar ? "online" : "on the same Wi-Fi")}?"
        };
    }
}
