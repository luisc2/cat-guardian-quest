using System;
using System.Collections.Generic;
using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper
{
    [Serializable]
    public class PermanentUpgradeDefinition
    {
        public string id;
        public string displayName;
        public string description;
        public int maxLevel = 5;
        public float bonusPerLevel;
        public int[] costs;

        public PermanentUpgradeDefinition(string id, string name, string desc, float bonus, int[] costs)
        {
            this.id = id;
            this.displayName = name;
            this.description = desc;
            this.bonusPerLevel = bonus;
            this.costs = costs;
            this.maxLevel = costs != null ? costs.Length : 5;
        }
    }

    [Serializable]
    public class FelineArchetypeDefinition
    {
        public string id;
        public string displayName;
        public string description;
        public int unlockCost;

        public FelineArchetypeDefinition(string id, string name, string desc, int cost)
        {
            this.id = id;
            this.displayName = name;
            this.description = desc;
            this.unlockCost = cost;
        }
    }

    /// <summary>
    /// HangarManager — Núcleo da meta-progressão e Hangar Quântico.
    /// Gerencia compra de upgrades permanentes, arquétipos felinos e reflexos no gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    public class HangarManager : MonoBehaviour
    {
        public static HangarManager Instance { get; private set; }

        public static event Action OnHangarStateChanged;

        private readonly Dictionary<string, PermanentUpgradeDefinition> _upgradeDefinitions = new Dictionary<string, PermanentUpgradeDefinition>();
        private readonly List<PermanentUpgradeDefinition> _upgradesList = new List<PermanentUpgradeDefinition>();

        private readonly Dictionary<string, FelineArchetypeDefinition> _archetypeDefinitions = new Dictionary<string, FelineArchetypeDefinition>();
        private readonly List<FelineArchetypeDefinition> _archetypesList = new List<FelineArchetypeDefinition>();

        [Header("Cat Registry")]
        [SerializeField] private CatRegistrySO _catRegistry;

        // ── Bônus Estáticos em Gameplay (Zero-GC) ───────────────────────────────
        public static float PermanentBonusHP
        {
            get
            {
                int lvl = SaveManager.Instance != null ? SaveManager.Instance.GetUpgradeLevel("cyber_armor") : 0;
                return lvl * 20f;
            }
        }

        public static float PermanentDamageBonusPercent
        {
            get
            {
                int lvl = SaveManager.Instance != null ? SaveManager.Instance.GetUpgradeLevel("tachyon_conductors") : 0;
                return lvl * 0.08f;
            }
        }

        public static float PermanentMoveSpeedBonus => PermanentDamageBonusPercent * 0.5f;

        public static float PermanentRetainedOrbsPercent
        {
            get
            {
                int lvl = SaveManager.Instance != null ? SaveManager.Instance.GetUpgradeLevel("vacuum_pouch") : 0;
                return lvl * 0.10f;
            }
        }

        public static float PermanentMaxStabilityBonus => PermanentRetainedOrbsPercent * 200f;

        public static float PermanentPedestalSnapBonus
        {
            get
            {
                int lvl = SaveManager.Instance != null ? SaveManager.Instance.GetUpgradeLevel("anchor_tuning") : 0;
                return lvl * 0.40f;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (FindFirstObjectByType<HangarManager>() == null)
            {
                GameObject go = new GameObject("HangarManager", typeof(HangarManager));
                if (Application.isPlaying)
                {
                    DontDestroyOnLoad(go);
                }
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
            InitializeCatalog();
        }

        private void InitializeCatalog()
        {
            _upgradeDefinitions.Clear();
            _upgradesList.Clear();

            // 1. Blindagem de Nêutrons (+20 HP Max por nível)
            RegisterUpgrade(new PermanentUpgradeDefinition(
                "cyber_armor",
                "Blindagem de Nêutrons",
                "+20 de Vida Máxima do Guardião por nível.",
                20f,
                new int[] { 30, 60, 120, 220, 380 }));

            // 2. Condutor de Taquiões (+8% Dano Base por nível)
            RegisterUpgrade(new PermanentUpgradeDefinition(
                "tachyon_conductors",
                "Condutor de Taquiões",
                "+8% de Dano Base universal de todas as armas.",
                0.08f,
                new int[] { 40, 80, 160, 280, 450 }));

            // 3. Bolsa de Vácuo (+10% Orbes retidos por nível)
            RegisterUpgrade(new PermanentUpgradeDefinition(
                "vacuum_pouch",
                "Bolsa de Vácuo",
                "+10% de Orbes de Entropia retidos após a derrota por nível.",
                0.10f,
                new int[] { 35, 70, 140, 240, 400 }));

            // 4. Sintonia da Âncora (+Velocidade de restauração / snap)
            RegisterUpgrade(new PermanentUpgradeDefinition(
                "anchor_tuning",
                "Sintonia da Âncora",
                "+25% na velocidade de restauração e +0.40m no raio do TAURIEL-01.",
                0.40f,
                new int[] { 45, 90, 180, 300, 500 }));

            // 4 Arquétipos Felinos Oficiais
            _archetypeDefinitions.Clear();
            _archetypesList.Clear();

            RegisterArchetype(new FelineArchetypeDefinition(
                "cat_tauriel",
                "TAURIEL-01",
                "O Simbiótico Instável — Emite ondas de choque de ressonância em sequências de abates.",
                0));

            RegisterArchetype(new FelineArchetypeDefinition(
                "cat_felis",
                "FELIS-01",
                "Pulso de Sobrecarga EMP — Paralisia estática e alta cadência ao ser transportado.",
                200));

            RegisterArchetype(new FelineArchetypeDefinition(
                "cat_bastet",
                "BASTET-V",
                "Agilidade Protetora — Aumenta a velocidade de esquiva e concede blindagem cinética temporal.",
                350));

            RegisterArchetype(new FelineArchetypeDefinition(
                "cat_nikola",
                "NIKOLA-X",
                "Singularidade Gravitacional — Cria micro-vórtices de atração magnética para todos os coletáveis.",
                500));
        }

        private void RegisterUpgrade(PermanentUpgradeDefinition def)
        {
            _upgradeDefinitions[def.id] = def;
            _upgradesList.Add(def);
        }

        private void RegisterArchetype(FelineArchetypeDefinition def)
        {
            _archetypeDefinitions[def.id] = def;
            _archetypesList.Add(def);
        }

        public IReadOnlyList<PermanentUpgradeDefinition> GetAllUpgrades() => _upgradesList;
        public IReadOnlyList<FelineArchetypeDefinition> GetAllArchetypes() => _archetypesList;

        public int GetUpgradeLevel(string upgradeId)
        {
            return SaveManager.Instance != null ? SaveManager.Instance.GetUpgradeLevel(upgradeId) : 0;
        }

        public int GetUpgradeCost(string upgradeId)
        {
            if (!_upgradeDefinitions.TryGetValue(upgradeId, out var def)) return -1;
            int level = GetUpgradeLevel(upgradeId);
            if (level >= def.maxLevel) return -1;
            return def.costs[level];
        }

        public bool TryBuyUpgrade(string upgradeId)
        {
            if (!_upgradeDefinitions.TryGetValue(upgradeId, out var def)) return false;
            int level = GetUpgradeLevel(upgradeId);
            if (level >= def.maxLevel) return false;

            int cost = def.costs[level];
            if (SaveManager.Instance == null || !SaveManager.Instance.TrySpendResonanceCrystals(cost))
            {
                MobileHaptics.TriggerHeavyWarning();
                return false;
            }

            SaveManager.Instance.SetUpgradeLevel(upgradeId, level + 1);
            MobileHaptics.TriggerHeavyImpact();
            AudioManager.Instance?.PlayUpgradePurchased();
            OnHangarStateChanged?.Invoke();

            Debug.Log($"<color=cyan>[HangarManager]</color> Upgrade {def.displayName} comprado! Nível {level + 1}/{def.maxLevel}.");
            return true;
        }

        public bool IsArchetypeUnlocked(string catId)
        {
            return SaveManager.Instance != null && SaveManager.Instance.IsCatUnlocked(catId);
        }

        public bool TryUnlockArchetype(string catId)
        {
            if (!_archetypeDefinitions.TryGetValue(catId, out var def)) return false;
            if (IsArchetypeUnlocked(catId)) return false;

            if (SaveManager.Instance == null || !SaveManager.Instance.TrySpendResonanceCrystals(def.unlockCost))
            {
                MobileHaptics.TriggerHeavyWarning();
                return false;
            }

            SaveManager.Instance.UnlockCat(catId);
            MobileHaptics.TriggerHeavyImpact();
            AudioManager.Instance?.PlayUpgradePurchased();
            OnHangarStateChanged?.Invoke();

            Debug.Log($"<color=cyan>[HangarManager]</color> Arquétipo {def.displayName} desbloqueado!");
            return true;
        }

        public void SelectArchetype(string catId)
        {
            if (!IsArchetypeUnlocked(catId)) return;

            SaveManager.Instance?.SetSelectedCat(catId);
            MobileHaptics.TriggerLightImpact();
            OnHangarStateChanged?.Invoke();
        }

        public string GetSelectedArchetype()
        {
            return SaveManager.Instance != null ? SaveManager.Instance.SelectedCatId : "cat_tauriel";
        }
    }
}
