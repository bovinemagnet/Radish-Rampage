#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using NUnit.Framework;
using RadishRampage.Rules;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RadishRampage.Tests
{
    // Playing with friends, with the real screens on one side, and a friend with no screen on the other. They talk
    // over a real network link that never leaves this machine.
    public partial class SceneSmokeTests
    {
        /// <summary>Another phone, played by a bot.</summary>
        private sealed class OtherPhone : MonoBehaviour
        {
            public Party Party;
            public bool IsStuck;
            /// <summary>Picks no cards.</summary>
            public bool Dawdles;
            private RunBot _bot;
            private readonly List<Run> _runs = new List<Run>();

            public static OtherPhone With(Party party)
            {
                var phone = new GameObject("Other phone").AddComponent<OtherPhone>();
                phone.Party = party;
                party.Started += run =>
                {
                    phone._runs.Add(run);
                    phone._bot?.Dispose();
                    phone._bot = new RunBot(run);
                };
                return phone;
            }

            private void Update()
            {
                if (IsStuck) return;
                Party.Update(Time.unscaledDeltaTime);
                if (Party.Run == null || Party.End != PartyEnd.None) return;
                if (Party.IsMoving) Party.Begin(_bot.Think(), math.min(Time.deltaTime, Party.LongestStep));
                else if (Party.Run.Me.IsChoosing && !Dawdles) Party.Choose(_bot.PickCard());
                Party.Finish();
            }

            private void OnDestroy()
            {
                Party.Dispose();
                _bot?.Dispose();
                foreach (Run run in _runs) run.Dispose();
            }
        }

        /// <summary>Takes the first card whenever there are some, on this side.</summary>
        private sealed class QuickThumb : MonoBehaviour
        {
            public RunDriver Driver;

            private void Update()
            {
                if (Driver.IsShared && Driver.Run.Me.IsChoosing) Driver.Choose(0);
            }
        }

        private static IEnumerator Until(Func<bool> happens, string what, float seconds = 10f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!happens())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Waited {seconds} s: {what}");
                yield return null;
            }
        }

        private static ICall CallHere() => LocalNetwork.Call(new[] { IPAddress.Loopback }, 60f);

        private static void NeedsANetwork()
        {
            if (LocalNetwork.Homes().Count == 0) Assert.Ignore("This machine is on no network at home");
        }

        /// <summary>A phone that has read the words on the screen.</summary>
        private static OtherPhone Knock(RunDriver driver, Friend me)
        {
            VisualElement words = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q("lobby-key");
            ulong key = GameKey.From(words.Query<Label>().ToList().Select(label => Array.IndexOf(FamilySeed.Words, label.text)).ToArray());
            Func<ICall> callAgain = GameKey.IsFar(key) ? () => OurRelay.Address.Call(GameKey.RoomOf(key), 60f) : CallHere;
            using ICall call = callAgain();
            ILink link = null;
            Assert.IsTrue(System.Threading.SpinWait.SpinUntil(() => call.TryTake(out link), 5000));
            return OtherPhone.With(new GuestParty(driver.Content, Application.version, me, link, key, callAgain));
        }

        [UnityTest]
        public IEnumerator AGardenIsOpenedAndAFriendPlaysInIt()
        {
            NeedsANetwork();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;

            // A run of one's own is left waiting.
            driver.Play(Run.FullLength);
            yield return new WaitForSeconds(1f);
            driver.Pause();
            yield return null;
            driver.GoToTitle();
            yield return null;
            ulong own = driver.Run.Seed;
            float ownClock = driver.Run.Clock;

            yield return Submit("title-together");
            yield return Submit("together-host");
            Assert.IsTrue(driver.InLobby);
            Assert.IsTrue(IsShown(root.Q("lobby")));
            string words = string.Join(" ", root.Q("lobby-key").Query<Label>().ToList().Select(label => label.text));
            Assert.AreEqual(4, words.Split(' ').Length);
            Assert.IsFalse(root.Q<Button>("lobby-start").enabledSelf, "not alone");

            OtherPhone other = Knock(driver, new Friend { Bunny = 2, Hat = 1 });
            yield return Until(() => driver.Party.Friends.Count == 2, "the friend comes in");
            yield return null;
            Assert.IsTrue(root.Q<Button>("lobby-start").enabledSelf);
            int bunny = driver.Bunny;
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                VisualElement mine = root.Q("lobby-places")[0];
                submit.target = mine;
                mine.SendEvent(submit);
            }
            yield return Until(() => other.Party.Friends.Count == 2 && other.Party.Friends[0].Bunny == driver.Bunny, "the friend sees another bunny");
            Assert.AreNotEqual(bunny, driver.Bunny);
            new GameObject("Thumb").AddComponent<QuickThumb>().Driver = driver;

            yield return Submit("lobby-start");
            yield return Until(() => driver.Moving && other.Party.IsMoving, "both are off");
            Assert.IsTrue(driver.IsShared);
            Assert.IsFalse(driver.OnTitle);
            var friend = Object.FindAnyObjectByType<FriendRabbit>();
            Assert.AreEqual(2, friend.Bunny);
            Assert.AreEqual(driver.Content.Hats[1], friend.Hat);
            yield return Until(() => friend.GetComponentInChildren<SkinnedMeshRenderer>() != null || friend.GetComponentInChildren<MeshRenderer>() != null, "she has a body");
            yield return new WaitForSeconds(3f);
            Assert.Greater(math.distance(other.Party.Run.Me.Radish.Position.xz, other.Party.Run.Map.Start), 0.5f);
            Assert.Less(math.distance(friend.State.Position, driver.Run.Players[1].Radish.Position), 1.5f);
            Assert.AreEqual(1, root.Q("friends").childCount);

            // Two bunnies in one place are seen side by side.
            for (int i = 0; i < 20; i++)
            {
                Put(driver, driver.Run.Players[1].Radish.Position.xz);
                yield return null;
            }
            Assert.GreaterOrEqual(math.distance(friend.State.Position.xz, driver.State.Position.xz), SmoothFollow.Elbows - 0.02f);

            // A pause over there is a wait over here.
            other.Party.Pause(true);
            yield return Until(() => IsShown(root.Q("waiting")), "the wait is shown");
            StringAssert.Contains(driver.Content.Bunnies[2].Title, root.Q<Label>("waiting-title").text);
            float clock = driver.Run.Clock;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(clock, driver.Run.Clock);
            other.Party.Pause(false);
            yield return Until(() => driver.Moving && !IsShown(root.Q("waiting")), "it goes on");

            // And the other way round.
            driver.Pause();
            yield return Until(() => other.Party.IsHeldBy(0), "the friend waits for the host");
            Assert.IsTrue(IsShown(root.Q("paused-together")));
            driver.CarryOn();
            yield return Until(() => other.Party.IsMoving, "the friend goes on");

            // Nobody waits for ever.
            other.IsStuck = true;
            yield return Until(() => IsShown(root.Q("waiting-go-on")), "a quiet phone is noticed");
            yield return Submit("waiting-go-on");
            yield return Until(() => driver.Moving, "on without her");
            yield return null;
            Assert.IsTrue(driver.Run.Players[1].HasLeft);
            Assert.IsFalse(friend.gameObject.activeSelf);
            Assert.AreEqual(0, root.Q("friends").childCount);

            driver.Pause();
            yield return null;
            Assert.IsTrue(IsShown(root.Q("paused")));
            Assert.IsFalse(IsShown(root.Q("paused-together")), "nobody is left to wait");
            driver.GoToTitle();
            yield return null;
            yield return null;
            Assert.IsNull(driver.Party);
            Assert.IsTrue(IsShown(root.Q("title")));
            Assert.AreEqual((own, ownClock), (driver.Run.Seed, driver.Run.Clock), "the run that was waiting still is");
            Assert.IsTrue(driver.CanCarryOn);
            Assert.IsNull(Object.FindObjectsByType<FriendRabbit>(FindObjectsInactive.Include).FirstOrDefault(), "she is gone with her garden");
            Assert.IsEmpty(driver.Burrow.BestRuns(driver.Content.Map), "a run together is on no list");
            Object.Destroy(other.gameObject);
        }

        [UnityTest]
        public IEnumerator FourWordsLeadToAFriendsGarden()
        {
            NeedsANetwork();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            RunContent content = driver.Content;
            ulong key = GameKey.ForHost(LocalNetwork.Homes()[0].Address.GetAddressBytes()[3], 99);
            var host = new HostParty(content, Application.version, new Friend { Bunny = 1, Hat = Friend.NoHat }, new LocalDoor(), key);
            OtherPhone other = OtherPhone.With(host);

            yield return Submit("title-together");
            yield return Submit("together-join");
            foreach (string word in FamilySeed.Say(key).Split(' ')) yield return Tap(root.Q("join"), word);
            yield return Tap(root.Q("join"), "Join");
            yield return Until(() => driver.Party is GuestParty && driver.Party.Friends.Count == 2, "she is in");
            yield return null;
            Assert.IsTrue(IsShown(root.Q("lobby")));
            Assert.IsFalse(IsShown(root.Q("lobby-start")), "that is for the host");
            Assert.IsFalse(IsShown(root.Q("lobby-key")));

            // The host's phone needs a while to lay out its garden. She has hers by then, and nobody is having a rest.
            host.Start(5, Run.QuickHopLength, content.Map, Burrow.FreeItems(content));
            other.IsStuck = true;
            yield return Until(() => driver.IsShared, "her garden is there");
            for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;)
            {
                yield return null;
                Assert.IsFalse(driver.Moving, "not before the host");
                Assert.IsFalse(IsShown(root.Q("waiting")), "a slow start is no news");
            }
            yield return Until(() => IsShown(root.Q("waiting")), "but a very slow one is");
            other.IsStuck = false;
            yield return Until(() => driver.Moving && !IsShown(root.Q("waiting")), "off they go");
            Assert.IsTrue(driver.Run.IsCopy);
            Assert.AreEqual(1, Object.FindAnyObjectByType<FriendRabbit>().Bunny);
            float3 start = driver.State.Position;
            InputSystemPush(Vector2.up);
            yield return new WaitForSeconds(1.5f);
            Assert.Greater(math.distance(driver.State.Position, start), 4f, "her own bunny does what she wants");
            Assert.Less(math.distance(driver.State.Position, host.Run.Players[1].Radish.Position), 2.5f, "and the host agrees");
            InputSystemPush(Vector2.zero);

            // When one has cards to pick from, the other waits.
            other.Dawdles = true;
            Time.timeScale = 4f;
            bool picking = false;
            yield return Until(() =>
            {
                if (!picking) Assert.IsFalse(IsShown(root.Q("cards")), "she has nothing to pick from");
                picking = driver.Run.Me.IsChoosing;
                if (picking) driver.Choose(0);
                return IsShown(root.Q("waiting"));
            }, "the host is slow to pick", 60f);
            Time.timeScale = 1f;
            StringAssert.Contains(content.Bunnies[1].Title, root.Q<Label>("waiting-title").text);
            Assert.IsFalse(IsShown(root.Q("waiting-go-on")), "only the host can go on without somebody");
            other.Dawdles = false;

            // After the end, the host opens the lobby again, and she is still in it.
            yield return Until(() =>
            {
                if (driver.Run.Me.IsChoosing) driver.Choose(0);
                return driver.Moving;
            }, "they go on");
            typeof(Run).GetProperty("Phase").SetValue(host.Run, RunPhase.Won);
            yield return Until(() => driver.Run.Phase == RunPhase.Won, "they have won");
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(IsShown(root.Q("waiting")), "first she sees the boss fall asleep");
            yield return Until(() => IsShown(root.Q("waiting")), "the host picks");
            StringAssert.StartsWith("You won!", root.Q<Label>("waiting-line").text);
            host.Run.GoHome();
            yield return Until(() => IsShown(root.Q("over")), "the end is shown here too");
            Assert.IsFalse(IsShown(root.Q("again")), "that is for the host");
            int clover = driver.Burrow.Clover;
            Assert.AreEqual(driver.Run.Clover, clover, "paid for once");
            host.BackToLobby();
            yield return Until(() => IsShown(root.Q("lobby")), "the lobby again");
            Assert.AreEqual(clover, driver.Burrow.Clover);

            Object.Destroy(other.gameObject);
            yield return Until(() => IsShown(root.Q("parted")), "the host went home");
            Assert.AreEqual("The host has gone home", root.Q<Label>("parted-line").text);
            yield return Submit("parted-done");
            Assert.IsTrue(IsShown(root.Q("title")));
            Assert.IsNull(driver.Party);

            void InputSystemPush(Vector2 stick) => UnityEngine.InputSystem.InputSystem.QueueStateEvent(_pad, new GamepadState { leftStick = stick });
        }

        [UnityTest]
        public IEnumerator ARunThatTheHostCutsShortIsStillOnNoListAndCostsNothing()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            RunContent content = driver.Content;
            driver.Play(Run.FullLength);
            yield return new WaitForSeconds(1f);
            driver.Pause();
            yield return null;
            driver.GoToTitle();
            yield return null;
            ulong own = driver.Run.Seed;

            const ulong key = 12;
            var host = new HostParty(content, Application.version, new Friend { Bunny = 1, Hat = Friend.NoHat }, new LocalDoor(), key);
            OtherPhone other = OtherPhone.With(host);
            using (var call = LocalNetwork.Call(new[] { IPAddress.Loopback }, 5f))
            {
                ILink link = null;
                yield return Until(() => call.TryTake(out link), "the door opens");
                driver.Join(new GuestParty(content, Application.version, driver.Self, link, key, CallHere));
            }
            yield return Until(() => driver.Party.Friends.Count == 2, "she is in");
            host.Start(5, Run.FullLength, content.Map, Burrow.FreeItems(content));
            yield return Until(() =>
            {
                if (driver.Run.Me.IsChoosing) driver.Choose(0);
                return driver.IsShared && driver.Run.Defeats > 0 && driver.Run.Clock > 11f;
            }, "a few splats, and time enough for a Clover", 40f);

            host.BackToLobby();
            yield return Until(() => driver.InLobby && driver.OnTitle, "back in the lobby, with no results in between");
            Assert.IsEmpty(driver.Burrow.BestRuns(content.Map));
            Assert.AreEqual(0, driver.Burrow.Best);
            Assert.Greater(driver.Burrow.Clover, 0, "but paid for");

            // The lobby and the goodbye arrive together.
            host.Start(6, Run.FullLength, content.Map, Burrow.FreeItems(content));
            yield return Until(() => driver.Moving, "off they go again");
            host.BackToLobby();
            host.Update(0.01f);
            Object.Destroy(other.gameObject);
            yield return Until(() => driver.Party == null, "the host went home");
            Assert.AreEqual((own, false), (driver.Run.Seed, driver.Run.IsCopy), "her own run is still waiting");
            Assert.IsTrue(driver.CanCarryOn);
            Assert.IsEmpty(driver.Burrow.BestRuns(content.Map));
        }

        [UnityTest]
        public IEnumerator AFlopIsNotTheEndWhileFriendsAreAbout()
        {
            NeedsANetwork();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var banner = root.Q<Label>("banner");
            yield return Submit("title-together");
            yield return Submit("together-host");
            OtherPhone[] others = { Knock(driver, new Friend { Bunny = 1, Hat = Friend.NoHat }), Knock(driver, new Friend { Bunny = 3, Hat = Friend.NoHat }) };
            yield return Until(() => driver.Party.Friends.Count == 3, "both come in");
            yield return null;
            yield return Submit("lobby-start");
            yield return Until(() => driver.Moving, "off they go");

            Flop(driver.Run.Players[1]);
            yield return Until(() => banner.text == $"{driver.Content.Bunnies[1].Title} flopped! Stand close to help", "everybody is told");
            yield return Until(() => others[1].Party.Run.Players[1].IsDown, "on the other phones too");

            // Whoever comes to help does not push her along the ground.
            FriendRabbit lying = Object.FindObjectsByType<FriendRabbit>(FindObjectsInactive.Exclude).Single(friend => friend.Bunny == 1);
            for (int i = 0; i < 20; i++)
            {
                Put(driver, driver.Run.Players[1].Radish.Position.xz);
                yield return null;
            }
            Assert.IsTrue(driver.Run.Players[1].IsDown);
            Assert.Less(math.distance(lying.State.Position.xz, driver.Run.Players[1].Radish.Position.xz), 0.1f);

            Flop(driver.Run.Me);
            yield return Until(() => driver.IsFlopped, "now her own bunny too");
            yield return Until(() => banner.text.StartsWith("You flopped!"), "she is told what to do");
            typeof(RunPlayer).GetMethod("GetUp", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(driver.Run.Players[1], new object[] { 3 });
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(driver.Run.Players[1].IsUp);
            StringAssert.StartsWith("You flopped!", banner.text, "that is what matters to whoever lies there");
            Assert.IsTrue(banner.ClassListContains("banner-shown"));
            Assert.AreEqual(RunPhase.Playing, driver.Run.Phase);
            Assert.IsFalse(IsShown(root.Q("over")));
            foreach (OtherPhone other in others) Object.Destroy(other.gameObject);

            static void Flop(RunPlayer player) => typeof(RunPlayer).GetProperty("Hearts").SetValue(player, 0);
        }

        [UnityTest]
        public IEnumerator WrongWordsDoNotOpenTheDoor()
        {
            NeedsANetwork();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            byte ending = LocalNetwork.Homes()[0].Address.GetAddressBytes()[3];
            OtherPhone other = OtherPhone.With(new HostParty(driver.Content, Application.version, new Friend { Hat = Friend.NoHat }, new LocalDoor(), GameKey.ForHost(ending, 1)));
            yield return Submit("title-together");
            yield return Submit("together-join");
            foreach (string word in FamilySeed.Say(GameKey.ForHost(ending, 2)).Split(' ')) yield return Tap(root.Q("join"), word);
            yield return Tap(root.Q("join"), "Join");
            yield return Until(() => IsShown(root.Q("parted")), "she is told");
            Assert.AreEqual("Those are not the right words. Have another look at your friend's screen", root.Q<Label>("parted-line").text);
            Assert.AreEqual(1, other.Party.Friends.Count);
            Object.Destroy(other.gameObject);
        }

        [UnityTest]
        public IEnumerator WithoutARelayTheInternetIsNotMentioned()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            // Somebody may have had another version before.
            driver.Settings.FarFriends = true;
            yield return Submit("title-grown-ups");
            yield return DoTheSum(root);
            Assert.IsTrue(IsShown(root.Q("offer")));
            Assert.IsFalse(IsShown(root.Q("grown-ups-far")) || IsShown(root.Q("far")));
            yield return Submit("offer-done");
            yield return Submit("title-together");
            Assert.IsFalse(IsShown(root.Q("together-far")));
            StringAssert.DoesNotContain("internet", root.Q<Label>("together-hint").text);
            yield return Submit("together-join");
            StringAssert.DoesNotContain("six", root.Q<Label>("join-hint").text);
            for (int i = 0; i < 6; i++) yield return Tap(root.Q("join"), FamilySeed.Words[i]);
            Assert.AreEqual(4, root.Q("join").Q("seed-slots").Query<Label>().ToList().Count(IsShown));
            Assert.IsTrue(root.Q("join").Q<Button>("seed-play").enabledSelf);
        }

        [UnityTest]
        public IEnumerator AGrownUpDecidesAboutTheInternet()
        {
            OurRelay.Address = new Relay("127.0.0.1", 1);
            yield return Load("Run");
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var far = root.Q<Button>("far-friends");

            // A friend with six words is told what to do.
            yield return Submit("title-together");
            Assert.IsFalse(IsShown(root.Q("together-far")));
            StringAssert.Contains("grown-up", root.Q<Label>("together-hint").text);
            yield return Submit("together-join");
            yield return Tap(root.Q("join"), "Join");
            Assert.IsNull(CallOf(), "not without any words");
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(i > 4 ? 6 : 4, root.Q("join").Q("seed-slots").Query<Label>().ToList().Count(IsShown), "only those who need six see six");
                Assert.AreEqual(i == 4, root.Q("join").Q<Button>("seed-play").enabledSelf, $"{i} words");
                yield return Tap(root.Q("join"), FamilySeed.Words[i]);
            }
            yield return Tap(root.Q("join"), "Join");
            StringAssert.Contains("grown-up", root.Q<Label>("join-hint").text);
            Assert.IsNull(CallOf(), "nobody is called");
            yield return Tap(root.Q("join"), "Back");
            yield return Submit("together-back");

            yield return Submit("title-grown-ups");
            Assert.IsFalse(IsShown(far) || IsShown(root.Q("grown-ups-far")), "only behind the sum");
            yield return DoTheSum(root);
            yield return Submit("grown-ups-far");
            Assert.IsTrue(IsShown(far));
            StringAssert.EndsWith("Off", far.text);
            StringAssert.Contains("127.0.0.1", root.Q<Label>("far-line").text, "it says who is in between");
            yield return Submit("far-friends");
            StringAssert.EndsWith("On", far.text);
            Assert.IsTrue(Settings.Load().FarFriends);
            yield return Submit("far-back");
            yield return Submit("offer-done");
            yield return Submit("title-together");
            Assert.IsTrue(IsShown(root.Q("together-far")));
            StringAssert.Contains("internet", root.Q<Label>("together-hint").text);

            // There is nothing at this address.
            yield return Submit("together-far");
            yield return Until(() => root.Q<Label>("together-hint").text.Contains("online"), "the host is told");
            Assert.IsTrue(IsShown(root.Q("together")));
            yield return Submit("together-join");
            yield return Tap(root.Q("join"), "Join");
            Assert.IsNotNull(CallOf());
            yield return Until(() => root.Q<Label>("join-hint").text.StartsWith("Nobody answered"), "and so is the friend", 20f);
            StringAssert.DoesNotContain("Wi-Fi", root.Q<Label>("join-hint").text);

            object CallOf()
            {
                const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
                object screen = typeof(RunScreens).GetField("_together", hidden).GetValue(Object.FindAnyObjectByType<RunScreens>());
                return screen.GetType().GetField("_call", hidden).GetValue(screen);
            }
        }

        [UnityTest]
        public IEnumerator TheBackButtonHangsUp()
        {
            // A relay that is slow to answer.
            var relay = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            relay.Start();
            OurRelay.Address = new Relay("127.0.0.1", ((IPEndPoint)relay.LocalEndpoint).Port);
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Settings.FarFriends = true;

            yield return Submit("title-together");
            yield return Submit("together-far");
            yield return Until(() => relay.Pending(), "the relay is asked for a room");
            yield return Press(GamepadButton.Start);
            Assert.IsTrue(IsShown(root.Q("title")));
            yield return Answer();
            Assert.IsFalse(driver.InLobby, "no garden opens behind her back");
            Assert.IsTrue(IsShown(root.Q("title")));

            yield return Submit("title-together");
            yield return Submit("together-join");
            for (int i = 0; i < 6; i++) yield return Tap(root.Q("join"), FamilySeed.Words[i]);
            yield return Tap(root.Q("join"), "Join");
            yield return Until(() => relay.Pending(), "the relay is asked for a friend");
            yield return Press(GamepadButton.Start);
            yield return Answer();
            Assert.IsNull(driver.Party, "nor is she taken to one");
            Assert.IsTrue(IsShown(root.Q("title")));
            relay.Stop();

            IEnumerator Answer()
            {
                using System.Net.Sockets.Socket line = relay.AcceptSocket();
                line.Send(System.Text.Encoding.ASCII.GetBytes("OK\n"));
                yield return new WaitForSeconds(1f);
            }
        }

        [UnityTest]
        public IEnumerator AGardenIsOpenToAFriendFarAway()
        {
            OurRelay.Address = new Relay("127.0.0.1", 1);
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Settings.FarFriends = true;
            yield return Submit("title-together");
            yield return Submit("together-far");
            yield return Until(() => root.Q<Label>("together-hint").text.Contains("is the relay switched on"), "nobody has started the relay");

            using var relay = new RealRelay();
            OurRelay.Address = relay.Address;
            yield return Submit("together-far");
            yield return Until(() => driver.InLobby, "the relay has a room");
            yield return null;
            Assert.IsTrue(IsShown(root.Q("lobby")));
            Assert.AreEqual(6, root.Q("lobby-key").childCount);
            StringAssert.Contains("six words", root.Q<Label>("lobby-hint").text);

            OtherPhone other = Knock(driver, new Friend { Bunny = 2, Hat = Friend.NoHat });
            yield return Until(() => driver.Party.Friends.Count == 2, "the friend comes in");
            new GameObject("Thumb").AddComponent<QuickThumb>().Driver = driver;
            yield return null;
            yield return Submit("lobby-start");
            yield return Until(() => driver.Moving && other.Party.IsMoving, "both are off");
            yield return new WaitForSeconds(3f);
            Assert.Less(math.distance(Object.FindAnyObjectByType<FriendRabbit>().State.Position, driver.Run.Players[1].Radish.Position), 1.5f);

            // Every line breaks at once.
            relay.Restart();
            yield return Until(() => IsShown(root.Q("waiting")), "the wait is shown");
            StringAssert.Contains("internet", root.Q<Label>("waiting-line").text);
            yield return Until(() => driver.Moving && other.Party.IsMoving, "they have found each other again", 15f);
            Assert.IsFalse(driver.Run.Players[1].HasLeft);
            Object.Destroy(other.gameObject);
        }

        [UnityTest]
        public IEnumerator SixWordsLeadToAGardenFarAway()
        {
            using var relay = new RealRelay();
            OurRelay.Address = relay.Address;
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Settings.FarFriends = true;
            var door = new RelayDoor(relay.Address, () => 321);
            yield return Until(() => door.HasRoom, "the relay has a room");
            ulong key = GameKey.ForRoom(door.Room, 4567);
            var host = new HostParty(driver.Content, Application.version, new Friend { Bunny = 1, Hat = Friend.NoHat }, door, key);
            OtherPhone other = OtherPhone.With(host);

            yield return Submit("title-together");
            yield return Submit("together-join");
            foreach (string word in GameKey.Say(key).Split(' ')) yield return Tap(root.Q("join"), word);
            yield return Tap(root.Q("join"), "Join");
            yield return Until(() => driver.Party is GuestParty && driver.Party.Friends.Count == 2, "she is in");
            host.Start(5, Run.QuickHopLength, driver.Content.Map, Burrow.FreeItems(driver.Content));
            yield return Until(() => driver.Moving, "off they go");

            // The host's phone is gone for good, and nobody has said goodbye.
            other.IsStuck = true;
            relay.Dispose();
            yield return Until(() => IsShown(root.Q("waiting")), "the wait is shown");
            StringAssert.Contains("internet", root.Q<Label>("waiting-line").text);
            typeof(Party).GetProperty(nameof(Party.End)).SetValue(driver.Party, PartyEnd.LostTouch);
            yield return Until(() => IsShown(root.Q("parted")), "she is on her own");
            StringAssert.DoesNotContain("Wi-Fi", root.Q<Label>("parted-line").text);
            Object.Destroy(other.gameObject);
        }

        [UnityTest]
        public IEnumerator EveryPageForFriendsFitsEveryPhone([Values] bool desk)
        {
            Desk.Is = desk;
            NeedsANetwork();
            var wrong = new List<string>();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Burrow.HasFullGame = true;
            while (driver.NextMap.Title.Length < driver.Content.Maps.Max(map => map.Title.Length)) driver.SwapMap();
            yield return Submit("title-together");
            yield return OnEveryPhone("together", "together-join", wrong);
            yield return Submit("together-join");
            yield return OnEveryPhone("join", "seed-play", wrong);
            yield return Tap(root.Q("join"), "Back");
            yield return Submit("together-host");
            OtherPhone[] others = Enumerable.Range(1, 3).Select(bunny => Knock(driver, new Friend { Bunny = bunny, Hat = Friend.NoHat })).ToArray();
            yield return Until(() => driver.Party.Friends.Count == 4, "a full house");
            yield return OnEveryPhone("lobby", "lobby-map", wrong);
            yield return Submit("lobby-start");
            yield return Until(() => driver.Moving, "off they go");
            foreach (OtherPhone other in others) other.Party.Pause(true);
            yield return Until(() => IsShown(root.Q("waiting-go-on")) && driver.Party.IsHeldBy(3), "all three rest");
            yield return OnEveryPhone("waiting", "waiting-go-on", wrong);
            driver.GoToTitle();
            driver.Parted = PartyEnd.LostTouch;
            yield return null;
            yield return null;
            yield return OnEveryPhone("parted", "parted-done", wrong);
            foreach (OtherPhone other in others) Object.Destroy(other.gameObject);

            // Over the internet there are more buttons and more words.
            using var relay = new RealRelay();
            OurRelay.Address = relay.Address;
            yield return Submit("parted-done");
            yield return Submit("title-together");
            yield return OnEveryPhone("together", "together-hint", wrong);
            driver.Settings.FarFriends = true;
            yield return Submit("together-back");
            yield return Submit("title-together");
            yield return OnEveryPhone("together", "together-far", wrong);
            yield return Submit("together-join");
            string longest = FamilySeed.Words.OrderByDescending(word => word.Length).First();
            for (int i = 0; i < 6; i++) yield return Tap(root.Q("join"), longest);
            yield return OnEveryPhone("join", "seed-play", wrong);
            yield return Tap(root.Q("join"), "Back");
            yield return Submit("together-far");
            yield return Until(() => driver.InLobby, "the relay has a room");
            foreach (Label word in root.Q("lobby-key").Query<Label>().ToList()) word.text = longest;
            yield return OnEveryPhone("lobby", "lobby-map", wrong);
            driver.GoToTitle();
            yield return null;
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>Presses the button that says this.</summary>
        private static IEnumerator Tap(VisualElement page, string text)
        {
            Button button = page.Query<Button>().ToList().Single(one => one.text == text);
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
            yield return null;
            yield return null;
        }
    }
}
#endif
