#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RadishRampage.Tests
{
    // The game on a computer, with a keyboard and a mouse.
    public partial class SceneSmokeTests
    {
        // Full screen on most kinds of computer, and windows that somebody has pulled out of shape.
        private static readonly Vector2Int[] Windows =
        {
            new Vector2Int(1440, 810), new Vector2Int(2880, 1864), new Vector2Int(3024, 1964), new Vector2Int(1440, 900), new Vector2Int(1024, 768),
            new Vector2Int(900, 900), new Vector2Int(640, 360), new Vector2Int(3440, 1440), new Vector2Int(6016, 3384),
            new Vector2Int(2560, 1440), new Vector2Int(1920, 1080), new Vector2Int(1919, 1079), new Vector2Int(2048, 1536)
        };

        private static Vector2Int[] Screens => Desk.Is ? Windows : Phones;

        [UnityTest]
        public IEnumerator AComputerNeverTalksOfThumbsOrThePaw()
        {
            Desk.Is = true;
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var wrong = new List<string>();

            string moves = root.Q<Label>("title-moves").text;
            foreach (string key in new[] { "WASD", "Space", "F ", "mouse looks round", "Esc" }) StringAssert.Contains(key, moves);
            Look("title");
            foreach ((string open, string close) in new[] { ("title-together", "together-back"), ("title-family", "seed-back"), ("title-burrow", null), ("burrow-hats", "burrow-done"), ("title-settings", null) })
            {
                yield return Submit(open);
                Look(open);
                if (close != null) yield return Submit(close);
            }
            Assert.IsFalse(IsShown(root.Q("hand")) || IsShown(root.Q("button-size")), "there are no buttons to move");
            string before = root.Q<Button>("tunnel-most").text;
            yield return Submit("tunnel-most");
            Assert.AreNotEqual(before, root.Q<Button>("tunnel-most").text, "the other settings still work");
            yield return Submit("mouse-speed");
            Assert.AreEqual(160, Settings.Load().MousePercent);
            yield return Submit("settings-sliders");
            yield return Submit("dials-done");
            yield return Submit("settings-done");

            driver.Play(Run.FullLength);
            yield return null;
            var keys = InputSystem.AddDevice<Keyboard>();
            yield return Hold(keys, 0.1f, Key.F);
            yield return null;
            StringAssert.Contains("hold F", root.Q<Label>("banner").text);
            InputSystem.RemoveDevice(keys);
            Assert.IsEmpty(wrong, string.Join("\n", wrong));

            void Look(string page) => wrong.AddRange(root.Query<TextElement>().Where(IsShown).ToList().Select(words => words.text)
                .Where(words => System.Text.RegularExpressions.Regex.IsMatch(words, @"\b(tap|thumbs?|paw|this phone|both phones)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                .Select(words => $"{page}: {words}"));
        }

        [UnityTest]
        public IEnumerator AComputerShowsNoButtonsForThumbsButHowFullTheThumpIs([Values] bool desk)
        {
            Desk.Is = desk;
            yield return Load("Run");
            Object.FindAnyObjectByType<RunDriver>().Play(Run.FullLength);
            yield return null;
            yield return null;
            Transform overlay = Object.FindAnyObjectByType<TouchOverlay>().transform;
            Assert.AreEqual(!desk, overlay.Find("Binky button").gameObject.activeInHierarchy);
            Assert.AreEqual(desk, overlay.Find("Thump key").gameObject.activeInHierarchy, "says which key it is");
            var paw = (RectTransform)overlay.Find("Thump charge");
            Assert.IsTrue(paw.gameObject.activeInHierarchy);
            float size = paw.sizeDelta.y / Screen.height;
            if (desk) Assert.That(size, Is.InRange(0.08f, 0.13f), "there to be looked at, and not to be pressed");
            else Assert.Greater(size, 0.15f);
            foreach (string part in new[] { "Thump charge", "Thump key" })
            {
                var disc = (RectTransform)overlay.Find(part);
                if (!disc.gameObject.activeInHierarchy) continue;
                Vector2 middle = disc.anchoredPosition, half = disc.sizeDelta / 2f;
                Assert.IsTrue(middle.x - half.x > 0f && middle.y - half.y > 0f && middle.x + half.x < Screen.width && middle.y + half.y < Screen.height, $"{part} is on the screen");
            }
        }

        /// <summary>
        /// The camera shows her at the same share of the height on every screen, so what stands around her has to keep to it too.
        /// Her middle is at 0.57 and her feet are at 0.657.
        /// </summary>
        [UnityTest]
        public IEnumerator TheTitleKeepsClearOfHerOnEveryPhoneAndInEveryWindow([Values] bool desk)
        {
            Desk.Is = desk;
            yield return Load("Run");
            var document = Object.FindAnyObjectByType<UIDocument>();
            VisualElement root = document.rootVisualElement;
            var wrong = new List<string>();
            foreach (Vector2Int window in Screens)
            {
                var screen = new RenderTexture(window.x, window.y, 0);
                document.panelSettings.targetTexture = screen;
                for (int frame = 0; frame < 3; frame++) yield return null;
                float arrows = root.Q(className: "picker-button").worldBound.center.y / root.layout.height, buttons = root.Q("play").worldBound.yMin / root.layout.height;
                if (Mathf.Abs(arrows - 0.57f) > 0.01f || buttons < 0.665f || buttons > 0.69f) wrong.Add($"{window}: arrows at {arrows:0.0000}, buttons at {buttons:0.0000} of the height, their row at {root.Q("play").parent.layout.y:0.00} of {root.layout.height:0.00}");
                document.panelSettings.targetTexture = null;
                Object.Destroy(screen);
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        /// <summary>What is made for thumbs on a small screen is far too big on a large one.</summary>
        [UnityTest]
        public IEnumerator ABigWindowHasSmallerButtonsAndTheWholeBurrowAtOnce([Values] bool desk)
        {
            Desk.Is = desk;
            yield return Load("Run");
            var document = Object.FindAnyObjectByType<UIDocument>();
            VisualElement root = document.rootVisualElement;
            Object.FindAnyObjectByType<RunDriver>().Burrow.HasFullGame = true;
            yield return Submit("title-burrow");
            float small = 0f, big = 0f;
            foreach (Vector2Int window in new[] { new Vector2Int(1280, 720), new Vector2Int(2560, 1440) })
            {
                var screen = new RenderTexture(window.x, window.y, 0);
                document.panelSettings.targetTexture = screen;
                for (int frame = 0; frame < 4; frame++) yield return null;
                (small, big) = (big, root.Q("burrow-done").worldBound.height / root.layout.height);
                if (window.y > 1000)
                {
                    var shelf = root.Q<ScrollView>("shelf");
                    int inSight = shelf.Children().Count(tile => tile.worldBound.yMax <= shelf.contentViewport.worldBound.yMax + 1f);
                    Assert.Greater(shelf.childCount, 15);
                    Assert.AreEqual(desk, inSight == shelf.childCount, $"{inSight} of {shelf.childCount} are in sight");
                }
                document.panelSettings.targetTexture = null;
                Object.Destroy(screen);
            }
            if (desk) Assert.AreEqual(0.75f, big / small, 0.01f);
            else Assert.AreEqual(small, big, 1e-3f, "a phone is as small as it was, however many dots it has");
        }

        [UnityTest]
        public IEnumerator EveryMoveHasAKey()
        {
            Desk.Is = true;
            var keys = InputSystem.AddDevice<Keyboard>();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Play(Run.FullLength);
            yield return null;

            float3 from = driver.State.Position;
            yield return Hold(keys, 1f, Key.W);
            Assert.Greater(math.distance(from, driver.State.Position), 3f, "W runs");

            float ground = driver.State.Position.y, highest = ground;
            yield return Hold(keys, 0.1f, Key.Space);
            for (float left = 0.6f; left > 0f; left -= Time.deltaTime)
            {
                yield return null;
                highest = math.max(highest, driver.State.Position.y);
            }
            Assert.Greater(highest - ground, 0.8f, "Space jumps");
            yield return new WaitForSeconds(1.5f);

            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.F));
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(driver.DigDepth, 0f, "holding F digs");
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;

            yield return Hold(keys, 0.1f, Key.Escape);
            Assert.IsTrue(driver.Paused, "Esc pauses");
            InputSystem.RemoveDevice(keys);
        }

        [UnityTest]
        public IEnumerator TheArrowsRunJustLikeWASD()
        {
            Desk.Is = true;
            var keys = InputSystem.AddDevice<Keyboard>();
            yield return Load("Run");
            var input = Object.FindAnyObjectByType<PlayerInput>();
            Object.FindAnyObjectByType<RunDriver>().Play(Run.FullLength);
            yield return null;
            foreach ((Key letter, Key arrow, float2 way) in new[]
            {
                (Key.W, Key.UpArrow, new float2(0f, 1f)), (Key.S, Key.DownArrow, new float2(0f, -1f)),
                (Key.A, Key.LeftArrow, new float2(-1f, 0f)), (Key.D, Key.RightArrow, new float2(1f, 0f))
            })
                foreach (Key key in new[] { letter, arrow })
                {
                    InputSystem.QueueStateEvent(keys, new KeyboardState(key));
                    yield return null;
                    yield return null;
                    Assert.AreEqual(way, input.Move, $"{key}");
                }
            InputSystem.RemoveDevice(keys);
        }

        [UnityTest]
        public IEnumerator TheMouseLooksRoundByItselfOnlyOnAComputer([Values] bool desk)
        {
            Desk.Is = desk;
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Load("Run");
            var view = Object.FindAnyObjectByType<FollowCamera>();
            Object.FindAnyObjectByType<RunDriver>().Play(Run.FullLength);
            yield return null;
            yield return null;

            float yaw = view.Orbit.Yaw, pitch = view.Orbit.Pitch;
            yield return Slide(new Vector2(700f, 300f), 1);
            Assert.AreEqual(yaw, view.Orbit.Yaw, "the first move has the pointer's own jump to the middle in it");
            Assert.AreEqual(pitch, view.Orbit.Pitch);

            yield return Slide(new Vector2(15f, 0f), 20);
            if (desk) Assert.That(math.degrees(view.Orbit.Yaw - yaw), Is.InRange(15f, 60f), "to the right");
            else Assert.AreEqual(yaw, view.Orbit.Yaw, "a phone's mouse has to drag");
            yield return Slide(new Vector2(0f, 10f), 5);
            if (desk) Assert.Less(view.Orbit.Pitch, pitch, "up");
            if (desk)
            {
                float usual = math.abs(Mathf.DeltaAngle(0f, math.degrees(view.Orbit.Yaw - yaw)));
                var driver = Object.FindAnyObjectByType<RunDriver>();
                driver.Settings.MousePercent = 160;
                driver.KeepSettings();
                yaw = view.Orbit.Yaw;
                yield return Slide(new Vector2(15f, 0f), 20);
                Assert.AreEqual(1.6f, math.degrees(view.Orbit.Yaw - yaw) / usual, 0.05f, "faster for whoever likes it");
            }

            yaw = view.Orbit.Yaw;
            yield return Slide(new Vector2(-15f, 0f), 20, true);
            Assert.Less(view.Orbit.Yaw, yaw, "dragging works on both");
            InputSystem.RemoveDevice(mouse);

            IEnumerator Slide(Vector2 by, int times, bool drag = false)
            {
                for (int i = 0; i < times; i++)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { delta = by }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right, drag));
                    yield return null;
                }
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ThePointerIsAwayOnlyWhileThereIsNothingToClick()
        {
            Desk.Is = true;
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            var input = Object.FindAnyObjectByType<PlayerInput>();
            yield return PointerIsAway(false, "on the title");
            driver.Play(Run.FullLength);
            yield return PointerIsAway(true, "running");
            driver.Pause();
            yield return PointerIsAway(false, "paused");
            driver.CarryOn();
            yield return PointerIsAway(true, "carrying on");

            // Somebody goes to another window, and comes back.
            input.SendMessage("OnApplicationFocus", false);
            driver.SendMessage("OnApplicationPause", true);
            Assert.IsFalse(input.HoldsPointer, "at once, for the other window");
            driver.SendMessage("OnApplicationPause", false);
            yield return PointerIsAway(false, "back, and paused");
            driver.CarryOn();
            yield return PointerIsAway(true, "carrying on again");

            Time.timeScale = 8f;
            while (driver.Run.Phase != RunPhase.Choosing) yield return null;
            Time.timeScale = 1f;
            yield return PointerIsAway(false, "at the cards");
            while (driver.Run.Phase == RunPhase.Choosing) driver.Run.Choose(0);
            yield return PointerIsAway(true, "after the cards");
            driver.Pause();
            yield return null;
            driver.GoToTitle();
            yield return PointerIsAway(false, "home again");

            // Unity does not lock a real pointer in a test, which has no window.
            IEnumerator PointerIsAway(bool wanted, string when)
            {
                yield return null;
                yield return null;
                Assert.AreEqual(wanted, input.HoldsPointer, when);
            }
        }

        /// <summary>A computer closes a game without putting it away first.</summary>
        [UnityTest]
        public IEnumerator G8_NothingIsLostWhenTheWindowIsClosed()
        {
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            driver.Play(Run.FullLength);
            yield return new WaitForSeconds(2f);
            driver.SendMessage("OnApplicationQuit");
            float clock = driver.Run.Clock;
            Assert.Greater(clock, 1f);

            yield return Load("Run");
            driver = Object.FindAnyObjectByType<RunDriver>();
            Assert.IsTrue(driver.CanCarryOn);
            Assert.AreEqual(clock, driver.Run.Clock);
        }

        private static IEnumerator Hold(Keyboard keys, float seconds, params Key[] down)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(down));
            yield return new WaitForSecondsRealtime(seconds);
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
            yield return null;
        }
    }
}
#endif
