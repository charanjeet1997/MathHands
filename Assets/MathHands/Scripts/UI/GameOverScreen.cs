using System;
using ServiceLocatorFramework;
using UnityEngine.UIElements;

namespace MathHands
{
    public class GameOverScreen : UIScreen
    {
        private ScoreManager _score;
        private LevelManager _levels;
        private LeaderboardService _leaderboard;

        private Label _finalScore;
        private Label _reachedLevel;
        private Label _newBest;

        public event Action RetryRequested;
        public event Action LeaderboardRequested;

        protected override void Bind(VisualElement root)
        {
            ServiceLocator locator = ServiceLocator.Current;
            _score = locator.Get<ScoreManager>();
            _levels = locator.Get<LevelManager>();
            _leaderboard = locator.Get<LeaderboardService>();

            _finalScore = root.Q<Label>("final-score-label");
            _reachedLevel = root.Q<Label>("reached-level-label");
            _newBest = root.Q<Label>("new-best-label");

            root.Q<Button>("retry-button").clicked += () => RetryRequested?.Invoke();
            root.Q<Button>("leaderboard-button").clicked += () => LeaderboardRequested?.Invoke();
        }

        protected override void OnShown()
        {
            _finalScore.text = $"Score {_score.Score}";
            _reachedLevel.text = $"Reached level {_levels.CurrentLevel}";

            // The name was taken on the start screen, so the run is recorded here rather
            // than asking the player to type anything after a loss.
            bool qualifies = _leaderboard.Qualifies(_score.Score);
            if (qualifies)
            {
                _leaderboard.Submit(_score.Score, _levels.CurrentLevel);
            }

            _newBest.EnableInClassList("hidden", !qualifies);
        }
    }
}
