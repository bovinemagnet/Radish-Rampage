using NUnit.Framework;
using UnityEngine;

namespace RadishRampage.Tests
{
    public class HudTests
    {
        [Test]
        public void HeartsStayClearOfTheNotchWhicheverSideItIsOn()
        {
            // An iPhone 11 keeps 88 of its 1792 pixels clear at each end. The display is laid out 1600 wide.
            Assert.AreEqual((30f, 30f), RunScreens.HudMargins(new Rect(0f, 0f, 1792f, 828f), 1792f, 1600f), "no notch");
            Assert.AreEqual((78.57f, 78.57f), Round(RunScreens.HudMargins(new Rect(88f, 0f, 1616f, 828f), 1792f, 1600f)));
            Assert.AreEqual((78.57f, 30f), Round(RunScreens.HudMargins(new Rect(88f, 0f, 1704f, 828f), 1792f, 1600f)), "a camera at one end only");

            static (float, float) Round((float left, float right) m) => (Mathf.Round(m.left * 100f) / 100f, Mathf.Round(m.right * 100f) / 100f);
        }
    }
}
