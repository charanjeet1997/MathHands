namespace MathHands
{
    /// <summary>
    /// A single generated question. <see cref="Answer"/> is always in 0-10 so it can be
    /// shown on fingers; operands are unconstrained (e.g. "12 - 2").
    /// </summary>
    public readonly struct Problem
    {
        public readonly string Expression;
        public readonly int Answer;

        public Problem(string expression, int answer)
        {
            Expression = expression;
            Answer = answer;
        }
    }
}
