// ═══════════════════════════════════════════════════════════════════════════
// EnemyHealth.cs  — Synchronized Resurrection Edition
// Attach : Enemy prefab root (same GO as NavMeshAgent + EnemyAI).
//
// KEY CHANGES:
//   [1] Revive(Vector3 position, float multiplier) — the Warp Protocol.
//       Correct sequence: disable agent → move transform → Warp() → re-enable.
//       This flushes Unity's internal AABB cache and the stale path, preventing
//       the wall-clipping bug where the agent pathfinds from the old death spot.
//
//   [2] Cleanup() — called by Die() before pool return.
//       Stops the agent's path, clears the instance OnHealthChanged event to
//       prevent stale UI subscriptions from a previous pool cycle from firing
//       on a newly revived enemy.
//
//   [3] Removed redundant gameObject.SetActive(false) after ReturnToPool().
//       PooledObject.ReturnToPool() already calls SetActive(false) via
//       ObjectPooler.Return(). Double-calling SetActive is harmless but invokes
//       OnDisable twice on all sibling components, which matters for NavMeshAgent.
//
//   [4] OnHealthChanged fraction now correctly uses _scaledMax, not maxHealth,
//       so the HP bar reflects the wave-scaled value, not the base inspector value.
//
//   [5] Start() self-revive removed — pool-recycled enemies are revived by
//       WaveManager.SpawnOne(), not by Unity's Start() which only fires once
//       per Instantiate, never on SetActive(true) for pooled objects.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using UnityEngine;
using UnityEngine.AI;

namespace CatKeeper
{
    [DisallowMultipleComponent]
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [SerializeField] private float          maxHealth         = 30f;
        [SerializeField] private ParticleSystem  dissolveVFXPrefab;
        [SerializeField] private int            fragmentDropCount = 1;

        // ── Static Event: WaveManager / UIManager / AudioManager subscribe once ──
        public static event Action<GameObject> OnEnemyDied;
        public static event Action<Vector3>    OnEnemyDamaged;
        public static event Action<Vector3, float, bool> OnDamageDealt;

        // ── Instance Event: drives world-space HP bar & hit feedback ─────────
        // Cleared in Cleanup() to prevent stale subscribers from a previous
        // pool cycle from receiving callbacks on this newly revived instance.
        public event Action<float> OnHealthChanged;
        public event Action<float, bool> OnDamageImpact;

        // ── Runtime State ─────────────────────────────────────────────────────
        private float _currentHealth;
        private float _scaledMax;       // maxHealth × statMultiplier for this cycle
        private bool  _isDead;

        // ── Cached Components (resolved once in Awake, never in Update) ───────
        private NavMeshAgent            _agent;
        private EnemyAI                 _enemyAI;
        private PooledObject            _poolTag;
        private BossSingularityColossus _boss;
        private CatKeeper.Animation.CharacterAnimationBridge _animBridge;

        private static readonly Collider[] _critExplosionBuffer = new Collider[16];

        // ── Public ────────────────────────────────────────────────────────────
        public bool  IsAlive           => !_isDead && _currentHealth > 0f;
        public bool  IsDead            => _isDead;
        public float HealthFraction    => _scaledMax > 0f ? _currentHealth / _scaledMax : 0f;
        public int   FragmentDropCount => fragmentDropCount;

        // ── Unity ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            // TryGetComponent avoids allocation and is safe on all Unity versions
            TryGetComponent(out _agent);
            TryGetComponent(out _enemyAI);
            TryGetComponent(out _poolTag);
            TryGetComponent(out _boss);
            TryGetComponent(out _animBridge);
            if (_animBridge == null) _animBridge = GetComponentInChildren<CatKeeper.Animation.CharacterAnimationBridge>();
        }

        // NOTE: Start() intentionally removed.
        // Fresh prefab instances that are not pooled can call Revive() manually.
        // Pool-recycled instances are always revived by WaveManager.SpawnOne().

        // ── Pool API ──────────────────────────────────────────────────────────

        /// <summary>
        /// THE WARP PROTOCOL — the single correct sequence for resurrecting a
        /// pooled NavMeshAgent-driven enemy at a new world position.
        ///
        /// Order matters critically:
        ///   1. _isDead = false  FIRST — prevents TakeDamage no-ops if a stray
        ///      bullet hits during the same frame as spawn.
        ///   2. agent.enabled = false — disconnects the agent from the NavMesh
        ///      surface, flushing its internal AABB (axis-aligned bounding box)
        ///      and current path. Without this, Warp() has no effect on the cached
        ///      path from the previous pool cycle.
        ///   3. transform.position = position — moves the GameObject in world space.
        ///   4. agent.Warp(position) — re-registers the agent at the new surface
        ///      point, recalculates the NavMesh node, and clears the path buffer.
        ///   5. agent.enabled = true — re-attaches the agent. EnemyAI.OnEnable
        ///      fires after this and can immediately call SetDestination() safely.
        ///   6. Health reset AFTER warp — ensures OnHealthChanged fires with a valid
        ///      fraction (1.0) only after the full resurrection is complete.
        /// </summary>
        public void Revive(Vector3 position, float statMultiplier = 1f)
        {
            // Step 1 — reset death flag before anything else
            _isDead   = false;
            _scaledMax = maxHealth * statMultiplier;

            // Step 2-4 — Warp Protocol
            if (_agent != null)
            {
                _agent.enabled = false;             // flush AABB + path cache
                transform.position = position;      // reposition in world space
                _agent.Warp(position);              // re-register on NavMesh surface
                _agent.enabled = true;              // re-attach; isOnNavMesh is now valid
            }
            else
            {
                // No agent (e.g. a static trap enemy) — just reposition
                transform.position = position;
            }

            // Step 5 — restore health and broadcast to UI
            _currentHealth = _scaledMax;
            OnHealthChanged?.Invoke(1f);
        }

        // ── IDamageable ───────────────────────────────────────────────────────
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _scaledMax;
        public float HealthPercent => HealthFraction;
        public bool CanBeDamaged => IsAlive;
        
        public DamageResult TakeDamage(DamageInfo info)
        {
            float amount = info.GetFinalDamage();
            var result = new DamageResult
            {
                DamageType = info.Type,
                WasCritical = info.IsCritical,
                DamageDealt = 0f
            };
            
            if (_isDead) return result;

            // Forward directly to Colossus Boss controller if attached
            if (_boss != null)
            {
                _boss.ApplyDamage(amount);
                OnHealthChanged?.Invoke(HealthFraction);
                OnDamageImpact?.Invoke(amount, info.IsCritical);
                OnEnemyDamaged?.Invoke(transform.position);
                OnDamageDealt?.Invoke(transform.position + Vector3.up * 2.2f, amount, info.IsCritical);
                result.DamageDealt = amount;
                return result;
            }

            float previousHealth = _currentHealth;
            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            result.DamageDealt = previousHealth - _currentHealth;

            // Fraction uses _scaledMax (wave-scaled), not maxHealth (inspector base)
            OnHealthChanged?.Invoke(HealthFraction);
            OnDamageImpact?.Invoke(amount, info.IsCritical);
            OnEnemyDamaged?.Invoke(transform.position);
            OnDamageDealt?.Invoke(transform.position + Vector3.up * 1.6f, amount, info.IsCritical);
            _animBridge?.TriggerDamage();

            if (_currentHealth <= 0f)
            {
                result.WasKilled = true;
                if (info.IsCritical && QuantumSurgeManager.HasCriticalExplosion)
                {
                    TriggerCriticalDetonation(transform.position);
                }
                Die();
            }
            return result;
        }

        private void TriggerCriticalDetonation(Vector3 origin)
        {
            int count = Physics.OverlapSphereNonAlloc(origin, 4.0f, _critExplosionBuffer, ~0, QueryTriggerInteraction.Ignore);
            float explosionDmg = _scaledMax * 0.75f;
            for (int i = 0; i < count; i++)
            {
                Collider col = _critExplosionBuffer[i];
                if (col == null || col.transform.root == transform.root) continue;
                var target = col.GetComponentInParent<EnemyHealth>();
                if (target != null && target != this && target.IsAlive)
                {
                    target.TakeDamage(new DamageInfo(explosionDmg, DamageType.Lightning));
                }
            }
            CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
        }

        public void Kill()
        {
            ForceDie();
        }

        /// <summary>
        /// Allows external boss controllers to trigger standard death events and pool/cleanup.
        /// </summary>
        public void ForceDie()
        {
            Die();
        }

        // ── Death ─────────────────────────────────────────────────────────────
        private void Die()
        {
            if (_isDead) return;
            _isDead = true;

            _animBridge?.TriggerDeath();

            // 1. Halt AI and nav before any events — prevents EnemyAI.Update from
            //    issuing SetDestination on a dying agent in the same frame
            Cleanup();

            // 2. Inform EnemyAI to drop the cat before we broadcast globally
            _enemyAI?.ForceDropCat();

            // 3. Detached VFX — must NOT be a child of the pooled GO or it gets
            //    disabled with the parent before the particles finish
                        if (dissolveVFXPrefab != null)
            {
                const string POOL_KEY_DISSOLVE = "VFX_Dissolve";
                GameObject vfxGo = null;
                if (CatKeeperPoolManager.Instance != null)
                {
                    if (!CatKeeperPoolManager.Instance.HasPool(POOL_KEY_DISSOLVE))
                    {
                        CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_DISSOLVE, dissolveVFXPrefab.gameObject, 20, 50);
                    }
                    vfxGo = CatKeeperPoolManager.Instance.Get(POOL_KEY_DISSOLVE, transform.position, Quaternion.identity);
                }

                if (vfxGo != null)
                {
                    if (!vfxGo.TryGetComponent(out PooledAutoReturn autoReturn))
                    {
                        autoReturn = vfxGo.AddComponent<PooledAutoReturn>();
                        autoReturn.PoolKey = POOL_KEY_DISSOLVE;
                        var ps = vfxGo.GetComponent<ParticleSystem>();
                        autoReturn.Lifetime = ps != null ? ps.main.duration + ps.main.startLifetime.constantMax : 1.5f;
                    }
                }
                else
                {
                    ParticleSystem vfx = Instantiate(dissolveVFXPrefab, transform.position, Quaternion.identity);
                    vfx.Play();
                    Destroy(vfx.gameObject, vfx.main.duration + vfx.main.startLifetime.constantMax);
                }
            }

            // 4. Broadcast BEFORE returning to pool — all subscribers receive a
            //    valid (still live) GameObject reference
            OnEnemyDied?.Invoke(gameObject);
            CatKeeper.CatSystem.Instance?.NotifyEnemyKilled(transform.position);

            // 5. Check if dying in vacuum microgravity
            if (_enemyAI != null && _enemyAI.IsInMicroGravity)
            {
                _enemyAI.TriggerVacuumDriftDeath(() =>
                {
                    if (_poolTag != null)
                        _poolTag.ReturnToPool();
                    else
                        Destroy(gameObject, 0.05f);
                });
                return;
            }

            // 6. Return to pool standard sequence
            if (_poolTag != null)
                _poolTag.ReturnToPool();
            else
                Destroy(gameObject, 0.05f);    // graceful cleanup for non-pooled
        }

        // ── Cleanup ───────────────────────────────────────────────────────────

        /// <summary>
        /// Stops navigation and clears the instance event subscriber list.
        /// Called by Die() and may also be called externally by EnemyAI on
        /// state transitions that require an immediate path halt.
        ///
        /// Clearing OnHealthChanged prevents stale UI handlers from a previous
        /// pool cycle (e.g. a now-destroyed HP bar Text component) from receiving
        /// callbacks when this same enemy instance is revived in a future wave.
        /// </summary>
        public void Cleanup()
        {
            // Stop NavMesh navigation cleanly
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                _agent.ResetPath();

            // Clear instance event — prevents memory leaks across pool cycles.
            // Static OnEnemyDied is intentionally NOT cleared here; WaveManager
            // subscribes once at OnEnable and manages its own lifecycle.
            OnHealthChanged = null;
            OnDamageImpact = null;
        }
    }
}
