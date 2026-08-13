using System;
using DataBindingFramework;

namespace MathHands
{
    /// <summary>
    /// Owns difficulty progression only. Monotonic: the level climbs and never drops,
    /// because a run ends on lives rather than on demotion.
    /// </summary>
    public class LevelManager
    {
        private readonly int _maxLevel;
        private readonly int _promoteThreshold;

        private int _streak;

        public Property<int> LevelProperty { get; } = new Property<int>();

        public int CurrentLevel => LevelProperty.Value;

        public LevelManager(int promoteThreshold = 5, int maxLevel = ProblemService.MaxLevel)
        {
            _promoteThreshold = Math.Max(1, promoteThreshold);
            _maxLevel = Math.Max(1, maxLevel);
            LevelProperty.Value = 1;
        }

        public void RegisterCorrect()
        {
            if (CurrentLevel >= _maxLevel)
            {
                return;
            }

            _streak++;
            if (_streak < _promoteThreshold)
            {
                return;
            }

            _streak = 0;
            LevelProperty.Value++;
        }

        public void Reset()
        {
            LevelProperty.Value = 1;
            _streak = 0;
        }
    }
}
