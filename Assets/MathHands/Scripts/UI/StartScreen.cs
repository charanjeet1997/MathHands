using System;
using ServiceLocatorFramework;
using UnityEngine.UIElements;

namespace MathHands
{
    public class StartScreen : UIScreen
    {
        private LeaderboardService _leaderboard;

        private Label _bestScore;
        private Label _nameError;
        private TextField _username;

        public event Action PlayRequested;
        public event Action LeaderboardRequested;

        protected override void Bind(VisualElement root)
        {
            _leaderboard = ServiceLocator.Current.Get<LeaderboardService>();

            _bestScore = root.Q<Label>("best-score-label");
            _nameError = root.Q<Label>("name-error-label");
            _username = root.Q<TextField>("username-field");

            StyleUsernameField();

            root.Q<Button>("play-button").clicked += OnPlay;
            root.Q<Button>("leaderboard-button").clicked += () => LeaderboardRequested?.Invoke();
        }

        protected override void OnShown()
        {
            int best = _leaderboard.BestScore;
            _bestScore.text = best > 0 ? $"Best {best}" : string.Empty;

            // Prefilled from the last session so returning players just press Play.
            _username.value = _leaderboard.CurrentPlayerName;
            HideNameError();
        }

        private void OnPlay()
        {
            string playerName = _username.value;

            if (string.IsNullOrWhiteSpace(playerName))
            {
                ShowNameError();
                return;
            }

            HideNameError();
            _leaderboard.SetCurrentPlayer(playerName);
            PlayRequested?.Invoke();
        }

        // The TextField's visible input is a child element, so font and colour set on
        // the field itself never reach the text the player actually types.
        private void StyleUsernameField()
        {
            VisualElement input = _username.Q("unity-text-input");
            if (input != null)
            {
                input.style.fontSize = 30;
                input.style.unityTextAlign = UnityEngine.TextAnchor.MiddleCenter;
            }

            _username.RegisterValueChangedCallback(_ => HideNameError());
        }

        private void ShowNameError() => _nameError.EnableInClassList("hidden", false);

        private void HideNameError() => _nameError.EnableInClassList("hidden", true);
    }
}
