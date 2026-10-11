// ═══════════════════════════════════════════════════════════════════════════
// UpgradeShop.cs  (Weapon-Aware Edition)
// Attach : Any persistent GameObject ("ShopManager").
//          No Inspector wiring needed — resolves all refs via FindFirstObjectByType.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using UnityEngine;

namespace CatKeeper
{
    [DisallowMultipleComponent]
    public class UpgradeShop : MonoBehaviour
    {
        // ── Upgrade Costs ─────────────────────────────────────────────────────
        [Header("Costs (DataFragments)")]
        [SerializeField] private int costDamageUpgrade       = 3;
        [SerializeField] private int costFireRateUpgrade     = 4;
        [SerializeField] private int costAnchorHeal          = 5;
        [SerializeField] private int costMaxStabilityBoost   = 8;
        [SerializeField] private int costCarrierAgility      = 4;
        [SerializeField] private int costTemporalAegis       = 4;
        [SerializeField] private int costScatterShotgun      = 6;
        [SerializeField] private int costQuantumArcBeam      = 10;

        [Header("Upgrade Values")]
        [SerializeField] private float damageUpgradeAmount       = 10f;
        [SerializeField] private float fireRateReductionSeconds  = 0.02f;
        [SerializeField] private float anchorHealAmount          = 20f;
        [SerializeField] private float stabilityBoostAmount      = 25f;
        [SerializeField] private float carrierAgilityBonus       = 0.25f;
        [SerializeField] private float aegisDuration             = 45f;
        [SerializeField] private int   aegisCharges              = 2;

        // ── Events ────────────────────────────────────────────────────────────
        public event Action<bool>   OnShopToggled;          // → show/hide shop panel
        public event Action<string> OnPurchaseSucceeded;    // → success toast
        public event Action<string> OnPurchaseFailed;       // → failure toast

        public static UpgradeShop Instance { get; private set; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        // ── State ─────────────────────────────────────────────────────────────
        public bool IsShopOpen { get; private set; }

        // ── Cached refs ───────────────────────────────────────────────────────
        private WaveManager  _waveManager;
        private PlayerCombat _combat;
        private CatSystem    _catSystem;

        // ── Unity ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _waveManager = FindFirstObjectByType<WaveManager>();
            _combat      = FindFirstObjectByType<PlayerCombat>();
            _catSystem   = FindFirstObjectByType<CatSystem>();

            if (_waveManager == null) Debug.LogError("[UpgradeShop] WaveManager not found.");
            if (_combat      == null) Debug.LogError("[UpgradeShop] PlayerCombat not found.");
            if (_catSystem   == null) Debug.LogError("[UpgradeShop] CatSystem not found.");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            WaveManager.OnWaveCompleted += HandleWaveCompleted;
            WaveManager.OnWaveStarted   += HandleWaveStarted;
            CatSystem.OnRealityCollapsed += HandleRealityCollapsed;
        }

        private void OnDisable()
        {
            WaveManager.OnWaveCompleted -= HandleWaveCompleted;
            WaveManager.OnWaveStarted   -= HandleWaveStarted;
            CatSystem.OnRealityCollapsed -= HandleRealityCollapsed;
        }

        private void HandleWaveCompleted(int _) => OpenShop();
        private void HandleWaveStarted(int _) => CloseShop();

        // ── Shop Open/Close ───────────────────────────────────────────────────
        private void OpenShop()
        {
            IsShopOpen = true;
            OnShopToggled?.Invoke(true);
        }

        public void CloseShop()
        {
            if (!IsShopOpen) return;
            IsShopOpen = false;
            OnShopToggled?.Invoke(false);
        }

        // ── Purchases ─────────────────────────────────────────────────────────

        /// <summary>
        /// Increases the active weapon's base damage permanently via PlayerCombat.
        /// Fury multiplier is correctly reapplied by PlayerCombat internally.
        /// </summary>
        public void BuyDamageUpgrade()
        {
            if (!TryPurchase(costDamageUpgrade, "Damage Upgrade")) return;
            _combat.UpgradeBaseDamage(damageUpgradeAmount);
        }

        /// <summary>Reduces the active weapon's fire cooldown permanently.</summary>
        public void BuyFireRateUpgrade()
        {
            if (!TryPurchase(costFireRateUpgrade, "Fire Rate Upgrade")) return;
            _combat.UpgradeFireRate(fireRateReductionSeconds);
        }

        /// <summary>Restore Anchor stability.</summary>
        public void BuyAnchorHeal()
        {
            if (!TryPurchase(costAnchorHeal, "Anchor Heal")) return;
            _catSystem.RestoreStability(anchorHealAmount);
        }

        /// <summary>Boost max stability pool and heal for the same amount.</summary>
        public void BuyMaxStabilityBoost()
        {
            if (!TryPurchase(costMaxStabilityBoost, "Stability Boost")) return;
            _catSystem.ExpandMaxStability(stabilityBoostAmount);
        }

        /// <summary>Upgrades movement speed when carrying the cat.</summary>
        public void BuyCarrierAgility()
        {
            if (!TryPurchase(costCarrierAgility, "Carrier Agility +25%")) return;
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null)
            {
                pc.UpgradeCarrierAgility(carrierAgilityBonus);
            }
        }

        /// <summary>Applies a protective 2-hit Aegis shield on the cat/pedestal.</summary>
        public void BuyTemporalAegis()
        {
            if (PlayerBuffManager.Instance != null && PlayerBuffManager.Instance.IsAegisShieldActive)
            {
                Fail("Temporal Aegis shield already active!");
                return;
            }

            if (!TryPurchase(costTemporalAegis, "Temporal Aegis Shield")) return;
            PlayerBuffManager.Instance?.ApplyTemporalAegis(aegisDuration, aegisCharges);
        }

        public int CostDamageUpgrade       => costDamageUpgrade;
        public int CostFireRateUpgrade     => costFireRateUpgrade;
        public int CostAnchorHeal          => costAnchorHeal;
        public int CostMaxStabilityBoost   => costMaxStabilityBoost;
        public int CostCarrierAgility      => costCarrierAgility;
        public int CostTemporalAegis       => costTemporalAegis;
        public int CostScatterShotgun      => costScatterShotgun;
        public int CostQuantumArcBeam      => costQuantumArcBeam;

        public bool IsScatterShotgunUnlocked()
        {
            return WeaponArsenalManager.Instance != null && WeaponArsenalManager.Instance.IsWeaponUnlocked(WeaponArsenalManager.SlotScatterShotgun);
        }

        public bool IsQuantumArcBeamUnlocked()
        {
            return WeaponArsenalManager.Instance != null && WeaponArsenalManager.Instance.IsWeaponUnlocked(WeaponArsenalManager.SlotQuantumArc);
        }

        public void BuyScatterShotgun()
        {
            if (IsScatterShotgunUnlocked())
            {
                Fail("Scatter Shotgun already owned!");
                return;
            }

            if (!TryPurchase(costScatterShotgun, "Scatter Shotgun")) return;
            WeaponArsenalManager.Instance?.UnlockWeapon(WeaponArsenalManager.SlotScatterShotgun);
        }

        public void BuyQuantumArcBeam()
        {
            if (IsQuantumArcBeamUnlocked())
            {
                Fail("Quantum Arc Beam already owned!");
                return;
            }

            if (!TryPurchase(costQuantumArcBeam, "Quantum Arc Beam")) return;
            WeaponArsenalManager.Instance?.UnlockWeapon(WeaponArsenalManager.SlotQuantumArc);
        }

        // ── Core Gate ─────────────────────────────────────────────────────────
        private bool TryPurchase(int cost, string name)
        {
            if (!IsShopOpen)
            {
                Fail("Shop is not open.");
                return false;
            }

            if (_waveManager == null || _combat == null || _catSystem == null)
            {
                Fail("System reference missing.");
                return false;
            }

            if (!_waveManager.TrySpendDataFragments(cost))
            {
                Fail($"Necessita de {cost} ⬡, você possui {_waveManager.DataFragments} ⬡.");
                return false;
            }

            OnPurchaseSucceeded?.Invoke(name);
            Debug.Log($"[UpgradeShop] Purchased: {name}");
            return true;
        }

        private void Fail(string reason)
        {
            OnPurchaseFailed?.Invoke(reason);
            Debug.Log($"[UpgradeShop] Blocked: {reason}");
        }

        // ── Cleanup ───────────────────────────────────────────────────────────
        private void HandleRealityCollapsed() { CloseShop(); enabled = false; }
    }
}
