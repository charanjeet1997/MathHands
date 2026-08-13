using DataBindingFramework;
using UnityEngine;

namespace MathHands
{
    /// <summary>
    /// Keeps the run's score. Nothing else — lives and the end of the run belong to
    /// <see cref="LivesManager"/>.
    /// </summary>
    public class ScoreManager
    {
        public const int PointsPerCorrect = 10;

        public Property<int> ScoreProperty { get; } = new Property<int>();

        public int Score => ScoreProperty.Value;

        /// <summary>Base score plus a bonus for the seconds left on the clock.</summary>
        public void AwardCorrect(float secondsRemaining)
        {
            ScoreProperty.Value += PointsPerCorrect + Mathf.Max(0, Mathf.CeilToInt(secondsRemaining));
        }

        public void Reset()
        {
            ScoreProperty.Value = 0;
        }
    }
}
