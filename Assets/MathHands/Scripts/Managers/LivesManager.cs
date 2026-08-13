using System;
using DataBindingFramework;

namespace MathHands
{
    /// <summary>
    /// Tracks the lives a run has left and decides when it is over.
    /// Only an expiring clock costs a life; wrong answers are free.
    /// </summary>
    public class LivesManager
    {
        private readonly int _startingLives;

        public Property<int> LivesProperty { get; } = new Property<int>();

        public int LivesRemaining => LivesProperty.Value;
        public bool IsGameOver => LivesRemaining <= 0;

        /// <summary>An event, not a Property: a run ending is a moment, not a value.</summary>
        public event Action GameOver;

        public LivesManager(int startingLives = 3)
        {
            _startingLives = Math.Max(1, startingLives);
            LivesProperty.Value = _startingLives;
        }

        public void RegisterMiss()
        {
            if (IsGameOver)
            {
                return;
            }

            LivesProperty.Value--;

            if (IsGameOver)
            {
                GameOver?.Invoke();
            }
        }

        public void Reset()
        {
            LivesProperty.Value = _startingLives;
        }
    }
}
