namespace RadishRampage.Rules
{
    /// <summary>
    /// A sum in words, to keep young children away from the shop. A wrong answer brings a new sum, so
    /// guessing does not help.
    /// </summary>
    public sealed class GrownUpCheck
    {
        public const int MostDigits = 3;

        private const int SmallestTeen = 13, SmallestUnit = 6;

        private static readonly string[] Teens = { "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen" };
        private static readonly string[] Units = { "six", "seven", "eight", "nine" };

        private SeededRandom _random;
        private int _answer;

        public string Question { get; private set; }

        /// <summary>The digits typed so far.</summary>
        public string Typed { get; private set; } = "";

        public GrownUpCheck(ulong seed)
        {
            _random = new SeededRandom(seed, 0);
            AskAnother();
        }

        public void Type(int digit)
        {
            if (Typed.Length < MostDigits) Typed += digit;
        }

        public void Undo()
        {
            if (Typed.Length > 0) Typed = Typed.Substring(0, Typed.Length - 1);
        }

        /// <summary>Returns whether the answer is right. A wrong one brings a different sum.</summary>
        public bool Check()
        {
            if (Typed == _answer.ToString()) return true;
            AskAnother();
            return false;
        }

        private void AskAnother()
        {
            string last = Question;
            while (Question == last)
            {
                int teen = _random.NextInt(Teens.Length), unit = _random.NextInt(Units.Length);
                Question = $"What is {Teens[teen]} times {Units[unit]}?";
                _answer = (SmallestTeen + teen) * (SmallestUnit + unit);
            }
            Typed = "";
        }
    }
}
