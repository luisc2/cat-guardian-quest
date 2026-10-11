// ═══════════════════════════════════════════════════════════════════════════
// LaserProjectile.cs  — Weapon System & Quantum Synergy Edition
// Attach  : Laser projectile prefab root.
//           Requires a Collider (isTrigger = true).
//           Requires a Rigidbody (Is Kinematic = false, Use Gravity = false)
//           for velocity-based movement.
//
// FEATURES:
//   • Launch(float damage, Vector3 velocity, bool isQuantumInfused, int ricochets)
//   • Quantum synergy: Wall ricochet reflection and Stasis slow on enemy hit.
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;

namespace CatKeeper
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class LaserProjectile : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [Header("Layer Filtering")]
        [Tooltip("Hits on these layers are ignored (Player, Projectile, etc.)")]
        [SerializeField] private LayerMask ignoreLayers;

        [Header("Lifetime")]
        [Tooltip("Auto-return to pool after this many seconds if no collision occurs.")]
        [SerializeField] private float maxLifetime = 5f;

        [Header("Impact VFX")]
        [SerializeField] private GameObject enemyImpactPrefab;
        [SerializeField] private GameObject wallImpactPrefab;

        // ── Cached Components ─────────────────────────────────────────────────
        private Rigidbody    _rb;
        private PooledObject _poolTag;

        // ── Runtime State ─────────────────────────────────────────────────────
        private float _damage;
        private bool  _hasHit;
        private bool  _isQuantumInfused;
        private int   _ricochetsRemaining;

        // ── Unity ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            TryGetComponent(out _rb);
            TryGetComponent(out _poolTag);

            if (_rb != null)
            {
                _rb.useGravity  = false;
                _rb.isKinematic = false;
            }
        }

        private void OnEnable()
        {
            _hasHit = false;
            _isQuantumInfused = false;
            _ricochetsRemaining = 0;

            if (_rb != null)
                _rb.linearVelocity = Vector3.zero;

            if (maxLifetime > 0f)
                Invoke(nameof(ReturnOrDestroy), maxLifetime);
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(ReturnOrDestroy));

            if (_rb != null)
                _rb.linearVelocity = Vector3.zero;
        }

        // ── Public Setup API ──────────────────────────────────────────────────
        public void Launch(float damage, Vector3 velocity, bool isQuantumInfused = false, int maxRicochets = 1)
        {
            _damage = damage;
            _hasHit = false;
            _isQuantumInfused = isQuantumInfused;
            _ricochetsRemaining = isQuantumInfused ? maxRicochets : 0;

            if (_rb != null)
                _rb.linearVelocity = velocity;
        }

        public void Setup(float damageValue) => _damage = damageValue;

        // ── Collision ─────────────────────────────────────────────────────────
        private void OnTriggerEnter(Collider other)
        {
            if (_hasHit) return;

            if ((ignoreLayers.value & (1 << other.gameObject.layer)) != 0)
                return;

            if (other.isTrigger)
                return;

            IDamageable target = null;
            if (!other.TryGetComponent(out target))
                target = other.GetComponentInParent<IDamageable>();

            if (target != null)
            {
                _hasHit = true;
                SpawnImpact(enemyImpactPrefab, transform.position, -transform.forward);
                target.TakeDamage(new DamageInfo(_damage));

                if (_isQuantumInfused)
                {
                    var enemyAI = other.GetComponentInParent<EnemyAI>();
                    if (enemyAI != null)
                    {
                        enemyAI.ApplySlow(0.65f, 1.5f);
                    }
                }

                ReturnOrDestroy();
            }
            else
            {
                // Solid geometry without health
                if (_isQuantumInfused && _ricochetsRemaining > 0 && _rb != null)
                {
                    _ricochetsRemaining--;
                    SpawnImpact(wallImpactPrefab, transform.position, -transform.forward);

                    // Compute reflection vector
                    Vector3 incomingVel = _rb.linearVelocity;
                    Vector3 normal = -transform.forward;
                    if (Physics.Raycast(transform.position - incomingVel.normalized * 0.5f, incomingVel.normalized, out RaycastHit wallHit, 1.5f))
                    {
                        normal = wallHit.normal;
                    }

                    Vector3 reflectVel = Vector3.Reflect(incomingVel, normal);
                    reflectVel.y = 0f;
                    if (reflectVel.sqrMagnitude > 0.01f)
                    {
                        reflectVel = reflectVel.normalized * incomingVel.magnitude;
                        _rb.linearVelocity = reflectVel;
                        transform.rotation = Quaternion.LookRotation(reflectVel);
                        return; // Bounce and keep traveling!
                    }
                }

                _hasHit = true;
                SpawnImpact(wallImpactPrefab, transform.position, -transform.forward);
                ReturnOrDestroy();
            }
        }

                private const string POOL_KEY_IMPACT = "ImpactVFX_Laser";

        private void SpawnImpact(GameObject prefab, Vector3 pos, Vector3 normal)
        {
            if (prefab == null) return;
            Quaternion rot = normal != Vector3.zero ? Quaternion.LookRotation(normal) : Quaternion.identity;

            GameObject vfx = null;
            if (CatKeeperPoolManager.Instance != null)
            {
                if (!CatKeeperPoolManager.Instance.HasPool(POOL_KEY_IMPACT))
                {
                    CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_IMPACT, prefab, 30, 60);
                }
                vfx = CatKeeperPoolManager.Instance.Get(POOL_KEY_IMPACT, pos, rot);
            }

            if (vfx != null)
            {
                if (!vfx.TryGetComponent(out PooledAutoReturn autoReturn))
                {
                    autoReturn = vfx.AddComponent<PooledAutoReturn>();
                    autoReturn.PoolKey = POOL_KEY_IMPACT;
                    autoReturn.Lifetime = 0.8f;
                }
            }
            else
            {
                vfx = Instantiate(prefab, pos, rot);
                Destroy(vfx, 0.8f);
            }
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────
        private void ReturnOrDestroy()
        {
            if (_poolTag != null)
                _poolTag.ReturnToPool();
            else
                Destroy(gameObject);
        }
    }
}
