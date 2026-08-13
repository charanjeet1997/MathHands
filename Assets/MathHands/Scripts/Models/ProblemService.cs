using System;

namespace MathHands
{
    /// <summary>
    /// Supplies the calculations the player solves: generates them, holds the current
    /// one, and checks answers against it.
    ///
    /// Constructive generation — the answer is picked first and the operands derived from
    /// it — so every attempt succeeds and no rejection sampling is needed. Difficulty
    /// ramps by operand magnitude and operator, never by widening the answer.
    /// </summary>
    public class ProblemService
    {
        public const int MaxAnswer = 10;
        public const int MaxLevel = 6;

        private const int MaxRerolls = 8;

        private readonly Random _random;

        private string _previousExpression;

        public Problem Current { get; private set; }

        public ProblemService(int? seed = null)
        {
            _random = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        /// <summary>Produces the next problem for the level and makes it current.</summary>
        public Problem Next(int level)
        {
            Problem problem = Generate(level);

            // Bounded: at level 1 there are only a handful of distinct expressions, so
            // insisting on a difference could otherwise spin.
            for (int i = 0; i < MaxRerolls && problem.Expression == _previousExpression; i++)
            {
                problem = Generate(level);
            }

            _previousExpression = problem.Expression;
            Current = problem;
            return problem;
        }

        public bool IsCorrect(int submitted) => submitted == Current.Answer;

        private Problem Generate(int level)
        {
            switch (Math.Clamp(level, 1, MaxLevel))
            {
                case 1: return Addition(maxAnswer: 5);
                case 2: return Addition(maxAnswer: MaxAnswer);
                case 3: return Subtraction(maxMinuend: 10, forceLargeMinuend: false);
                case 4: return Subtraction(maxMinuend: 20, forceLargeMinuend: true);
                case 5: return _random.Next(2) == 0
                    ? Addition(maxAnswer: MaxAnswer)
                    : Subtraction(maxMinuend: 20, forceLargeMinuend: false);
                default: return Chain();
            }
        }

        /// <summary>a + b, where a + b == answer. Operands stay within the answer range.</summary>
        private Problem Addition(int maxAnswer)
        {
            int answer = _random.Next(1, maxAnswer + 1);
            int a = _random.Next(0, answer + 1);
            return new Problem($"{a} + {answer - a}", answer);
        }

        /// <summary>
        /// a - b, built as a = answer + b. Growing the subtrahend pushes the minuend past
        /// 10 (e.g. "12 - 2") without the answer ever leaving 0-10.
        /// </summary>
        private Problem Subtraction(int maxMinuend, bool forceLargeMinuend)
        {
            // Capped at maxMinuend - 1 so there is always room for a subtrahend of at least 1.
            int answer = _random.Next(0, Math.Min(MaxAnswer, maxMinuend - 1) + 1);

            int maxSubtrahend = maxMinuend - answer;
            int minSubtrahend = 1;
            if (forceLargeMinuend && maxMinuend > MaxAnswer)
            {
                // Push the minuend above 10 where the answer leaves room for it.
                minSubtrahend = Math.Min(MaxAnswer - answer + 1, maxSubtrahend);
            }

            int b = _random.Next(minSubtrahend, maxSubtrahend + 1);
            return new Problem($"{answer + b} - {b}", answer);
        }

        /// <summary>
        /// a + b - c. The intermediate (a + b) is held within 0-10 as well, so the
        /// expression never passes through a value the player could not have shown.
        /// </summary>
        private Problem Chain()
        {
            // Capped at MaxAnswer - 1 so the subtracted term is always at least 1.
            int answer = _random.Next(0, MaxAnswer);
            int c = _random.Next(1, MaxAnswer - answer + 1);
            int intermediate = answer + c;
            int a = _random.Next(0, intermediate + 1);
            return new Problem($"{a} + {intermediate - a} - {c}", answer);
        }
    }
}
