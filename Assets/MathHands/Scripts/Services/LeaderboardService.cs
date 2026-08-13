using System;
using System.Collections.Generic;
using System.Linq;

namespace MathHands
{
    /// <summary>
    /// The leaderboard's rules: who qualifies, how entries are ordered, how many are kept.
    /// Storage belongs to <see cref="GamePersistantManager"/>.
    /// </summary>
    public class LeaderboardService
    {
        public const int Capacity = 10;

        private readonly ScoreDataContainer _data;
        private readonly GamePersistantManager _persistence;

        public LeaderboardService(ScoreDataContainer data, GamePersistantManager persistence)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
        }

        /// <summary>Already ordered; index 0 is first place.</summary>
        public IReadOnlyList<LeaderboardEntry> Entries => _data.Entries;

        public string CurrentPlayerName => _data.CurrentPlayerName;

        public int BestScore => _data.Entries.Count > 0 ? _data.Entries[0].Score : 0;

        public void SetCurrentPlayer(string playerName)
        {
            _data.CurrentPlayerName = string.IsNullOrWhiteSpace(playerName)
                ? "Player"
                : playerName.Trim();

            // Saved immediately so the name is prefilled on the next launch.
            _persistence.SaveAll();
        }

        /// <summary>True when the score is good enough to make the table.</summary>
        public bool Qualifies(int score)
        {
            if (score <= 0)
            {
                return false;
            }

            return _data.Entries.Count < Capacity || score > _data.Entries[^1].Score;
        }

        public void Submit(int score, int level)
        {
            _data.Entries.Add(new LeaderboardEntry(CurrentPlayerName, score, level));
            Sort();
            _persistence.SaveAll();
        }

        /// <summary>
        /// Score first, then level as a tie-break so an equal score reached on harder
        /// problems ranks higher. OrderBy is stable, so entries that match on both keep
        /// the order they were added and ties do not reshuffle on every save.
        /// </summary>
        private void Sort()
        {
            _data.Entries = _data.Entries
                .OrderByDescending(entry => entry.Score)
                .ThenByDescending(entry => entry.Level)
                .Take(Capacity)
                .ToList();
        }
    }
}
