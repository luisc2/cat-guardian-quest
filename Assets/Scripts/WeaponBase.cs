// ═══════════════════════════════════════════════════════════════════════════
// WeaponBase.cs  +  BinaryRifle, MeshScatterer, ExceptionLauncher,
//                   CorruptedBow, SingularityBeam
//
// Architecture:
//   WeaponBase   — abstract MonoBehaviour. Handles ammo, reload, fire-rate
//                  gating, and the Active Quick-Reload timing sweet spot.
//   Concrete weapons — override ExecuteFire() with their unique logic.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace CatKeeper
{
    // =========================================================================
    //  WEAPON BASE
    // =========================================================================
    public abstract class WeaponBase : MonoBehaviour
    {
        // ── Inspector — shared across all weapons ─────────────────────────────
        [Header("Identity")]
        public string weaponName = "Binary Rifle";
        public Sprite weaponIcon;

        [Header("Weapon Stats")]
        public float baseDamage = 20f;
        public float fireRate   = 0.20f;    // seconds between shots
        public int   maxAmmo    = 30;
        public float reloadTime = 1.8f;

        [Header("Range")]
        public float range = 60f;

        [Header("Active Quick-Reload (Gears / Gungeon Style)")]
        [Tooltip("Normalized start of the sweet spot window (0.38 = 38% into reload).")]
        public float activeReloadWindowStart = 0.38f;
        [Tooltip("Normalized end of the sweet spot window (0.65 = 65% into reload).")]
        public float activeReloadWindowEnd = 0.65f;
        [Tooltip("Bonus damage multiplier applied on overcharged magazine after perfect reload.")]
        public float overchargeDamageBonus = 1.25f;
        [Tooltip("Jam penalty in seconds added if player taps outside sweet spot.")]
        public float jamPenaltyDuration = 0.40f;

        // ── Runtime state ─────────────────────────────────────────────────────
        public int  CurrentAmmo  { get; protected set; }
        public bool IsReloading  { get; private set; }
        public bool HasOverchargedMagazine { get; private set; }

        // ── Events (PlayerCombat re-broadcasts to UIManager & AudioManager) ──
        public event Action<int, int>  OnAmmoChanged;   // (current, max)
        public event Action            OnReloadStart;
        public event Action            OnReloadEnd;
        public event Action            OnFired;

        // Active Reload Static Events
        public static event Action<float, float, float> OnReloadProgressUpdated; // (progress01, windowStart, windowEnd)
        public static event Action<bool> OnActiveReloadResolved;                 // (isSuccess)
        public static event Action OnActiveReloadSuccess;
        public static event Action OnActiveReloadFailed;

        // ── Internal fire-rate gate & reload state ────────────────────────────
        private float _nextFireTime;
        private float _reloadStartTime;
        private float _effectiveReloadDuration;
        private bool  _activeReloadAttempted;

        // ── Visual Socket Binding ─────────────────────────────────────────────
        [Header("3D Visual Socket")]
        [SerializeField] private GameObject weaponVisual;
        public GameObject WeaponVisual
        {
            get => weaponVisual;
            set => weaponVisual = value;
        }

        // ── Unity ─────────────────────────────────────────────────────────────
        protected virtual void Awake() => CurrentAmmo = maxAmmo;

        protected virtual void OnEnable()
        {
            if (weaponVisual != null) weaponVisual.SetActive(true);
        }

        protected virtual void OnDisable()
        {
            if (weaponVisual != null) weaponVisual.SetActive(false);
        }

        // ── Public API called by PlayerCombat ─────────────────────────────────

        /// <summary>
        /// Attempt to fire. Respects fire-rate, ammo, and reload state.
        /// Returns true if a shot was actually fired.
        /// </summary>
        public bool Fire(Transform firePoint, Vector3 direction, IDamageable primaryTarget)
        {
            bool isOvercharge = PlayerBuffManager.Instance != null && PlayerBuffManager.Instance.IsOverchargeActive;

            if (IsReloading || Time.time < _nextFireTime || (!isOvercharge && CurrentAmmo <= 0))
                return false;

            float effectiveFireRate = isOvercharge ? (fireRate * 0.75f) : fireRate;
            _nextFireTime = Time.time + effectiveFireRate;

            if (!isOvercharge)
            {
                CurrentAmmo--;
                OnAmmoChanged?.Invoke(CurrentAmmo, maxAmmo);
                if (CurrentAmmo <= 0)
                {
                    HasOverchargedMagazine = false;
                }
            }
            else if (CurrentAmmo < maxAmmo)
            {
                CurrentAmmo = maxAmmo;
                OnAmmoChanged?.Invoke(CurrentAmmo, maxAmmo);
            }

            OnFired?.Invoke();

            ExecuteFire(firePoint, direction, primaryTarget);

            if (!isOvercharge && CurrentAmmo <= 0)
                StartCoroutine(ReloadCoroutine());

            return true;
        }

        /// <summary>
        /// Instantly restores ammo to maximum and cancels any ongoing reload.
        /// </summary>
        public void RefillAmmo()
        {
            StopAllCoroutines();
            IsReloading = false;
            HasOverchargedMagazine = false;
            CurrentAmmo = maxAmmo;
            OnAmmoChanged?.Invoke(CurrentAmmo, maxAmmo);
            OnReloadEnd?.Invoke();
        }

        /// <summary>
        /// Manual reload called by PlayerCombat or mobile reload button.
        /// If already reloading, attempts an Active Quick-Reload.
        /// </summary>
        public void RequestReload()
        {
            if (IsReloading)
            {
                TryTriggerActiveReload();
                return;
            }

            if (CurrentAmmo < maxAmmo)
            {
                StartCoroutine(ReloadCoroutine());
            }
        }

        private void GetEffectiveActiveReloadWindow(out float windowStart, out float windowEnd)
        {
            float bonus = QuantumSurgeManager.ActiveReloadZoneBonus;
            if (bonus > 0.001f)
            {
                float halfWidth = ((activeReloadWindowEnd - activeReloadWindowStart) * (1f + bonus)) * 0.5f;
                float center = (activeReloadWindowStart + activeReloadWindowEnd) * 0.5f;
                windowStart = Mathf.Clamp01(center - halfWidth);
                windowEnd = Mathf.Clamp01(center + halfWidth);
            }
            else
            {
                windowStart = activeReloadWindowStart;
                windowEnd = activeReloadWindowEnd;
            }
        }

        private void TryTriggerActiveReload()
        {
            if (!IsReloading || _activeReloadAttempted) return;
            _activeReloadAttempted = true;

            float progress = _effectiveReloadDuration > 0.001f 
                ? Mathf.Clamp01((Time.time - _reloadStartTime) / _effectiveReloadDuration) 
                : 0f;

            GetEffectiveActiveReloadWindow(out float winStart, out float winEnd);

            if (progress >= winStart && progress <= winEnd)
            {
                // ── Perfect Quick Reload! ──
                StopAllCoroutines();
                IsReloading = false;
                CurrentAmmo = maxAmmo;
                HasOverchargedMagazine = true;

                OnAmmoChanged?.Invoke(CurrentAmmo, maxAmmo);
                OnReloadEnd?.Invoke();

                OnActiveReloadSuccess?.Invoke();
                OnActiveReloadResolved?.Invoke(true);
                CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
                Debug.Log("<color=cyan>[WeaponBase] PERFECT QUICK RELOAD! +25% Overcharged Magazine damage active!</color>");
            }
            else
            {
                // ── Jammed / Missed Reload ──
                _effectiveReloadDuration += jamPenaltyDuration;
                OnActiveReloadFailed?.Invoke();
                OnActiveReloadResolved?.Invoke(false);
                CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();
                Debug.LogWarning("<color=red>[WeaponBase] RELOAD JAMMED! Penalty delay added.</color>");
            }
        }

        private IEnumerator ReloadCoroutine()
        {
            IsReloading = true;
            _activeReloadAttempted = false;
            _reloadStartTime = Time.time;

            float effectiveReload = reloadTime;
            if (CatSystem.Instance != null && CatSystem.Instance.IsHeld && CatSystem.Instance.CurrentArchetype != null)
            {
                effectiveReload *= CatSystem.Instance.CurrentArchetype.ReloadTimeMultiplier;
            }
            _effectiveReloadDuration = effectiveReload;

            OnReloadStart?.Invoke();

            GetEffectiveActiveReloadWindow(out float winStart, out float winEnd);

            while (Time.time < _reloadStartTime + _effectiveReloadDuration)
            {
                float progress = Mathf.Clamp01((Time.time - _reloadStartTime) / _effectiveReloadDuration);
                OnReloadProgressUpdated?.Invoke(progress, winStart, winEnd);
                yield return null;
            }

            CurrentAmmo = maxAmmo;
            IsReloading = false;
            HasOverchargedMagazine = false;

            OnAmmoChanged?.Invoke(CurrentAmmo, maxAmmo);
            OnReloadEnd?.Invoke();
        }

        /// <summary>Concrete weapons implement their unique shot logic here.</summary>
        protected abstract void ExecuteFire(Transform firePoint, Vector3 direction, IDamageable primaryTarget);

        // ── Shared utility raycast helper ─────────────────────────────────────
        protected static bool Raycast(Vector3 origin, Vector3 dir, float maxRange,
                                      out RaycastHit hit, LayerMask mask)
            => Physics.Raycast(origin, dir, out hit, maxRange, mask, QueryTriggerInteraction.Ignore);
    }


    // (BinaryRifle is declared in its own file: BinaryRifle.cs)


    // =========================================================================
    //  2. MESH SCATTERER — shotgun (cone of raycasts)
    // =========================================================================
    public class MeshScatterer : WeaponBase
    {
        [Header("MeshScatterer")]
        [SerializeField] private int      pelletCount  = 8;
        [SerializeField] private float    coneAngle    = 12f;     // half-angle in degrees
        [SerializeField] private LayerMask hitMask     = ~0;

        protected override void ExecuteFire(Transform firePoint, Vector3 direction, IDamageable _)
        {
            float damagePerPellet = baseDamage / pelletCount;
            if (HasOverchargedMagazine) damagePerPellet *= overchargeDamageBonus;

            for (int i = 0; i < pelletCount; i++)
            {
                // Random direction within cone using spherical cap sampling
                Vector3 spread = Quaternion.AngleAxis(UnityEngine.Random.Range(-coneAngle, coneAngle),
                                     firePoint.right)
                               * Quaternion.AngleAxis(UnityEngine.Random.Range(-coneAngle, coneAngle),
                                     firePoint.up)
                               * direction;

                if (Raycast(firePoint.position, spread, range, out RaycastHit hit, hitMask))
                {
                    hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(new DamageInfo(damagePerPellet));
                }
            }
        }
    }


    // =========================================================================
    //  3. EXCEPTION LAUNCHER — physical grenade, AoE on impact
    // =========================================================================
    public class ExceptionLauncher : WeaponBase
    {
        [Header("ExceptionLauncher")]
        [SerializeField] private Rigidbody grenadePrefab;
        [SerializeField] private float     launchForce  = 18f;
        [SerializeField] private float     explosionRadius = 6f;
        [SerializeField] private LayerMask blastMask    = ~0;

        private IObjectPool<Rigidbody> _pool;

        protected override void Awake()
        {
            base.Awake();
            if (grenadePrefab != null)
            {
                _pool = new ObjectPool<Rigidbody>(
                    createFunc: CreateGrenade,
                    actionOnGet: OnGetGrenade,
                    actionOnRelease: OnReleaseGrenade,
                    actionOnDestroy: OnDestroyGrenade,
                    collectionCheck: false,
                    defaultCapacity: 10,
                    maxSize: 30
                );
            }
        }

        private Rigidbody CreateGrenade()
        {
            Rigidbody rb = Instantiate(grenadePrefab);
            var payload = rb.gameObject.GetComponent<GrenadePayload>()
                       ?? rb.gameObject.AddComponent<GrenadePayload>();
            payload.SetPool(_pool);
            return rb;
        }

        private static void OnGetGrenade(Rigidbody rb)
        {
            rb.gameObject.SetActive(true);
        }

        private static void OnReleaseGrenade(Rigidbody rb)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            rb.angularVelocity = Vector3.zero;
            rb.gameObject.SetActive(false);
        }

        private static void OnDestroyGrenade(Rigidbody rb)
        {
            if (rb != null && rb.gameObject != null)
            {
                Destroy(rb.gameObject);
            }
        }

        protected override void ExecuteFire(Transform firePoint, Vector3 direction, IDamageable _)
        {
            if (grenadePrefab == null)
            {
                Debug.LogError("[ExceptionLauncher] grenadePrefab not assigned.");
                return;
            }

            if (_pool == null)
            {
                Debug.LogError("[ExceptionLauncher] Grenade pool is not initialized.");
                return;
            }

            Rigidbody rb = _pool.Get();
            rb.transform.SetPositionAndRotation(firePoint.position, firePoint.rotation);
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(direction * launchForce, ForceMode.VelocityChange);

            var payload = rb.gameObject.GetComponent<GrenadePayload>()
                       ?? rb.gameObject.AddComponent<GrenadePayload>();

            float dmg = HasOverchargedMagazine ? (baseDamage * overchargeDamageBonus) : baseDamage;
            payload.Init(dmg, explosionRadius, blastMask, _pool);
        }
    }

    /// <summary>
    /// Add to the grenade prefab. Explodes on physics contact.
    /// Pooled via UnityEngine.Pool.IObjectPool to eliminate GC spikes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GrenadePayload : MonoBehaviour
    {
        private float                  _damage;
        private float                  _radius;
        private LayerMask              _mask;
        private bool                   _exploded;
        private IObjectPool<Rigidbody> _pool;
        private Rigidbody              _rb;

        // Reuse result buffer to avoid allocation per explosion
        private static readonly Collider[] _overlapBuffer = new Collider[32];

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void SetPool(IObjectPool<Rigidbody> pool) => _pool = pool;

        public void Init(float damage, float radius, LayerMask mask, IObjectPool<Rigidbody> pool = null)
        {
            _damage   = damage;
            _radius   = radius;
            _mask     = mask;
            _exploded = false;
            if (pool != null) _pool = pool;
        }

        private void OnCollisionEnter(Collision _)
        {
            if (_exploded) return;
            _exploded = true;
            Explode();
        }

        private void Explode()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, _radius,
                                                      _overlapBuffer, _mask,
                                                      QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var dmg = _overlapBuffer[i].GetComponentInParent<IDamageable>();
                dmg?.TakeDamage(new DamageInfo(_damage));
            }

            Debug.DrawRay(transform.position, Vector3.up * 2f, Color.red, 0.5f);

            if (_pool != null && _rb != null)
            {
                _pool.Release(_rb);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }


    // =========================================================================
    //  4. CORRUPTED BOW — chain-lightning (direct hit → up to 3 nearest)
    // =========================================================================
    public class CorruptedBow : WeaponBase
    {
        [Header("CorruptedBow")]
        [SerializeField] private int       maxChains      = 3;
        [SerializeField] private float     chainRadius    = 10f;
        [SerializeField] private float     chainFalloff   = 0.6f;   // damage × factor each chain
        [SerializeField] private LayerMask chainMask      = ~0;

        // Static buffer — reused every fire call, no GC
        private static readonly Collider[] _chainBuffer = new Collider[24];

        protected override void ExecuteFire(Transform firePoint, Vector3 direction, IDamageable primaryTarget)
        {
            if (primaryTarget == null) return;

            Component firstComp = primaryTarget as Component;
            if (firstComp == null) return;

            float currentBaseDamage = HasOverchargedMagazine ? (baseDamage * overchargeDamageBonus) : baseDamage;

            // ── Hit primary target ────────────────────────────────────────────
            primaryTarget.TakeDamage(new DamageInfo(currentBaseDamage));

            // Use a HashSet to prevent re-hitting already chained targets
            var hit = new HashSet<IDamageable> { primaryTarget };

            Transform  current     = firstComp.transform;
            float      chainDamage = currentBaseDamage * chainFalloff;

            for (int chain = 0; chain < maxChains; chain++)
            {
                IDamageable next = FindNearest(current.position, hit, chainMask);
                if (next == null) break;

                next.TakeDamage(new DamageInfo(chainDamage));
                hit.Add(next);

                current     = ((Component)next).transform;
                chainDamage *= chainFalloff;

                Debug.DrawLine(current.position,
                               ((Component)next).transform.position,
                               Color.cyan, 0.3f);
            }
        }

        private IDamageable FindNearest(Vector3 origin, HashSet<IDamageable> exclude, LayerMask mask)
        {
            int count = Physics.OverlapSphereNonAlloc(origin, chainRadius, _chainBuffer, mask,
                                                      QueryTriggerInteraction.Ignore);

            IDamageable best    = null;
            float       bestDst = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var candidate = _chainBuffer[i].GetComponentInParent<IDamageable>();
                if (candidate == null || exclude.Contains(candidate)) continue;

                float dst = Vector3.SqrMagnitude(((Component)candidate).transform.position - origin);
                if (dst < bestDst) { bestDst = dst; best = candidate; }
            }

            return best;
        }
    }


    // =========================================================================
    //  5. SINGULARITY BEAM — continuous laser, damage ramps on sustained focus
    // =========================================================================
    public class SingularityBeam : WeaponBase
    {
        [Header("SingularityBeam")]
        [SerializeField] private float     tickInterval       = 0.5f;   // damage tick rate
        [SerializeField] private float     focusMultiplier    = 1.2f;   // ×1.2 per sustained tick
        [SerializeField] private int       maxFocusStacks     = 8;      // cap the multiplier
        [SerializeField] private LayerMask beamMask           = ~0;

        // Focus state
        private IDamageable _lastTarget;
        private int         _focusStacks;
        private float       _nextTickTime;

        // Holding state set externally (PlayerCombat feeds this)
        public bool BeamActive { get; set; }

        private void Update()
        {
            if (!BeamActive)
            {
                ResetFocus();
                return;
            }

            if (Time.time < _nextTickTime) return;

            // Re-raycast from camera every tick — beam follows aim
            Camera cam = Camera.main;
            if (cam == null) return;

            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

            if (!Physics.Raycast(ray, out RaycastHit hit, range, beamMask, QueryTriggerInteraction.Ignore))
            {
                ResetFocus();
                return;
            }

            var target = hit.collider.GetComponentInParent<IDamageable>();
            if (target == null) { ResetFocus(); return; }

            // Maintain or reset focus stacks based on whether target is the same
            if (target == _lastTarget)
                _focusStacks = Mathf.Min(_focusStacks + 1, maxFocusStacks);
            else
            {
                _focusStacks = 0;
                _lastTarget  = target;
            }

            float currentBaseDamage = HasOverchargedMagazine ? (baseDamage * overchargeDamageBonus) : baseDamage;
            float tickDamage = currentBaseDamage * Mathf.Pow(focusMultiplier, _focusStacks);
            target.TakeDamage(new DamageInfo(tickDamage));

            _nextTickTime = Time.time + tickInterval;

            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.magenta, tickInterval);
        }

        private void ResetFocus() { _focusStacks = 0; _lastTarget = null; }

        // SingularityBeam manages its own loop — ExecuteFire is unused
        protected override void ExecuteFire(Transform fp, Vector3 dir, IDamageable t)
        {
            // BeamActive is toggled by PlayerCombat on button press/release
            BeamActive = !BeamActive;
        }
    }
}
