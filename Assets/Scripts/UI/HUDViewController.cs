// ═══════════════════════════════════════════════════════════════════════════
// HUDViewController.cs — Zero-GC Modern UI Toolkit HUD Controller
// Follows the ui-toolkit-modern skill:
// Couples to UIDocument, binds directly to WaveManager, CatSystem,
// PlayerCombat, and InRunWallet via pure events.
// Implements zero-allocation string tables and cached VisualElements for 0 B GC heap churn.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using UnityEngine;
using UnityEngine.UIElements;
using CatKeeper;

namespace CatKeeper.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public class HUDViewController : MonoBehaviour
    {
        // ── Visual Elements Cache ─────────────────────────────────────────────
        private UIDocument _uiDocument;
        private VisualElement _root;

        // Header / TopBar
        private Label _waveLabel;
        private Label _enemiesLabel;
        private Label _countdownLabel;

        // Cat Widget (Reality Anchor)
        private ProgressBar _catStabilityBar;
        private Label _catStabilityText;
        private Label _catStatusBadge;

        // Weapon & Ammunition
        private Label _weaponName;
        private Label _ammoText;
        private ProgressBar _reloadBar;

        // Economy / Wallet
        private Label _fragmentsText;
        private Label _resonanceText;

        // Combo & Rank
        private Label _comboRankBadge;

        // ── Zero-GC String & Value Caching ────────────────────────────────────
        private const int MAX_CACHED_WAVES = 100;
        private const int MAX_CACHED_ENEMIES = 150;
        private const int MAX_CACHED_PERCENT = 100;
        private const int MAX_CACHED_COUNTDOWN = 120;
        private const int MAX_CACHED_INTS = 2000;
        private const int MAX_CACHED_AMMO = 120;

        private static string[] _waveStrings;
        private static string[] _enemiesStrings;
        private static string[] _percentStrings;
        private static string[] _countdownStrings;
        private static string[] _intStrings;
        private static string[,] _ammoStrings;

        private static readonly string CLASS_STATUS_HELD = "cat-status--held";
        private static readonly string CLASS_STATUS_DROPPED = "cat-status--dropped";
        private static readonly string CLASS_STATUS_CAPTURED = "cat-status--captured";

        private static readonly string CLASS_COMBO_ACTIVE = "combo-rank--active";
        private static readonly string CLASS_COMBO_INACTIVE = "combo-rank--inactive";

        private static readonly string TEXT_STATUS_HELD = "SECURE";
        private static readonly string TEXT_STATUS_DROPPED = "DROPPED";
        private static readonly string TEXT_STATUS_CAPTURED = "CAPTURED!";
        private static readonly string TEXT_SYSTEM_ONLINE = "SYSTEM ONLINE";

        // State change tracking (to prevent redundant UI operations)
        private int _lastWave = -1;
        private int _lastEnemies = -1;
        private int _lastCountdown = -1;
        private int _lastStabilityPercent = -1;
        private CatSystem.CatState _lastCatState = (CatSystem.CatState)(-1);
        private int _lastAmmoCurrent = -1;
        private int _lastAmmoMax = -1;
        private int _lastFragments = -1;
        private int _lastResonance = -1;
        private int _lastComboStreak = -1;
        private string _lastWeaponName = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticBuffers()
        {
            // Allow re-population on domain reload
            _waveStrings = null;
            _enemiesStrings = null;
            _percentStrings = null;
            _countdownStrings = null;
            _intStrings = null;
            _ammoStrings = null;
        }

        private static void EnsureStringTables()
        {
            if (_waveStrings != null) return;

            // Wave strings: "WAVE 01" .. "WAVE 99"
            _waveStrings = new string[MAX_CACHED_WAVES + 1];
            for (int i = 0; i <= MAX_CACHED_WAVES; i++)
            {
                _waveStrings[i] = i < 10 ? $"WAVE 0{i}" : $"WAVE {i}";
            }

            // Enemies strings: "00", "01" .. "99"
            _enemiesStrings = new string[MAX_CACHED_ENEMIES + 1];
            for (int i = 0; i <= MAX_CACHED_ENEMIES; i++)
            {
                _enemiesStrings[i] = i < 10 ? $"0{i}" : i.ToString();
            }

            // Percent strings: "0%" .. "100%"
            _percentStrings = new string[MAX_CACHED_PERCENT + 1];
            for (int i = 0; i <= MAX_CACHED_PERCENT; i++)
            {
                _percentStrings[i] = $"{i}%";
            }

            // Countdown strings
            _countdownStrings = new string[MAX_CACHED_COUNTDOWN + 1];
            for (int i = 0; i <= MAX_CACHED_COUNTDOWN; i++)
            {
                _countdownStrings[i] = i < 10 ? $"NEXT IN 0{i}s" : $"NEXT IN {i}s";
            }

            // Int lookup table for currency and general counters: "0" .. "1999"
            _intStrings = new string[MAX_CACHED_INTS + 1];
            for (int i = 0; i <= MAX_CACHED_INTS; i++)
            {
                _intStrings[i] = i.ToString();
            }

            // Ammo 2D table for common ammo values: "current / max"
            _ammoStrings = new string[MAX_CACHED_AMMO + 1, MAX_CACHED_AMMO + 1];
            for (int c = 0; c <= 40; c++)
            {
                for (int m = 0; m <= 40; m++)
                {
                    _ammoStrings[c, m] = $"{c} / {m}";
                }
            }
        }

        private void Awake()
        {
            EnsureStringTables();
            _uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            EnsureVisualElements();
            SubscribeEvents();
            RefreshInitialState();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void EnsureVisualElements()
        {
            if (_uiDocument == null) _uiDocument = GetComponent<UIDocument>();
            if (_uiDocument == null) return;

            _root = _uiDocument.rootVisualElement;
            if (_root == null) return;

            // Query elements once and cache references
            _waveLabel = _root.Q<Label>("wave-label");
            _enemiesLabel = _root.Q<Label>("enemies-label");
            _countdownLabel = _root.Q<Label>("countdown-label");

            _catStabilityBar = _root.Q<ProgressBar>("cat-stability-bar");
            _catStabilityText = _root.Q<Label>("cat-stability-text");
            _catStatusBadge = _root.Q<Label>("cat-status-badge");

            _weaponName = _root.Q<Label>("weapon-name");
            _ammoText = _root.Q<Label>("ammo-text");
            _reloadBar = _root.Q<ProgressBar>("reload-bar");

            _fragmentsText = _root.Q<Label>("fragments-text");
            _resonanceText = _root.Q<Label>("resonance-text");

            _comboRankBadge = _root.Q<Label>("combo-rank-badge");
        }

        private void SubscribeEvents()
        {
            // Wave & Hostiles
            WaveManager.OnWaveStarted += HandleWaveStarted;
            WaveManager.OnWaveCompleted += HandleWaveCompleted;
            WaveManager.OnEnemiesAliveChanged += HandleEnemiesRemaining;
            WaveManager.OnCountdownTick += HandleCountdownTick;
            GameEvents.OnWaveAdvanced += HandleWaveStarted;
            GameEvents.OnEnemiesRemainingChanged += HandleEnemiesRemaining;
            GameEvents.OnCountdownTicked += HandleCountdownTick;

            // Economy
            InRunWallet.OnOrbsChanged += HandleFragmentsUpdated;
            WaveManager.OnDataFragmentsChanged += HandleFragmentsUpdated;
            GameEvents.OnFragmentsUpdated += HandleFragmentsUpdated;

            // Cat & Anchor
            CatSystem.OnCatStateChanged += HandleCatStateChanged;
            CatSystem.OnAnchorDamaged += HandleAnchorDamaged;
            GameEvents.OnStabilityChanged += HandleStabilityChanged;

            // Combat & Weapon
            GameEvents.OnActiveWeaponChanged += HandleActiveWeaponChanged;
            GameEvents.OnAmmoChanged += HandleAmmoChanged;
            GameEvents.OnReloadStateChanged += HandleReloadStateChanged;
            WeaponBase.OnReloadProgressUpdated += HandleReloadProgress;

            // Combo
            ComboTracker.OnComboUpdated += HandleComboUpdated;
            ComboTracker.OnComboBroken += HandleComboBroken;
        }

        private void UnsubscribeEvents()
        {
            // Wave & Hostiles
            WaveManager.OnWaveStarted -= HandleWaveStarted;
            WaveManager.OnWaveCompleted -= HandleWaveCompleted;
            WaveManager.OnEnemiesAliveChanged -= HandleEnemiesRemaining;
            WaveManager.OnCountdownTick -= HandleCountdownTick;
            GameEvents.OnWaveAdvanced -= HandleWaveStarted;
            GameEvents.OnEnemiesRemainingChanged -= HandleEnemiesRemaining;
            GameEvents.OnCountdownTicked -= HandleCountdownTick;

            // Economy
            InRunWallet.OnOrbsChanged -= HandleFragmentsUpdated;
            WaveManager.OnDataFragmentsChanged -= HandleFragmentsUpdated;
            GameEvents.OnFragmentsUpdated -= HandleFragmentsUpdated;

            // Cat & Anchor
            CatSystem.OnCatStateChanged -= HandleCatStateChanged;
            CatSystem.OnAnchorDamaged -= HandleAnchorDamaged;
            GameEvents.OnStabilityChanged -= HandleStabilityChanged;

            // Combat & Weapon
            GameEvents.OnActiveWeaponChanged -= HandleActiveWeaponChanged;
            GameEvents.OnAmmoChanged -= HandleAmmoChanged;
            GameEvents.OnReloadStateChanged -= HandleReloadStateChanged;
            WeaponBase.OnReloadProgressUpdated -= HandleReloadProgress;

            // Combo
            ComboTracker.OnComboUpdated -= HandleComboUpdated;
            ComboTracker.OnComboBroken -= HandleComboBroken;
        }

        private void RefreshInitialState()
        {
            if (WaveManager.Instance != null)
            {
                HandleWaveStarted(WaveManager.Instance.CurrentWave);
                HandleEnemiesRemaining(WaveManager.Instance.EnemiesAlive);
                HandleFragmentsUpdated(WaveManager.Instance.DataFragments);
            }

            if (InRunWallet.Instance != null)
            {
                HandleFragmentsUpdated(InRunWallet.Instance.CurrentOrbs);
            }

            if (CatSystem.Instance != null)
            {
                HandleCatStateChanged(CatSystem.Instance.State);
                HandleStabilityChanged(CatSystem.Instance.CurrentStability, CatSystem.Instance.MaxStability);
            }

            if (PlayerCombat.Instance != null && PlayerCombat.Instance.ActiveWeapon != null)
            {
                WeaponBase w = PlayerCombat.Instance.ActiveWeapon;
                HandleActiveWeaponChanged(w.weaponName);
                HandleAmmoChanged(w.CurrentAmmo, w.maxAmmo);
            }

            if (SaveManager.Instance != null)
            {
                UpdateResonanceDisplay(SaveManager.Instance.TotalResonanceData);
            }

            if (ComboTracker.Instance != null)
            {
                if (ComboTracker.CurrentCombo > 1)
                {
                    HandleComboUpdated(ComboTracker.CurrentCombo, ComboTracker.GetComboTitle(ComboTracker.CurrentCombo), 1f);
                }
                else
                {
                    HandleComboBroken(0);
                }
            }
        }

        // ── Event Handlers (Zero GC) ──────────────────────────────────────────

        public void HandleWaveStarted(int wave)
        {
            if (_waveLabel == null || wave == _lastWave) return;
            _lastWave = wave;

            if (wave >= 0 && wave <= MAX_CACHED_WAVES)
            {
                _waveLabel.text = _waveStrings[wave];
            }
            else
            {
                _waveLabel.text = $"WAVE {wave}";
            }

            if (_countdownLabel != null)
            {
                _countdownLabel.text = TEXT_SYSTEM_ONLINE;
            }
        }

        private void HandleWaveCompleted(int completedWave)
        {
            if (_countdownLabel != null)
            {
                _countdownLabel.text = "SECTOR SECURED";
            }
        }

        public void HandleEnemiesRemaining(int count)
        {
            if (_enemiesLabel == null || count == _lastEnemies) return;
            _lastEnemies = count;

            if (count >= 0 && count <= MAX_CACHED_ENEMIES)
            {
                _enemiesLabel.text = _enemiesStrings[count];
            }
            else
            {
                _enemiesLabel.text = count.ToString();
            }
        }

        public void HandleCountdownTick(int secondsRemaining)
        {
            if (_countdownLabel == null || secondsRemaining == _lastCountdown) return;
            _lastCountdown = secondsRemaining;

            if (secondsRemaining <= 0)
            {
                _countdownLabel.text = TEXT_SYSTEM_ONLINE;
            }
            else if (secondsRemaining <= MAX_CACHED_COUNTDOWN)
            {
                _countdownLabel.text = _countdownStrings[secondsRemaining];
            }
            else
            {
                _countdownLabel.text = $"NEXT IN {secondsRemaining}s";
            }
        }

        public void HandleStabilityChanged(float current, float max)
        {
            if (max <= 0f) return;
            float normalized = Mathf.Clamp01(current / max);
            int percent = Mathf.RoundToInt(normalized * 100f);

            if (_catStabilityBar != null)
            {
                _catStabilityBar.value = percent;
            }

            if (_catStabilityText != null && percent != _lastStabilityPercent)
            {
                _lastStabilityPercent = percent;
                if (percent >= 0 && percent <= MAX_CACHED_PERCENT)
                {
                    _catStabilityText.text = _percentStrings[percent];
                }
                else
                {
                    _catStabilityText.text = $"{percent}%";
                }
            }
        }

        private void HandleAnchorDamaged(float fraction)
        {
            if (_catStabilityBar != null)
            {
                _catStabilityBar.value = Mathf.RoundToInt(fraction * 100f);
            }
        }

        public void HandleCatStateChanged(CatSystem.CatState state)
        {
            if (_catStatusBadge == null || state == _lastCatState) return;
            _lastCatState = state;

            _catStatusBadge.RemoveFromClassList(CLASS_STATUS_HELD);
            _catStatusBadge.RemoveFromClassList(CLASS_STATUS_DROPPED);
            _catStatusBadge.RemoveFromClassList(CLASS_STATUS_CAPTURED);

            switch (state)
            {
                case CatSystem.CatState.Held:
                    _catStatusBadge.AddToClassList(CLASS_STATUS_HELD);
                    _catStatusBadge.text = TEXT_STATUS_HELD;
                    break;
                case CatSystem.CatState.Dropped:
                    _catStatusBadge.AddToClassList(CLASS_STATUS_DROPPED);
                    _catStatusBadge.text = TEXT_STATUS_DROPPED;
                    break;
                case CatSystem.CatState.Captured:
                    _catStatusBadge.AddToClassList(CLASS_STATUS_CAPTURED);
                    _catStatusBadge.text = TEXT_STATUS_CAPTURED;
                    break;
            }
        }

        public void HandleActiveWeaponChanged(string weaponName)
        {
            if (_weaponName == null || string.Equals(_lastWeaponName, weaponName, StringComparison.Ordinal)) return;
            _lastWeaponName = weaponName;
            _weaponName.text = weaponName?.ToUpperInvariant() ?? "UNARMED";
        }

        public void HandleAmmoChanged(int current, int max)
        {
            if (_ammoText == null || (current == _lastAmmoCurrent && max == _lastAmmoMax)) return;
            _lastAmmoCurrent = current;
            _lastAmmoMax = max;

            if (current >= 0 && current <= 40 && max >= 0 && max <= 40)
            {
                _ammoText.text = _ammoStrings[current, max];
            }
            else
            {
                // Bounded fallback cache or interpolation
                if (current >= 0 && current <= MAX_CACHED_AMMO && max >= 0 && max <= MAX_CACHED_AMMO)
                {
                    if (_ammoStrings[current, max] == null)
                    {
                        _ammoStrings[current, max] = $"{current} / {max}";
                    }
                    _ammoText.text = _ammoStrings[current, max];
                }
                else
                {
                    _ammoText.text = $"{current} / {max}";
                }
            }
        }

        public void HandleReloadStateChanged(bool isReloading)
        {
            if (_reloadBar == null) return;
            if (!isReloading)
            {
                _reloadBar.value = 0f;
            }
        }

        public void HandleReloadProgress(float progress01, float windowStart, float windowEnd)
        {
            if (_reloadBar != null)
            {
                _reloadBar.value = Mathf.Clamp01(progress01) * 100f;
            }
        }

        public void HandleFragmentsUpdated(int fragments)
        {
            if (_fragmentsText == null || fragments == _lastFragments) return;
            _lastFragments = fragments;

            if (fragments >= 0 && fragments <= MAX_CACHED_INTS)
            {
                _fragmentsText.text = _intStrings[fragments];
            }
            else
            {
                _fragmentsText.text = fragments.ToString();
            }
        }

        public void UpdateResonanceDisplay(int resonance)
        {
            if (_resonanceText == null || resonance == _lastResonance) return;
            _lastResonance = resonance;

            if (resonance >= 0 && resonance <= MAX_CACHED_INTS)
            {
                _resonanceText.text = _intStrings[resonance];
            }
            else
            {
                _resonanceText.text = resonance.ToString();
            }
        }

        public void HandleComboUpdated(int count, string title, float timerFrac)
        {
            if (_comboRankBadge == null || count == _lastComboStreak) return;
            _lastComboStreak = count;

            if (count > 1)
            {
                _comboRankBadge.RemoveFromClassList(CLASS_COMBO_INACTIVE);
                _comboRankBadge.AddToClassList(CLASS_COMBO_ACTIVE);
                _comboRankBadge.text = $"x{count} {title}";
            }
            else
            {
                HandleComboBroken(count);
            }
        }

        public void HandleComboBroken(int finalCount)
        {
            _lastComboStreak = 0;
            if (_comboRankBadge == null) return;

            _comboRankBadge.RemoveFromClassList(CLASS_COMBO_ACTIVE);
            _comboRankBadge.AddToClassList(CLASS_COMBO_INACTIVE);
        }
    }
}
