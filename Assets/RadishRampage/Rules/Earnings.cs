namespace RadishRampage.Rules
{
    /// <summary>What a run is worth in Clover. It pays win or lose, and only for playing.</summary>
    public static class Earnings
    {
        private const int SecondsPerClover = 10;
        private const int BossClover = 25;

        public static int Clover(float seconds, bool bossBeaten) => (int)seconds / SecondsPerClover + (bossBeaten ? BossClover : 0);
    }
}
