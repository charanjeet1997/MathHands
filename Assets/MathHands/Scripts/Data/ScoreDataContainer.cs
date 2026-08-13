using System.Collections.Generic;
using UnityEngine;

namespace MathHands
{
    /// <summary>
    /// The single store for everything score-related that outlives a run.
    /// A ScriptableObject so the saved data is visible in the inspector while testing.
    ///
    /// Persistence and the leaderboard share this one instance; if they each held their
    /// own copy they would silently diverge.
    /// </summary>
    [CreateAssetMenu(fileName = "ScoreDataContainer", menuName = "MathHands/Score Data Container")]
    public class ScoreDataContainer : ScriptableObject
    {
        public string CurrentPlayerName = string.Empty;
        public List<LeaderboardEntry> Entries = new List<LeaderboardEntry>();

        public void Clear()
        {
            CurrentPlayerName = string.Empty;
            Entries = new List<LeaderboardEntry>();
        }
    }
}
