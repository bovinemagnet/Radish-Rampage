using UnityEngine;

namespace RadishRampage
{
    internal static class GameStart
    {
        // Phones default to 30 frames per second unless told otherwise.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SetFrameRate()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
