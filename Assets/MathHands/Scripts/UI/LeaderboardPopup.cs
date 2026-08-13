using System;
using ServiceLocatorFramework;
using UnityEngine.UIElements;

namespace MathHands
{
    public class LeaderboardPopup : UIScreen
    {
        private LeaderboardService _leaderboard;
        private ScrollView _list;
        private Label _empty;

        /// <summary>Name to highlight, set when opened straight after a submission.</summary>
        private string _highlightName;

        public event Action Closed;

        protected override void Bind(VisualElement root)
        {
            _leaderboard = ServiceLocator.Current.Get<LeaderboardService>();
            _list = root.Q<ScrollView>("leaderboard-list");
            _empty = root.Q<Label>("empty-label");

            root.Q<Button>("close-button").clicked += () => Closed?.Invoke();
        }

        public void Open()
        {
            // Highlights whoever is playing now, so they can find their own row.
            _highlightName = _leaderboard.CurrentPlayerName;
            SetVisible(true);
        }

        protected override void OnShown()
        {
            _list.Clear();

            bool any = _leaderboard.Entries.Count > 0;
            _empty.EnableInClassList("hidden", any);

            int rank = 1;
            foreach (LeaderboardEntry entry in _leaderboard.Entries)
            {
                _list.Add(BuildRow(rank++, entry));
            }

            _highlightName = null;
        }

        private VisualElement BuildRow(int rank, LeaderboardEntry entry)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("row");

            // Only the first match is highlighted, so replaying under the same name marks
            // the newest entry rather than every past one.
            if (_highlightName != null && entry.Name == _highlightName)
            {
                row.AddToClassList("highlight");
                _highlightName = null;
            }

            Label rankLabel = new Label($"{rank}");
            rankLabel.AddToClassList("rank");

            Label nameLabel = new Label(entry.Name);
            nameLabel.AddToClassList("name");

            Label scoreLabel = new Label(entry.Score.ToString());
            scoreLabel.AddToClassList("score");

            row.Add(rankLabel);
            row.Add(nameLabel);
            row.Add(scoreLabel);
            return row;
        }
    }
}
