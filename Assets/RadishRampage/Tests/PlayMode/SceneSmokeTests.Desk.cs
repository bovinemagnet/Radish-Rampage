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
            new Vector2Int(900, 900), new Vector2Int(640, 360), new Vector2Int(3440, 1440), new Vector2Int(6016, 3384)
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
            foreach (string key in new[] { "WASD", "Space", "F ", "right mouse button", "Esc" }) StringAssert.Contains(key, moves);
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
        public IEnumerator AClickOnTheClockPauses()
        {
            Desk.Is = true;
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Load("Run");
            var driver = Object.FindAnyObjectByType<RunDriver>();
            VisualElement root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            driver.Play(Run.FullLength);
            yield return null;
            yield return null;
            Vector2 clock = root.Q("clock").worldBound.center * (Screen.height / root.layout.height);

            yield return Click(new Vector2(Screen.width * 0.3f, Screen.height * 0.4f));
            Assert.IsFalse(driver.Paused, "only the clock does");
            yield return Click(new Vector2(clock.x, Screen.height - clock.y));
            Assert.IsTrue(driver.Paused);

            driver.GoToTitle();
            yield return null;
            yield return Click(new Vector2(clock.x, Screen.height - clock.y));
            Assert.IsTrue(driver.OnTitle && !driver.Paused, "there is no clock on the title");
            InputSystem.RemoveDevice(mouse);

            IEnumerator Click(Vector2 at)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
                yield return null;
                yield return null;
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
