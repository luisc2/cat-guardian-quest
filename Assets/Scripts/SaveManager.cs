// ═══════════════════════════════════════════════════════════════════════════
// SaveManager.cs — WebGL-Safe JSON + PlayerPrefs Mirroring Save System
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;
using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper
{
    /// <summary>
    /// SaveManager — Gerenciador central de persistência e cofre permanente.
    /// Utiliza serialização JSON com espelhamento atômico em PlayerPrefs,
    /// garantindo 100% de persistência no IndexedDB do WebGL Mobile e Desktop.
    /// </summary>
    [DisallowMultipleComponent]
    public class SaveManager : MonoBehaviour, ISaveService
    {
        private static SaveManager _instance;
        public static SaveManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<SaveManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("SaveManager", typeof(SaveManager));
                        _instance = go.GetComponent<SaveManager>();
                        if (Application.isPlaying) DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        // ── Storage Keys ───────────────────────────────────────────────────────
        private const string KEY_SAVE_JSON        = "CK_SaveData_Json";
        private const string KEY_HIGHEST_WAVE     = "CK_HighestWave";
        private const string KEY_TOTAL_FRAGMENTS  = "CK_TotalFragments";
        private const string KEY_HIGH_SCORE       = "CK_HighScore";
        private const string KEY_TOTAL_KILLS      = "CK_TotalKills";
        private const string KEY_TOTAL_VICTORIES  = "CK_TotalVictories";
        private const string KEY_TOTAL_DEFEATS    = "CK_TotalDefeats";
        private const string KEY_BEST_ACCURACY    = "CK_BestAccuracy";
        private const string KEY_RESONANCE_DATA   = "CK_ResonanceData";
        private const string KEY_GUEST_ID         = "CK_GuestId";
        private const string KEY_DISPLAY_NAME     = "CK_DisplayName";
        private const string KEY_LINKED_REWARD    = "CK_LinkedRewardClaimed";
        private const string KEY_SELECTED_CAT     = "CK_SelectedCat";
        private const string KEY_UNLOCKED_CATS    = "CK_UnlockedCats";
        private const string KEY_UPGRADE_PREFIX   = "CK_Upgrade_";

        [SerializeField] private SaveDataModel _data = new SaveDataModel();
        public SaveDataModel Data => _data;

        // ── Public Accessors ───────────────────────────────────────────────────
        public int   HighestWave        => _data.HighestWave;
        public int   TotalFragments     => _data.TotalFragments;
        public int   TotalResonanceData => _data.ResonanceCrystals;
        public int   ResonanceCrystals  => _data.ResonanceCrystals;
        public int   HighScore          => _data.HighScore;
        public int   TotalKills         => _data.TotalKills;
        public int   TotalVictories     => _data.TotalVictories;
        public int   TotalDefeats       => _data.TotalDefeats;
        public float BestAccuracy       => _data.BestAccuracy;

        public string GuestId             { get; private set; }
        public string DisplayName         { get; private set; }
        public bool   LinkedRewardClaimed { get; private set; }

        public string SelectedCatId       => _data.SelectedCatArchetype;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (FindFirstObjectByType<SaveManager>() == null)
            {
                GameObject go = new GameObject("SaveManager", typeof(SaveManager));
                if (Application.isPlaying) DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            Load();
        }

        private void OnEnable()
        {
            WaveManager.OnWaveStarted          += HandleWaveStarted;
            WaveManager.OnDataFragmentsChanged += HandleFragmentsChanged;
        }

        private void OnDisable()
        {
            WaveManager.OnWaveStarted          -= HandleWaveStarted;
            WaveManager.OnDataFragmentsChanged -= HandleFragmentsChanged;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) Save();
        }

        private void OnApplicationQuit()
        {
            Save();
        }

        private void HandleWaveStarted(int wave)
        {
            if (wave <= _data.HighestWave) return;

            _data.HighestWave = wave;
            PlayerPrefs.SetInt(KEY_HIGHEST_WAVE, _data.HighestWave);
            Debug.Log($"[SaveManager] Novo recorde de onda: {_data.HighestWave}");
        }

        private void HandleFragmentsChanged(int total)
        {
            int session = WaveManager.Instance != null ? WaveManager.Instance.DataFragments : 0;
            _data.TotalFragments += session;
            PlayerPrefs.SetInt(KEY_TOTAL_FRAGMENTS, _data.TotalFragments);
        }

        // ── Save & Load WebGL-Safe Engine ──────────────────────────────────────

        /// <summary>
        /// Carrega o estado permanente do jogador via JSON ou migração de chaves antigas.
        /// </summary>
        public void Load()
        {
            string json = PlayerPrefs.GetString(KEY_SAVE_JSON, "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _data = JsonUtility.FromJson<SaveDataModel>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveManager] Falha ao desserializar JSON de save: {ex.Message}. Utilizando fallback.");
                    _data = new SaveDataModel();
                }
            }
            else
            {
                // Migração de dados legados do PlayerPrefs
                _data = new SaveDataModel();
                _data.HighestWave       = PlayerPrefs.GetInt(KEY_HIGHEST_WAVE, 1);
                _data.TotalFragments    = PlayerPrefs.GetInt(KEY_TOTAL_FRAGMENTS, 0);
                _data.ResonanceCrystals = PlayerPrefs.GetInt(KEY_RESONANCE_DATA, 0);
                _data.HighScore         = PlayerPrefs.GetInt(KEY_HIGH_SCORE, 0);
                _data.TotalKills        = PlayerPrefs.GetInt(KEY_TOTAL_KILLS, 0);
                _data.TotalVictories    = PlayerPrefs.GetInt(KEY_TOTAL_VICTORIES, 0);
                _data.TotalDefeats      = PlayerPrefs.GetInt(KEY_TOTAL_DEFEATS, 0);
                _data.BestAccuracy      = PlayerPrefs.GetFloat(KEY_BEST_ACCURACY, 0f);

                string selCat = PlayerPrefs.GetString(KEY_SELECTED_CAT, "cat_tauriel");
                _data.SelectedCatArchetype = selCat;

                string catsStr = PlayerPrefs.GetString(KEY_UNLOCKED_CATS, "");
                if (!string.IsNullOrEmpty(catsStr))
                {
                    string[] split = catsStr.Split(',');
                    foreach (var s in split)
                    {
                        if (!_data.UnlockedCatArchetypes.Contains(s)) _data.UnlockedCatArchetypes.Add(s);
                    }
                }

                // Salva JSON inicial
                Save();
            }

            GuestId             = PlayerPrefs.GetString(KEY_GUEST_ID, "");
            DisplayName         = PlayerPrefs.GetString(KEY_DISPLAY_NAME, "");
            LinkedRewardClaimed = PlayerPrefs.GetInt(KEY_LINKED_REWARD, 0) == 1;

            if (_data.UnlockedCatArchetypes == null || _data.UnlockedCatArchetypes.Count == 0)
            {
                _data.UnlockedCatArchetypes = new List<string> { "cat_tauriel" };
            }

            if (string.IsNullOrEmpty(_data.SelectedCatArchetype))
            {
                _data.SelectedCatArchetype = "cat_tauriel";
            }

            Debug.Log($"<color=green>[SaveManager]</color> Save carregado com sucesso. Saldo: {_data.ResonanceCrystals} Orbs/Cristais | Cat: {_data.SelectedCatArchetype}");
        }

        /// <summary>
        /// Grava o modelo serializável em JSON com espelhamento atômico em PlayerPrefs.
        /// </summary>
        public void Save()
        {
            if (_data == null) _data = new SaveDataModel();

            _data.LastSaveTimestamp = DateTime.UtcNow.Ticks;

            string json = JsonUtility.ToJson(_data, false);
            PlayerPrefs.SetString(KEY_SAVE_JSON, json);

            // Espelhamento atômico de chaves críticas
            PlayerPrefs.SetInt(KEY_HIGHEST_WAVE, _data.HighestWave);
            PlayerPrefs.SetInt(KEY_TOTAL_FRAGMENTS, _data.TotalFragments);
            PlayerPrefs.SetInt(KEY_RESONANCE_DATA, _data.ResonanceCrystals);
            PlayerPrefs.SetInt(KEY_HIGH_SCORE, _data.HighScore);
            PlayerPrefs.SetInt(KEY_TOTAL_KILLS, _data.TotalKills);
            PlayerPrefs.SetInt(KEY_TOTAL_VICTORIES, _data.TotalVictories);
            PlayerPrefs.SetInt(KEY_TOTAL_DEFEATS, _data.TotalDefeats);
            PlayerPrefs.SetFloat(KEY_BEST_ACCURACY, _data.BestAccuracy);
            PlayerPrefs.SetString(KEY_SELECTED_CAT, _data.SelectedCatArchetype);

            if (_data.UnlockedCatArchetypes != null)
            {
                PlayerPrefs.SetString(KEY_UNLOCKED_CATS, string.Join(",", _data.UnlockedCatArchetypes));
            }

            // Flush obrigatório para o IndexedDB do WebGL
            PlayerPrefs.Save();
        }

        // ── Currency Management ────────────────────────────────────────────────
        public int GetTotalResonanceData() => _data.ResonanceCrystals;

        public void AddResonanceData(int amount) => AddResonanceCrystals(amount);

        public void AddResonanceCrystals(int amount)
        {
            if (amount <= 0) return;
            _data.ResonanceCrystals += amount;
            Save();
            Debug.Log($"<color=cyan>[SaveManager]</color> +{amount} Cristais de Ressonância adicionados. Saldo Permanente: {_data.ResonanceCrystals}");
        }

        public bool TrySpendResonanceData(int amount) => TrySpendResonanceCrystals(amount);
        public bool SpendResonanceData(int amount) => TrySpendResonanceCrystals(amount);

        public bool TrySpendResonanceCrystals(int amount)
        {
            if (amount <= 0) return true;
            if (_data.ResonanceCrystals < amount) return false;

            _data.ResonanceCrystals -= amount;
            Save();
            return true;
        }

        // ── Permanent Upgrades API ─────────────────────────────────────────────
        public int GetUpgradeLevel(string upgradeId)
        {
            return _data.GetUpgradeLevel(upgradeId);
        }

        public void SetUpgradeLevel(string upgradeId, int level)
        {
            _data.SetUpgradeLevel(upgradeId, level);
            Save();
        }

        // ── Cat Archetypes API ─────────────────────────────────────────────────
        public bool IsCatUnlocked(string catId)
        {
            if (_data.UnlockedCatArchetypes == null) return false;
            return _data.UnlockedCatArchetypes.Contains(catId);
        }

        public void UnlockCat(string catId)
        {
            if (IsCatUnlocked(catId)) return;
            if (_data.UnlockedCatArchetypes == null) _data.UnlockedCatArchetypes = new List<string>();

            _data.UnlockedCatArchetypes.Add(catId);
            Save();
            Debug.Log($"<color=cyan>[SaveManager]</color> Arquétipo felino desbloqueado: {catId}");
        }

        public void SetSelectedCat(string catId)
        {
            _data.SelectedCatArchetype = catId;
            Save();
            Debug.Log($"<color=cyan>[SaveManager]</color> Arquétipo felino selecionado: {catId}");
        }

        public void SaveGuestIdentity(string guestId, string displayName)
        {
            GuestId = guestId;
            DisplayName = displayName;
            PlayerPrefs.SetString(KEY_GUEST_ID, GuestId);
            PlayerPrefs.SetString(KEY_DISPLAY_NAME, DisplayName);
            PlayerPrefs.Save();
            Debug.Log($"[SaveManager] Identidade de convidado salva: {GuestId} / {DisplayName}");
        }

        public void SaveLinkedAccountRewardClaimed()
        {
            LinkedRewardClaimed = true;
            PlayerPrefs.SetInt(KEY_LINKED_REWARD, 1);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Submete resultados da partida, atualizando pontuações e estatísticas.
        /// </summary>
        public bool SubmitMatchResults(MatchStatsTracker.MatchResult result)
        {
            RecordManager.Instance?.SubmitMatchStats(
                result.FinalScore,
                result.WavesCleared,
                result.FragmentsCollected,
                result.EnemiesKilled,
                result.BossesKilled,
                result.Accuracy,
                result.IsVictory);

            bool isNewRecord = result.FinalScore > _data.HighScore;
            if (isNewRecord)
            {
                _data.HighScore = result.FinalScore;
            }

            if (result.WavesCleared > _data.HighestWave)
            {
                _data.HighestWave = result.WavesCleared;
            }

            _data.TotalKills += result.EnemiesKilled;

            if (result.IsVictory)
                _data.TotalVictories++;
            else
                _data.TotalDefeats++;

            if (result.Accuracy > _data.BestAccuracy)
            {
                _data.BestAccuracy = result.Accuracy;
            }

            Save();
            Debug.Log($"[SaveManager] Partida submetida. Pontuação: {result.FinalScore} (Novo Recorde: {isNewRecord})");
            return isNewRecord;
        }
    }
}
