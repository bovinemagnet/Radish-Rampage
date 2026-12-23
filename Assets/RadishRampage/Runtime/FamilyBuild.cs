namespace RadishRampage
{
    /// <summary>Tells the family's own builds, which have sliders and a free full game, from ones for the stores.</summary>
    public static class FamilyBuild
    {
#if UNITY_EDITOR || RADISH_FAMILY
        public const bool Is = true;
#else
        public const bool Is = false;
#endif
    }
}
