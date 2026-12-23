using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RadishRampage.Rules;

namespace RadishRampage.Tests
{
    public class GrownUpCheckTests
    {
        private static readonly Dictionary<string, int> Numbers = new Dictionary<string, int>
        {
            ["six"] = 6, ["seven"] = 7, ["eight"] = 8, ["nine"] = 9, ["thirteen"] = 13, ["fourteen"] = 14,
            ["fifteen"] = 15, ["sixteen"] = 16, ["seventeen"] = 17, ["eighteen"] = 18, ["nineteen"] = 19
        };

        [Test]
        public void TheRightAnswerPassesAndTheSumIsInWords()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                var check = new GrownUpCheck(seed);
                Assert.IsFalse(check.Question.Any(char.IsDigit), check.Question);
                Answer(check, Solve(check.Question));
                Assert.IsTrue(check.Check(), check.Question);
            }
        }

        [Test]
        public void AWrongAnswerBringsADifferentSum()
        {
            var check = new GrownUpCheck(1);
            for (int i = 0; i < 100; i++)
            {
                string before = check.Question;
                Answer(check, Solve(before) + 1);
                Assert.IsFalse(check.Check());
                Assert.AreNotEqual(before, check.Question);
                Assert.IsEmpty(check.Typed);
            }
            Assert.IsFalse(check.Check(), "nothing typed is a wrong answer too");
        }

        [Test]
        public void ASlipCanBeRubbedOut()
        {
            var check = new GrownUpCheck(1);
            check.Undo();
            foreach (int digit in new[] { 1, 2, 3, 4 }) check.Type(digit);
            Assert.AreEqual("123", check.Typed, "no answer is longer than this");
            check.Undo();
            Assert.AreEqual("12", check.Typed);
        }

        private static int Solve(string question) =>
            question.TrimEnd('?').Split(' ').Where(Numbers.ContainsKey).Select(word => Numbers[word]).Aggregate((a, b) => a * b);

        private static void Answer(GrownUpCheck check, int answer)
        {
            foreach (char digit in answer.ToString()) check.Type(digit - '0');
        }
    }
}
