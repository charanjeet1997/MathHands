using System;

namespace MathHands
{
    [Serializable]
    public class LeaderboardEntry
    {
        public string Name;
        public int Score;
        public int Level;

        public LeaderboardEntry() { }

        public LeaderboardEntry(string name, int score, int level)
        {
            Name = name;
            Score = score;
            Level = level;
        }
    }
}
