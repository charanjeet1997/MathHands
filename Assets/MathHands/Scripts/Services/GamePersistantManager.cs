using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MathHands
{
    /// <summary>
    /// Reads and writes the score data. Owns file access and nothing else — what the
    /// data means is <see cref="LeaderboardService"/>'s business.
    /// </summary>
    public class GamePersistantManager
    {
        private const string FileName = "mathhands_scores.json";

        private readonly ScoreDataContainer _data;

        public GamePersistantManager(ScoreDataContainer data)
        {
            _data = data != null ? data : throw new ArgumentNullException(nameof(data));
        }

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        // JsonUtility cannot serialize a ScriptableObject's fields standalone, so the
        // saved shape is a plain class of its own.
        [Serializable]
        private class SaveModel
        {
            public string CurrentPlayerName;
            public List<LeaderboardEntry> Entries = new List<LeaderboardEntry>();
        }

        public void LoadAll()
        {
            if (!File.Exists(FilePath))
            {
                _data.Clear();
                return;
            }

            try
            {
                SaveModel model = JsonUtility.FromJson<SaveModel>(File.ReadAllText(FilePath));
                if (model == null)
                {
                    _data.Clear();
                    return;
                }

                _data.CurrentPlayerName = model.CurrentPlayerName ?? string.Empty;
                _data.Entries = model.Entries ?? new List<LeaderboardEntry>();
            }
            catch (Exception exception)
            {
                // A corrupt save costs the player their history, not their session.
                Debug.LogWarning($"[Persistence] Could not read scores: {exception.Message}");
                _data.Clear();
            }
        }

        public void SaveAll()
        {
            try
            {
                SaveModel model = new SaveModel
                {
                    CurrentPlayerName = _data.CurrentPlayerName,
                    Entries = _data.Entries
                };

                File.WriteAllText(FilePath, JsonUtility.ToJson(model));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Persistence] Could not write scores: {exception.Message}");
            }
        }
    }
}
