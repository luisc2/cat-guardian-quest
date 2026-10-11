using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// ScoreManager — Gerencia o cálculo de pontuação e conversão para Dados de Ressonância (Meta-Progressão Permanente).
    /// Fórmula de Conversão:
    /// earnedResonance = (totalScore / 100) + (wavesCleared * 10)
    /// Dispara OnRunFinished e persiste automaticamente no SaveManager.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        public static event Action<int, int, int> OnRunFinished; // earnedResonance, finalScore, wavesCleared

        [Header("Configuração de Ressonância")]
        [SerializeField] private int scoreDivisor = 100;
        [SerializeField] private int resonancePerWaveCleared = 10;
        [SerializeField] private int victoryBonusResonance = 25;

        public int LastEarnedResonance { get; private set; }
        public int LastFinalScore { get; private set; }
        public int LastWavesCleared { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (FindFirstObjectByType<ScoreManager>() == null)
            {
                GameObject go = new GameObject("ScoreManager", typeof(ScoreManager));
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
        }

        private void OnEnable()
        {
            SessionManager.OnGameEnded += HandleGameEnded;
        }

        private void OnDisable()
        {
            SessionManager.OnGameEnded -= HandleGameEnded;
        }

        private void HandleGameEnded(bool isVictory)
        {
            int finalScore = 0;
            int wavesCleared = 0;

            if (MatchStatsTracker.Instance != null)
            {
                var result = MatchStatsTracker.Instance.GetCurrentResult(isVictory);
                finalScore = result.FinalScore;
                wavesCleared = result.WavesCleared;
            }
            else if (WaveManager.Instance != null)
            {
                wavesCleared = WaveManager.Instance.CurrentWave;
                finalScore = wavesCleared * 1000;
            }

            // Fórmula oficial de conversão em Dados de Ressonância
            int earnedResonance = (finalScore / Mathf.Max(1, scoreDivisor)) + (wavesCleared * resonancePerWaveCleared);
            if (isVictory)
            {
                earnedResonance += victoryBonusResonance;
            }

            LastEarnedResonance = earnedResonance;
            LastFinalScore = finalScore;
            LastWavesCleared = wavesCleared;

            // Persiste permanentemente no SaveManager
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.AddResonanceData(earnedResonance);
            }

            OnRunFinished?.Invoke(earnedResonance, finalScore, wavesCleared);
            Debug.Log($"<color=green>[ScoreManager]</color> Run finalizada! Score: {finalScore} | Ondas: {wavesCleared} -> Ganho: +{earnedResonance} ORBS Dados de Ressonancia!");
        }
    }
}
