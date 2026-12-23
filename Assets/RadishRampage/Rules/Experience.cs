namespace RadishRampage.Rules
{
    /// <summary>Turns crumbs into levels.</summary>
    public sealed class Experience
    {
        public int Level { get; private set; } = 1;
        public int Crumbs { get; private set; }

        /// <summary>Crumbs needed to go from this level to the next.</summary>
        public int Needed => 2 + Level * 3 + Level * Level / 2;

        /// <summary>Adds crumbs and returns how many levels were gained.</summary>
        public int Add(int crumbs)
        {
            int before = Level;
            Crumbs += crumbs;
            while (Crumbs >= Needed)
            {
                Crumbs -= Needed;
                Level++;
            }
            return Level - before;
        }
    }
}
