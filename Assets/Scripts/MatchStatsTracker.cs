using System;
using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper
{
    /// <summary>
    /// MatchStatsTracker — Monitors gameplay metrics in real time with zero heap allocations.
    /// Tracks shots, accuracy, kills, cat holding duration, waves survived, and final score.
    /// Auto-injects into any active map dynamically.
    /// </summary>
    [DisallowMultipleComponent]
    public class MatchStatsTracker : MonoBehaviour, IMatchStatsService
    {
        public static MatchStatsTracker Instance { get; private set; }

        public struct MatchResult
        {
            public bool IsVictory;
            public int WavesCleared;
            public int EnemiesKilled;
            public int BossesKilled;
            public int TotalShotsFired;
            public int TotalShotsHit;
            public float Accuracy;
            public int FragmentsCollected;
            public float TimeHoldingCat;
            public float MatchDuration;
            public int FinalScore;
            public bool IsNewHighScore;
        }

        // ── Public Runtime State ──────────────────────────────────────────────
        public int EnemiesKilled { get; private set; }
        public int BossesKilled { get; private set; }
        public int TotalShotsFired { get; private set; }
        public int TotalShotsHit { get; private set; }
        public float Accuracy => TotalShotsFired > 0 ? Mathf.Clamp01((float)TotalShotsHit / TotalShotsFired) * 100f : 0f;
        public int FragmentsCollected { get; private set; }
        public float TimeHoldingCat { get; private set; }
        public float MatchDuration => Time.time - _matchStartTime;
        public int WavesCleared { get; private set; }
        public float TotalDamageDealt { get; private set; }

        private float _matchStartTime;
        private CatSystem _catSystem;
        private PlayerCombat _playerCombat;
        private int _prevFragmentCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (FindFirstObjectByType<MatchStatsTracker>() == null)
            {
                GameObject trackerGO = new GameObject("MatchStatsTracker", typeof(MatchStatsTracker));
                DontDestroyOnLoad(trackerGO);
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
            ResetStats();
        }

        private void Start()
        {
            BindLocalSceneRefs();
        }

        private void OnEnable()
        {
            BindEvents();
        }

        private void OnDisable()
        {
            UnbindEvents();
        }

        public void ResetStats()
        {
            _matchStartTime = Time.time;
            EnemiesKilled = 0;
            BossesKilled = 0;
            TotalShotsFired = 0;
            TotalShotsHit = 0;
            FragmentsCollected = 0;
            TimeHoldingCat = 0f;
            WavesCleared = 0;
            TotalDamageDealt = 0f;
            _prevFragmentCount = 0;
            GameEvents.RaiseScoreUpdated(0);
        }

        private void BindLocalSceneRefs()
        {
            _catSystem = FindFirstObjectByType<CatSystem>();
            _playerCombat = FindFirstObjectByType<PlayerCombat>();

            if (_playerCombat != null)
            {
                _playerCombat.OnFired -= HandleShotFired;
                _playerCombat.OnFired += HandleShotFired;
            }
        }

        private void BindEvents()
        {
            EnemyHealth.OnEnemyDied += HandleEnemyDied;
            EnemyHealth.OnDamageDealt += HandleDamageDealt;
            WaveManager.OnWaveCompleted += HandleWaveCompleted;
            WaveManager.OnDataFragmentsChanged += HandleDataFragmentsChanged;
        }

        private void UnbindEvents()
        {
            EnemyHealth.OnEnemyDied -= HandleEnemyDied;
            EnemyHealth.OnDamageDealt -= HandleDamageDealt;
            WaveManager.OnWaveCompleted -= HandleWaveCompleted;
            WaveManager.OnDataFragmentsChanged -= HandleDataFragmentsChanged;

            if (_playerCombat != null)
            {
                _playerCombat.OnFired -= HandleShotFired;
            }
        }

        private void Update()
        {
            if (_catSystem == null)
            {
                _catSystem = FindFirstObjectByType<CatSystem>();
            }

            if (_catSystem != null && _catSystem.State == CatSystem.CatState.Held)
            {
                TimeHoldingCat += Time.deltaTime;
            }

            if (_playerCombat == null)
            {
                _playerCombat = FindFirstObjectByType<PlayerCombat>();
                if (_playerCombat != null)
                {
                    _playerCombat.OnFired -= HandleShotFired;
                    _playerCombat.OnFired += HandleShotFired;
                }
            }
        }

        // ── Event Handlers ────────────────────────────────────────────────────
        private void HandleShotFired()
        {
            TotalShotsFired++;
        }

        private void HandleDamageDealt(Vector3 _, float damage, bool isCrit)
        {
            TotalShotsHit++;
            TotalDamageDealt += damage;
        }

        private void HandleEnemyDied(GameObject enemyGo)
        {
            EnemiesKilled++;

            if (enemyGo != null)
            {
                if (enemyGo.name.Contains("Boss") || enemyGo.GetComponent<BossSingularityColossus>() != null)
                {
                    BossesKilled++;
                }
            }
        }

        private void HandleWaveCompleted(int _)
        {
            WavesCleared++;
        }

        private void HandleDataFragmentsChanged(int currentTotal)
        {
            if (currentTotal > _prevFragmentCount)
            {
                FragmentsCollected += (currentTotal - _prevFragmentCount);
            }
            _prevFragmentCount = currentTotal;
        }

        // ── Scoring & Summary API ─────────────────────────────────────────────
        public int CalculateFinalScore()
        {
            int killScore = EnemiesKilled * 100;
            int bossScore = BossesKilled * 2500;
            int waveScore = WavesCleared * 1000;
            int fragmentScore = FragmentsCollected * 50;
            int catHoldScore = Mathf.CeilToInt(TimeHoldingCat * 15f);
            int accuracyBonus = Mathf.CeilToInt(Accuracy * 25f);

            return Mathf.Max(0, killScore + bossScore + waveScore + fragmentScore + catHoldScore + accuracyBonus);
        }

        public MatchResult GetCurrentResult(bool isVictory)
        {
            int finalScore = CalculateFinalScore();
            bool isNewRecord = false;

            if (SaveManager.Instance != null)
            {
                isNewRecord = finalScore > SaveManager.Instance.HighScore;
            }

            return new MatchResult
            {
                IsVictory = isVictory,
                WavesCleared = WavesCleared,
                EnemiesKilled = EnemiesKilled,
                BossesKilled = BossesKilled,
                TotalShotsFired = TotalShotsFired,
                TotalShotsHit = TotalShotsHit,
                Accuracy = Accuracy,
                FragmentsCollected = FragmentsCollected,
                TimeHoldingCat = TimeHoldingCat,
                MatchDuration = MatchDuration,
                FinalScore = finalScore,
                IsNewHighScore = isNewRecord
            };
        }
    }
}
