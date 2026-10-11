// ═══════════════════════════════════════════════════════════════════════════
// PlayerCombat.cs  (Quantum Synergy & One-Handed Firing Edition)
// Attach : Player root (or a "WeaponPivot" child).
//
// FEATURES:
//   • One-Handed Firing — Shooting is enabled while carrying the cat, applying
//     the one-handed penalty (0.85x damage, 1.25x fire delay) with quantum ricochet synergy!
//   • Active Reload bonus integration — consumed/buffed with +25% magazine overcharge.
//   • Event-driven zero-heap Fury charging, auto-activation, and combo milestone integration.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CatKeeper;

[DisallowMultipleComponent]
public class PlayerCombat : MonoBehaviour
{
    public static PlayerCombat Instance { get; private set; }

    // ── Inspector: Auto-Shoot ─────────────────────────────────────────────────
    [Header("Auto-Shoot")]
    public bool autoShootEnabled = false;
    [SerializeField] private float autoShootRadius = 20f;
    [SerializeField] private float autoAimTickRate  = 0.1f;
    [SerializeField] private LayerMask enemyMask    = ~0;

    // ── Inspector: Fire Point ─────────────────────────────────────────────────
    [Header("Fire Point")]
    [SerializeField] private Transform firePoint;

    // ── Inspector: One-Handed Penalty ─────────────────────────────────────────
    [Header("One-Handed Penalty (Cat Held)")]
    [Tooltip("Fire rate multiplier applied while the player is holding the cat. " +
             "Values > 1 increase the delay between shots (i.e. 1.25 = 25% slower).")]
    [SerializeField] private float penaltyFireRateMultiplier = 1.25f;

    [Tooltip("Damage multiplier applied while the player is holding the cat. " +
             "Values < 1 reduce damage (i.e. 0.85 = 15% less damage).")]
    [SerializeField] private float penaltyDamageMultiplier = 0.85f;

    // ── Inspector: Fury Mode ──────────────────────────────────────────────────
    [Header("Fury Mode")]
    [SerializeField] private float maxFury               = 100f;
    [SerializeField] private float furyGainPerAnchorHit  = 30f;
    [SerializeField] private float furyDuration          = 10f;
    [SerializeField] private float furyDamageMultiplier  = 2f;
    [SerializeField] private float furyFireRateDivisor   = 2f;
    [SerializeField] private bool  autoActivateFury      = true;

    // ── Inspector: Audio ──────────────────────────────────────────────────────
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip   furyActivateSFX;

    // ── Public State ──────────────────────────────────────────────────────────
    public float      CurrentFury  { get; private set; }
    public float      MaxFury      => maxFury;
    public float      FuryFraction => CurrentFury / maxFury;
    public bool       IsFuryActive { get; private set; }
    public WeaponBase ActiveWeapon { get; private set; }

    // ── Events ────────────────────────────────────────────────────────────────
    public event Action<float>    OnFuryChanged;
    public event Action<bool>     OnFuryModeChanged;
    public event Action<int, int> OnAmmoChanged;
    public event Action           OnReloadStart;
    public event Action           OnReloadEnd;
    public event Action           OnFired;

    // ── Private: Fury & Weapon Snapshots ──────────────────────────────────────
    private float _baseDamageSnapshot;
    private float _baseFireRateSnapshot;
    private float _permanentBonusDamage;
    private float _permanentFireRateReduction;

    // ── Private: Penalty ──────────────────────────────────────────────────────
    private bool _penaltyActive;

    // ── Private: Auto-Shoot ───────────────────────────────────────────────────
    private Camera    _cam;
    private Transform _camTransform;
    private float     _furyEndTime;
    private bool      _triggerHeld;
    private bool      _mobileTriggerHeld;
    private IDamageable _autoTarget;
    private float     _nextAutoTickTime;

    // Static overlap buffer — allocated once, reused every tick (zero GC)
    private static readonly Collider[] _overlapBuffer = new Collider[32];

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        _cam = Camera.main;
        if (_cam == null) Debug.LogError("[PlayerCombat] Camera.main not found.");
        _camTransform = _cam?.transform;

        if (GetComponent<WeaponArsenalManager>() == null)
        {
            gameObject.AddComponent<WeaponArsenalManager>();
        }

        EquipWeapon(GetComponentInChildren<WeaponBase>());

        if (firePoint == null)
        {
            Transform foundFirePoint = transform.Find("FirePoint");
            firePoint = foundFirePoint != null ? foundFirePoint : transform;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        CatSystem.OnAnchorDamaged    += HandleAnchorDamaged;
        CatSystem.OnRealityCollapsed += HandleRealityCollapsed;
        CatSystem.OnCatStateChanged  += HandleCatStateChanged;
    }

    private void OnDisable()
    {
        CatSystem.OnAnchorDamaged    -= HandleAnchorDamaged;
        CatSystem.OnRealityCollapsed -= HandleRealityCollapsed;
        CatSystem.OnCatStateChanged  -= HandleCatStateChanged;
    }

    private static readonly List<UnityEngine.EventSystems.RaycastResult> _uiRaycastHits = new List<UnityEngine.EventSystems.RaycastResult>(8);
    private static UnityEngine.EventSystems.PointerEventData _cachedPointerData;

    private bool IsPointerOverBlockingUI()
    {
        if (UpgradeShop.Instance != null && UpgradeShop.Instance.IsShopOpen) return true;
        if (QuantumSurgeController.Instance != null && QuantumSurgeController.Instance.IsSurgeOpen) return true;
        if (MapSelectionUI.Instance != null && MapSelectionUI.Instance.IsOpen) return true;
        if (MatchEndUI.Instance != null && MatchEndUI.Instance.IsOpen) return true;
        if (Time.timeScale <= 0.001f) return true;

        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null || !es.IsPointerOverGameObject()) return false;

        if (_cachedPointerData == null)
        {
            _cachedPointerData = new UnityEngine.EventSystems.PointerEventData(es);
        }
        _cachedPointerData.position = Input.mousePosition;
        _uiRaycastHits.Clear();
        es.RaycastAll(_cachedPointerData, _uiRaycastHits);

        for (int i = 0; i < _uiRaycastHits.Count; i++)
        {
            var hitGo = _uiRaycastHits[i].gameObject;
            if (hitGo == null) continue;

            string goName = hitGo.name;
            // Non-interactive HUD elements, health bars, mobile controls, and offscreen indicators must never block shooting
            if (goName.Contains("Joystick") || goName.StartsWith("BtnShoot") || 
                goName.Contains("Boss") || goName.Contains("HUD") || 
                goName.Contains("Cat") || goName.Contains("Marker") || 
                goName.Contains("Bar") || goName.Contains("Health") ||
                goName.Contains("Fill") || goName.Contains("Backdrop"))
            {
                continue;
            }

            var button = hitGo.GetComponentInParent<UnityEngine.UI.Button>();
            if (button != null && button.interactable && button.gameObject.activeInHierarchy)
            {
                if (button.name.StartsWith("Btn_SectorSelect") || button.name.Contains("Menu") || 
                    button.name.Contains("Pause") || button.name.Contains("Buy") || button.name.Contains("Close"))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void Update()
    {
        TickFuryExpiry();
        TickAutoShoot();

#if UNITY_EDITOR || UNITY_STANDALONE
        bool isPointerOverUI = IsPointerOverBlockingUI();
        bool pcFiring = Input.GetMouseButton(0) && !isPointerOverUI;
        _triggerHeld = pcFiring || _mobileTriggerHeld;
#else
        _triggerHeld = _mobileTriggerHeld;
#endif

        if (_triggerHeld)
        {
            FireStraight();
        }
    }

    // ── Weapon Management ─────────────────────────────────────────────────────
    public void EquipWeapon(WeaponBase weapon)
    {
        if (weapon == null) return;

        if (ActiveWeapon != null)
        {
            ActiveWeapon.OnAmmoChanged -= PropagateAmmoChanged;
            ActiveWeapon.OnReloadStart -= PropagateReloadStart;
            ActiveWeapon.OnReloadEnd   -= PropagateReloadEnd;
            ActiveWeapon.OnFired       -= PropagateFired;
        }

        ActiveWeapon = weapon;

        ActiveWeapon.OnAmmoChanged += PropagateAmmoChanged;
        ActiveWeapon.OnReloadStart += PropagateReloadStart;
        ActiveWeapon.OnReloadEnd   += PropagateReloadEnd;
        ActiveWeapon.OnFired       += PropagateFired;

        _baseDamageSnapshot   = ActiveWeapon.baseDamage + _permanentBonusDamage;
        _baseFireRateSnapshot = Mathf.Max(0.05f, ActiveWeapon.fireRate - _permanentFireRateReduction);

        if (_penaltyActive) ApplyPenaltyToWeapon();
        if (IsFuryActive)   ApplyFuryToWeapon();

        OnAmmoChanged?.Invoke(ActiveWeapon.CurrentAmmo, ActiveWeapon.maxAmmo);
    }

    // ── Mobile UI Hooks ───────────────────────────────────────────────────────
    public void OnShootButtonPressed()
    {
        _mobileTriggerHeld = true;
        _triggerHeld = true;
        FireStraight();
    }

    /// <summary>
    /// Quick-Tap Auto-Aim: searches for the closest alive enemy within range,
    /// turns the player to face them, and fires. Zero GC allocations.
    /// </summary>
    public bool PerformQuickTapAutoAim(float searchRadius = 22f)
    {
        if (ActiveWeapon == null) return false;

        int count = Physics.OverlapSphereNonAlloc(
            transform.position, searchRadius, _overlapBuffer, enemyMask,
            QueryTriggerInteraction.Ignore);

        IDamageable nearestTarget = null;
        float bestDsq = float.MaxValue;
        Vector3 playerPos = transform.position;

        for (int i = 0; i < count; i++)
        {
            var col = _overlapBuffer[i];
            if (col == null) continue;

            var candidate = col.GetComponentInParent<IDamageable>();
            if (candidate == null) continue;

            if (candidate is EnemyHealth eh && !eh.IsAlive) continue;

            Vector3 candPos = ((Component)candidate).transform.position;
            candPos.y = playerPos.y;
            float dsq = Vector3.SqrMagnitude(candPos - playerPos);

            if (dsq < bestDsq)
            {
                bestDsq = dsq;
                nearestTarget = candidate;
            }
        }

        if (nearestTarget != null)
        {
            Vector3 aimDir = ((Component)nearestTarget).transform.position - playerPos;
            aimDir.y = 0f;
            if (aimDir.sqrMagnitude > 0.001f)
            {
                aimDir.Normalize();
                transform.rotation = Quaternion.LookRotation(aimDir);
                var pc = GetComponent<PlayerController>();
                if (pc != null)
                {
                    pc.lookDelta = new Vector2(aimDir.x, aimDir.z);
                }
            }
            TryFireAtTarget(nearestTarget, aimDir);
            return true;
        }
        else
        {
            FireStraight();
            return false;
        }
    }

    private void FireStraight()
    {
        if (ActiveWeapon == null) { Debug.LogWarning("No ActiveWeapon assigned to Player!"); return; }
        if (firePoint == null) return;
        Vector3 shootDir = transform.forward;
        shootDir.y = 0f;
        shootDir.Normalize();
        ActiveWeapon.Fire(firePoint, shootDir, null);
    }

    public void OnShootButtonReleased()
    {
        _mobileTriggerHeld = false;
        _triggerHeld = false;
        if (ActiveWeapon is SingularityBeam beam) beam.BeamActive = false;
    }

    public void OnReloadButtonPressed() => ActiveWeapon?.RequestReload();

    // ── Auto-Shoot Tick ───────────────────────────────────────────────────────
    private void TickAutoShoot()
    {
        if (!autoShootEnabled || ActiveWeapon == null) return;
        if (Time.time < _nextAutoTickTime) return;

        _nextAutoTickTime = Time.time + autoAimTickRate;

        int count = Physics.OverlapSphereNonAlloc(
            transform.position, autoShootRadius, _overlapBuffer, enemyMask,
            QueryTriggerInteraction.Ignore);

        _autoTarget = null;
        float bestDsq = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            var candidate = _overlapBuffer[i].GetComponentInParent<IDamageable>();
            if (candidate == null) continue;

            float dsq = Vector3.SqrMagnitude(
                ((Component)candidate).transform.position - transform.position);

            if (dsq < bestDsq) { bestDsq = dsq; _autoTarget = candidate; }
        }

        if (_autoTarget == null) return;

        Vector3 dir = (((Component)_autoTarget).transform.position - transform.position).normalized;
        TryFireAtTarget(_autoTarget, dir);
    }

    // ── Fire ──────────────────────────────────────────────────────────────────
    private void TryFireAtTarget(IDamageable target, Vector3 direction)
    {
        if (ActiveWeapon == null) { Debug.LogWarning("No ActiveWeapon assigned to Player!"); return; }
        if (firePoint == null) return;
        if (ActiveWeapon.Fire(firePoint, direction, target))
        {
            CatKeeper.Core.MobileHaptics.TriggerLightImpact();
        }
    }

    // ── One-Handed Penalty ────────────────────────────────────────────────────
    private void HandleCatStateChanged(CatSystem.CatState newState)
    {
        bool shouldPenalise = (newState == CatSystem.CatState.Held);

        if (shouldPenalise == _penaltyActive) return;

        _penaltyActive = shouldPenalise;

        if (_penaltyActive)
        {
            ApplyPenaltyToWeapon();
            Debug.Log("[PlayerCombat] One-handed penalty applied (cat held). Quantum Infused shots active!");
        }
        else
        {
            RemovePenaltyFromWeapon();
            Debug.Log("[PlayerCombat] One-handed penalty removed (cat released).");
        }
    }

    private void ApplyPenaltyToWeapon()
    {
        if (ActiveWeapon == null) return;

        float penalisedDamage   = _baseDamageSnapshot   * penaltyDamageMultiplier;
        float penalisedFireRate = _baseFireRateSnapshot  * penaltyFireRateMultiplier;

        ActiveWeapon.baseDamage = IsFuryActive
            ? penalisedDamage * furyDamageMultiplier
            : penalisedDamage;

        ActiveWeapon.fireRate = IsFuryActive
            ? penalisedFireRate / furyFireRateDivisor
            : penalisedFireRate;
    }

    private void RemovePenaltyFromWeapon()
    {
        if (ActiveWeapon == null) return;

        ActiveWeapon.baseDamage = IsFuryActive
            ? _baseDamageSnapshot * furyDamageMultiplier
            : _baseDamageSnapshot;

        ActiveWeapon.fireRate = IsFuryActive
            ? _baseFireRateSnapshot / furyFireRateDivisor
            : _baseFireRateSnapshot;
    }

    // ── Fury: Charging ────────────────────────────────────────────────────────
    private void HandleAnchorDamaged(float _)
    {
        if (IsFuryActive) return;

        AddFury(furyGainPerAnchorHit);
    }

    public void AddFury(float amount)
    {
        if (IsFuryActive) return;

        if (WaveManager.Instance != null && WaveManager.Instance.CurrentWaveEvent == WaveEventType.QuantumSurge)
        {
            amount *= 2.0f;
        }

        CurrentFury = Mathf.Min(maxFury, CurrentFury + amount);
        OnFuryChanged?.Invoke(CurrentFury);
        GameEvents.RaiseFuryChanged(CurrentFury, maxFury);

        if (autoActivateFury && CurrentFury >= maxFury)
            ActivateFury();
    }

    // ── Fury: Activation ─────────────────────────────────────────────────────
    public void ActivateFury()
    {
        if (IsFuryActive || ActiveWeapon == null) return;

        IsFuryActive  = true;
        _furyEndTime  = Time.time + furyDuration;
        CurrentFury   = maxFury;

        _baseDamageSnapshot   = _penaltyActive
            ? ActiveWeapon.baseDamage / penaltyDamageMultiplier
            : ActiveWeapon.baseDamage;

        _baseFireRateSnapshot = _penaltyActive
            ? ActiveWeapon.fireRate / penaltyFireRateMultiplier
            : ActiveWeapon.fireRate;

        ApplyFuryToWeapon();

        audioSource?.PlayOneShot(furyActivateSFX);
        OnFuryModeChanged?.Invoke(true);
        GameEvents.RaiseFuryChanged(CurrentFury, maxFury);
        GameEvents.RaiseFuryStateToggled(true);

        Debug.Log($"[PlayerCombat] FURY ACTIVE — DMG ×{furyDamageMultiplier}  Rate ÷{furyFireRateDivisor}  Penalty: {_penaltyActive}");
    }

    // ── Fury: Expiry ─────────────────────────────────────────────────────────
    private void TickFuryExpiry()
    {
        if (!IsFuryActive || Time.time < _furyEndTime) return;

        IsFuryActive = false;
        CurrentFury  = 0f;

        if (ActiveWeapon != null)
        {
            if (_penaltyActive)
                ApplyPenaltyToWeapon();
            else
            {
                ActiveWeapon.baseDamage = _baseDamageSnapshot;
                ActiveWeapon.fireRate   = _baseFireRateSnapshot;
            }
        }

        OnFuryChanged?.Invoke(CurrentFury);
        OnFuryModeChanged?.Invoke(false);
        GameEvents.RaiseFuryChanged(0f, maxFury);
        GameEvents.RaiseFuryStateToggled(false);
    }

    // ── Shop Upgrade API ──────────────────────────────────────────────────────
    public void UpgradeBaseDamage(float amount)
    {
        _permanentBonusDamage += amount;
        _baseDamageSnapshot += amount;
        RefreshWeaponStats();
        Debug.Log($"[PlayerCombat] Damage upgraded (+{amount}) → base {_baseDamageSnapshot}");
    }

    public void UpgradeFireRate(float reductionSeconds)
    {
        _permanentFireRateReduction += reductionSeconds;
        _baseFireRateSnapshot = Mathf.Max(0.05f, _baseFireRateSnapshot - reductionSeconds);
        RefreshWeaponStats();
        Debug.Log($"[PlayerCombat] Fire rate upgraded (-{reductionSeconds}s) → {_baseFireRateSnapshot:F2}s");
    }

    public void ApplyMinigunBuff(float durationSeconds)
    {
        StartCoroutine(MinigunBuffRoutine(durationSeconds));
    }

    private System.Collections.IEnumerator MinigunBuffRoutine(float duration)
    {
        if (ActiveWeapon == null) yield break;

        float originalFireRate = _baseFireRateSnapshot;
        int originalMag = ActiveWeapon.maxAmmo;
        
        float minigunFireRate = 0.05f;
        _baseFireRateSnapshot = minigunFireRate;
        ActiveWeapon.maxAmmo = 999;
        ActiveWeapon.RefillAmmo();
        RefreshWeaponStats();

        yield return new WaitForSeconds(duration);

        _baseFireRateSnapshot = originalFireRate;
        ActiveWeapon.maxAmmo = originalMag;
        ActiveWeapon.RefillAmmo();
        RefreshWeaponStats();
        
        Debug.Log("[PlayerCombat] Minigun buff ended. Restoring stats and magazine.");
    }

    private void RefreshWeaponStats()
    {
        if (ActiveWeapon == null) return;

        if (_penaltyActive)
            ApplyPenaltyToWeapon();
        else if (IsFuryActive)
            ApplyFuryToWeapon();
        else
        {
            ActiveWeapon.baseDamage = _baseDamageSnapshot;
            ActiveWeapon.fireRate   = _baseFireRateSnapshot;
        }
    }

    public void RefillAmmo()
    {
        ActiveWeapon?.RefillAmmo();
    }

    // ── Event Propagation ─────────────────────────────────────────────────────
    private void PropagateAmmoChanged(int cur, int max)
    {
        OnAmmoChanged?.Invoke(cur, max);
        GameEvents.RaiseAmmoChanged(cur, max);
    }

    private void PropagateReloadStart()
    {
        OnReloadStart?.Invoke();
        GameEvents.RaiseReloadStateChanged(true);
    }

    private void PropagateReloadEnd()
    {
        OnReloadEnd?.Invoke();
        GameEvents.RaiseReloadStateChanged(false);
    }

    private void PropagateFired() => OnFired?.Invoke();

    private void ApplyFuryToWeapon()
    {
        if (ActiveWeapon == null) return;

        float sourceD = _penaltyActive
            ? _baseDamageSnapshot   * penaltyDamageMultiplier
            : _baseDamageSnapshot;

        float sourceR = _penaltyActive
            ? _baseFireRateSnapshot * penaltyFireRateMultiplier
            : _baseFireRateSnapshot;

        ActiveWeapon.baseDamage = sourceD * furyDamageMultiplier;
        ActiveWeapon.fireRate   = sourceR / furyFireRateDivisor;
    }

    private void HandleRealityCollapsed() => enabled = false;

    public void ResetCombatState()
    {
        enabled = true;
        IsFuryActive = false;
        CurrentFury = 0f;
        _penaltyActive = false;
        _furyEndTime = 0f;

        if (ActiveWeapon != null)
        {
            ActiveWeapon.baseDamage = _baseDamageSnapshot > 0 ? _baseDamageSnapshot : ActiveWeapon.baseDamage;
            ActiveWeapon.fireRate = _baseFireRateSnapshot > 0 ? _baseFireRateSnapshot : ActiveWeapon.fireRate;
            ActiveWeapon.RefillAmmo();
            GameEvents.RaiseActiveWeaponChanged(ActiveWeapon.weaponName);
        }

        OnFuryChanged?.Invoke(0f);
        OnFuryModeChanged?.Invoke(false);
        GameEvents.RaiseFuryChanged(0f, maxFury);
        GameEvents.RaiseFuryStateToggled(false);
        GameEvents.RaiseReloadStateChanged(false);
    }
}
