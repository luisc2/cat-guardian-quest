using System;
using System.IO;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// Ultra-lightweight persistent record manager (Pilar 6).
    /// Serializes game records (High Score, Highest Wave, Total Fragments) to JSON
    /// in Application.persistentDataPath with transparent fallback to PlayerPrefs.
    /// Hooks into mobile lifecycle events (OnApplicationPause / OnApplicationFocus) and auto-saves on records.
    /// </summary>
    [DisallowMultipleComponent]
    public class RecordManager : MonoBehaviour
    {
        public static RecordManager Instance { get; private set; }

        [System.Serializable]
        public class RecordData
        {
            public int HighScore;
            public int HighestWave;
            public int TotalFragmentsCollected;
            public int TotalKills;
            public int TotalBossesSlain;
            public int TotalVictories;
            public int TotalDefeats;
            public float BestAccuracy;
            public string LastPlayedDate;
        }

        private RecordData _data = new RecordData();
        public RecordData Data => _data;

        public int HighScore => _data.HighScore;
        public int HighestWave => _data.HighestWave;
        public int HighestWaveReached => _data.HighestWave;
        public int TotalFragments => _data.TotalFragmentsCollected;
        public int TotalDataFragments => _data.TotalFragmentsCollected;
        public int TotalKills => _data.TotalKills;
        public int TotalBossesSlain => _data.TotalBossesSlain;
        public int TotalVictories => _data.TotalVictories;
        public int TotalDefeats => _data.TotalDefeats;
        public float BestAccuracy => _data.BestAccuracy;

        /// <summary>Forces immediate preventive persistence of records to disk.</summary>
        public void SaveCurrentState() => SaveRecords();
        public void Save() => SaveRecords();

        private string FilePath => Path.Combine(Application.persistentDataPath, "catkeeper_records.json");

        // PlayerPrefs fallback keys (backward compatible with SaveManager)
        private const string KEY_HIGHEST_WAVE = "CK_HighestWave";
        private const string KEY_TOTAL_FRAGMENTS = "CK_TotalFragments";
        private const string KEY_HIGH_SCORE = "CK_HighScore";
        private const string KEY_TOTAL_KILLS = "CK_TotalKills";
        private const string KEY_TOTAL_VICTORIES = "CK_TotalVictories";
        private const string KEY_TOTAL_DEFEATS = "CK_TotalDefeats";
        private const string KEY_BEST_ACCURACY = "CK_BestAccuracy";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (Instance == null && FindFirstObjectByType<RecordManager>() == null)
            {
                GameObject go = new GameObject("[RecordManager]", typeof(RecordManager));
                DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadRecords();
        }

        private void OnEnable()
        {
            GameEvents.OnMatchEnded += HandleMatchEnded;
            GameEvents.OnWaveAdvanced += HandleWaveAdvanced;
            WaveManager.OnWaveStarted += HandleWaveAdvanced;
        }

        private void OnDisable()
        {
            GameEvents.OnMatchEnded -= HandleMatchEnded;
            GameEvents.OnWaveAdvanced -= HandleWaveAdvanced;
            WaveManager.OnWaveStarted -= HandleWaveAdvanced;
        }

        private const int OBFUSCATION_SALT = 0x5A3C96E1;

        private static void SetObfuscatedInt(string key, int value)
        {
            PlayerPrefs.SetInt(key + "_obf", value ^ OBFUSCATION_SALT);
            PlayerPrefs.SetInt(key, value);
        }

        private static int GetObfuscatedInt(string key, int defaultValue)
        {
            string obfKey = key + "_obf";
            if (PlayerPrefs.HasKey(obfKey))
            {
                return PlayerPrefs.GetInt(obfKey) ^ OBFUSCATION_SALT;
            }
            return PlayerPrefs.GetInt(key, defaultValue);
        }

        // ── Public Record Modification API ────────────────────────────────────
        public bool TryUpdateHighestWave(int wave)
        {
            if (wave > _data.HighestWave)
            {
                _data.HighestWave = wave;
                SaveRecords();
                return true;
            }
            return false;
        }

        public bool TryUpdateHighScore(int score)
        {
            if (score > _data.HighScore)
            {
                _data.HighScore = score;
                SaveRecords();
                return true;
            }
            return false;
        }

        public void AddFragments(int amount)
        {
            if (amount <= 0) return;
            _data.TotalFragmentsCollected += amount;
            SaveRecords();
        }

        // ── Mobile Lifecycle Auto-Save Hooks ──────────────────────────────────
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveRecords();
                Debug.Log("[RecordManager] Mobile pause detected — Auto-saved records.");
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveRecords();
                Debug.Log("[RecordManager] Mobile focus lost — Auto-saved records.");
            }
        }

        // ── Persistence Operations ────────────────────────────────────────────
        /// <summary>
        /// Reads record data from JSON file in persistentDataPath with PlayerPrefs fallback.
        /// </summary>
        public void LoadRecords()
        {
            bool fileLoaded = false;

            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    if (!string.IsNullOrEmpty(json))
                    {
                        _data = JsonUtility.FromJson<RecordData>(json);
                        fileLoaded = true;
                        Debug.Log($"<color=green>[RecordManager]</color> Records loaded from JSON: HighScore={_data.HighScore}, HighestWave={_data.HighestWave}, Fragments={_data.TotalFragmentsCollected}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RecordManager] Failed reading records JSON: {ex.Message}. Falling back to PlayerPrefs.");
            }

            // Fallback or migration from PlayerPrefs
            if (!fileLoaded)
            {
                _data = new RecordData
                {
                    HighScore = GetObfuscatedInt(KEY_HIGH_SCORE, 0),
                    HighestWave = GetObfuscatedInt(KEY_HIGHEST_WAVE, 0),
                    TotalFragmentsCollected = GetObfuscatedInt(KEY_TOTAL_FRAGMENTS, 0),
                    TotalKills = GetObfuscatedInt(KEY_TOTAL_KILLS, 0),
                    TotalVictories = GetObfuscatedInt(KEY_TOTAL_VICTORIES, 0),
                    TotalDefeats = GetObfuscatedInt(KEY_TOTAL_DEFEATS, 0),
                    BestAccuracy = PlayerPrefs.GetFloat(KEY_BEST_ACCURACY, 0f),
                    LastPlayedDate = DateTime.UtcNow.ToString("o")
                };
                Debug.Log($"<color=cyan>[RecordManager]</color> Records loaded from PlayerPrefs fallback: HighScore={_data.HighScore}, HighestWave={_data.HighestWave}");
            }
        }

        /// <summary>
        /// Writes record data to persistent JSON and syncs PlayerPrefs backup.
        /// </summary>
        public void SaveRecords()
        {
            _data.LastPlayedDate = DateTime.UtcNow.ToString("o");

            try
            {
                string json = JsonUtility.ToJson(_data, false);
                File.WriteAllText(FilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RecordManager] Failed saving records to file: {ex.Message}");
            }

            // Dual write to PlayerPrefs with XOR salt obfuscation
            SetObfuscatedInt(KEY_HIGH_SCORE, _data.HighScore);
            SetObfuscatedInt(KEY_HIGHEST_WAVE, _data.HighestWave);
            SetObfuscatedInt(KEY_TOTAL_FRAGMENTS, _data.TotalFragmentsCollected);
            SetObfuscatedInt(KEY_TOTAL_KILLS, _data.TotalKills);
            SetObfuscatedInt(KEY_TOTAL_VICTORIES, _data.TotalVictories);
            SetObfuscatedInt(KEY_TOTAL_DEFEATS, _data.TotalDefeats);
            PlayerPrefs.SetFloat(KEY_BEST_ACCURACY, _data.BestAccuracy);
            PlayerPrefs.Save();
        }

        // ── Recording API ─────────────────────────────────────────────────────
        /// <summary>
        /// Submits match stats upon round conclusion. Auto-saves if new record broken.
        /// Returns true if a new high score was set.
        /// </summary>
        public bool SubmitMatchStats(int score, int wave, int fragments, int kills, int bosses, float accuracy, bool isVictory)
        {
            bool isNewRecord = false;

            if (score > _data.HighScore)
            {
                _data.HighScore = score;
                isNewRecord = true;
                Debug.Log($"<color=yellow>[RecordManager] NEW HIGH SCORE ACHIEVED: {_data.HighScore} pts!</color>");
            }

            if (wave > _data.HighestWave)
            {
                _data.HighestWave = wave;
            }

            if (accuracy > _data.BestAccuracy)
            {
                _data.BestAccuracy = accuracy;
            }

            _data.TotalFragmentsCollected += fragments;
            _data.TotalKills += kills;
            _data.TotalBossesSlain += bosses;

            if (isVictory) _data.TotalVictories++;
            else _data.TotalDefeats++;

            SaveRecords();
            return isNewRecord;
        }

        private void HandleWaveAdvanced(int wave)
        {
            if (wave > _data.HighestWave)
            {
                _data.HighestWave = wave;
                SaveRecords();
            }
        }

        private void HandleMatchEnded(bool isVictory)
        {
            if (MatchStatsTracker.Instance != null)
            {
                var r = MatchStatsTracker.Instance.GetCurrentResult(isVictory);
                SubmitMatchStats(r.FinalScore, r.WavesCleared, r.FragmentsCollected, r.EnemiesKilled, r.BossesKilled, r.Accuracy, isVictory);
            }
        }
    }
}
