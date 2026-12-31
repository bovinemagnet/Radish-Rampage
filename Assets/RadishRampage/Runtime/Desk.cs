using UnityEngine;

namespace RadishRampage
{
    /// <summary>Tells a computer, with a keyboard and a mouse, from a phone, and has the words that are not the same on both.</summary>
    public static class Desk
    {
        /// <summary>The editor stands in for a phone. Tests change this.</summary>
        public static bool Is { get; set; } = !Application.isMobilePlatform && !Application.isEditor;

        public static string Device => Is ? "computer" : "phone";
        public static string Tap => Is ? "Click" : "Tap";
        public static string Paw => Is ? "F" : "the paw";

        /// <summary>How to play, for the title.</summary>
        public static string Moves(bool leftHanded) => Is
            ? "WASD or the arrows run. Space jumps, again to twist, hold it to slide.\nF thumps, hold it to dig. Drag with the right mouse button to look round. Esc pauses"
            : $"{(leftHanded ? "Right" : "Left")} thumb runs. Tap the big button to jump, tap again to twist, hold it to slide.\nTap the paw to thump, hold it to dig";
    }
}
