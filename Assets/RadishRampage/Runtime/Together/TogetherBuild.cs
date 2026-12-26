namespace RadishRampage
{
    /// <summary>
    /// Tells builds in which friends can play together from ones that cannot. A phone lets no app talk to another
    /// phone without the internet permission, which the game otherwise refuses: see docs/design/playing-together.md.
    /// </summary>
    public static class TogetherBuild
    {
#if UNITY_EDITOR || UNITY_STANDALONE || RADISH_TOGETHER
        public const bool Is = true;
#else
        public const bool Is = false;
#endif
    }
}
