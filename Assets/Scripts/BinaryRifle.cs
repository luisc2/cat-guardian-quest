using System.Collections;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// BinaryRifle — rapid hitscan weapon.
    /// Fires a single raycast per shot, dealing instant damage to IDamageable targets.
    /// Features a glowing laser tracer beam for immediate visual feedback in Game View.
    /// Mobile-optimized: zero heap allocation per shot (reusable LineRenderer and WaitForSeconds).
    /// Quantum Cat Synergy: Holding the cat infuses shots with Stasis Slow and Quantum Wall Ricochets!
    /// </summary>
    [DisallowMultipleComponent]
    public class BinaryRifle : WeaponBase
    {
        [Header("BinaryRifle Settings")]
        [SerializeField] private LayerMask hitMask = ~0;
        [SerializeField] private ParticleSystem muzzleFlashPrefab;

        [Header("Impact VFX")]
        [SerializeField] private GameObject enemyImpactPrefab;
        [SerializeField] private GameObject wallImpactPrefab;

        [Header("Visual Tracer")]
        [SerializeField] private LineRenderer tracerRenderer;
        [SerializeField] private float tracerDuration = 0.12f;
        [SerializeField] private Color tracerColor = new Color(0.15f, 0.95f, 1f, 1f);
        [SerializeField] private Color quantumTracerColor = new Color(0.2f, 1f, 0.7f, 1f);
        [SerializeField] private float tracerWidth = 0.12f;
        [SerializeField] private int tracerPoolSize = 8;

        [Header("Quantum Ricochet Settings")]
        [SerializeField] private float ricochetRadius = 10f;
        [SerializeField] private float ricochetDamageMultiplier = 0.75f;

        private ParticleSystem _localMuzzleFlash;
        private readonly System.Collections.Generic.List<PlasmaTracerEffect> _tracerPool = new System.Collections.Generic.List<PlasmaTracerEffect>();
        private int _nextTracerIndex = 0;

        private static readonly RaycastHit[] _raycastHits = new RaycastHit[16];
        private static readonly Collider[] _ricochetOverlapBuffer = new Collider[16];

        protected override void Awake()
        {
            base.Awake();
            InitializeTracerPool();
        }

        private void InitializeTracerPool()
        {
            _tracerPool.Clear();
            GameObject poolRoot = new GameObject("_TracerPool");
            poolRoot.transform.SetParent(transform, false);

            for (int i = 0; i < tracerPoolSize; i++)
            {
                GameObject tracerGO = new GameObject($"PlasmaTracer_{i}", typeof(LineRenderer), typeof(PlasmaTracerEffect));
                tracerGO.transform.SetParent(poolRoot.transform, false);
                var lr = tracerGO.GetComponent<LineRenderer>();
                if (lr != null)
                {
                    lr.startWidth = tracerWidth;
                    lr.endWidth = tracerWidth;
                }
                var tracer = tracerGO.GetComponent<PlasmaTracerEffect>();
                _tracerPool.Add(tracer);
            }

            if (tracerRenderer != null)
            {
                tracerRenderer.startWidth = tracerWidth;
                tracerRenderer.endWidth = tracerWidth;
            }
        }

        protected override void ExecuteFire(Transform firePoint, Vector3 direction, IDamageable _)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f) direction.Normalize();
            Vector3 origin = firePoint.position;
            Vector3 targetPoint = origin + direction * range;

            SpawnMuzzleFlash(firePoint);

            bool isHoldingCat = CatSystem.Instance != null && CatSystem.Instance.State == CatSystem.CatState.Held;
            float finalDamage = HasOverchargedMagazine ? (baseDamage * overchargeDamageBonus) : baseDamage;

            int closestIdx = -1;
            int hitCount = Physics.SphereCastNonAlloc(origin, 0.45f, direction, _raycastHits, range, hitMask, QueryTriggerInteraction.Ignore);
            if (hitCount > 0)
            {
                float closestDist = float.MaxValue;

                for (int i = 0; i < hitCount; i++)
                {
                    if (_raycastHits[i].collider.transform.IsChildOf(transform)) continue;

                    if (_raycastHits[i].distance < closestDist)
                    {
                        closestDist = _raycastHits[i].distance;
                        closestIdx = i;
                    }
                }

                if (closestIdx >= 0)
                {
                    RaycastHit hit = _raycastHits[closestIdx];
                    targetPoint = hit.point;
                    targetPoint.y = origin.y;
                    EnemyAI enemyAI = hit.collider.GetComponentInParent<EnemyAI>();

                    if (enemyAI != null && enemyAI.TryDodgeShot(origin))
                    {
                        // Enemy performed micro-teleport dodge!
                        SpawnImpactEffect(wallImpactPrefab, hit.point, hit.normal, direction);
                    }
                    else
                    {
                        IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                        if (target != null)
                        {
                            target.TakeDamage(new DamageInfo(finalDamage));

                            if (enemyAI != null && isHoldingCat)
                            {
                                enemyAI.ApplySlow(0.65f, 1.5f);
                            }

                            SpawnImpactEffect(enemyImpactPrefab, hit.point, hit.normal, direction);
                        }
                        else
                        {
                            SpawnImpactEffect(wallImpactPrefab, hit.point, hit.normal, direction);

                            // Quantum Cat Ricochet from walls when carrying the cat!
                            if (isHoldingCat)
                            {
                                TriggerQuantumWallRicochet(hit.point, hit.normal, finalDamage * ricochetDamageMultiplier);
                            }
                        }
                    }
                }
            }

            Color currentTracerColor = isHoldingCat ? quantumTracerColor : tracerColor;
            ShowTracer(origin, targetPoint, currentTracerColor);

            if (CatKeeper.VFX.CombatVFXManager.Instance != null)
            {
                bool hitTarget = closestIdx >= 0 && _raycastHits[closestIdx].collider.GetComponentInParent<IDamageable>() != null;
                Vector3 hitNorm = closestIdx >= 0 ? _raycastHits[closestIdx].normal : -direction;
                CatKeeper.VFX.CombatVFXManager.Instance.SpawnBinaryRifleShot(origin, targetPoint, hitNorm, hitTarget);
            }
        }

        private void TriggerQuantumWallRicochet(Vector3 hitPoint, Vector3 normal, float damage)
        {
            int count = Physics.OverlapSphereNonAlloc(hitPoint, ricochetRadius, _ricochetOverlapBuffer, hitMask, QueryTriggerInteraction.Ignore);
            if (count <= 0) return;

            float closestDist = float.MaxValue;
            IDamageable bestTarget = null;
            EnemyAI bestEnemyAI = null;
            Vector3 bestTargetPos = Vector3.zero;

            for (int i = 0; i < count; i++)
            {
                Collider col = _ricochetOverlapBuffer[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;

                var dmg = col.GetComponentInParent<IDamageable>();
                if (dmg == null) continue;

                var enemyAI = col.GetComponentInParent<EnemyAI>();
                Vector3 enemyPos = col.transform.position;
                float dsq = (enemyPos - hitPoint).sqrMagnitude;

                if (dsq < closestDist)
                {
                    closestDist = dsq;
                    bestTarget = dmg;
                    bestEnemyAI = enemyAI;
                    bestTargetPos = enemyPos;
                }
            }

            System.Array.Clear(_ricochetOverlapBuffer, 0, count);

            if (bestTarget != null)
            {
                // Trace ricochet beam from wall to target
                ShowTracer(hitPoint, bestTargetPos, quantumTracerColor);
                bestTarget.TakeDamage(new DamageInfo(damage));

                if (bestEnemyAI != null)
                {
                    bestEnemyAI.ApplySlow(0.65f, 1.5f);
                }

                SpawnImpactEffect(enemyImpactPrefab, bestTargetPos, Vector3.up, (bestTargetPos - hitPoint).normalized);
                CatKeeper.Core.MobileHaptics.TriggerLightImpact();
            }
        }

        private void ShowTracer(Vector3 start, Vector3 end, Color color)
        {
            if (_tracerPool.Count > 0)
            {
                var tracer = _tracerPool[_nextTracerIndex];
                _nextTracerIndex = (_nextTracerIndex + 1) % _tracerPool.Count;
                if (tracer != null)
                {
                    tracer.Shoot(start, end, color, tracerDuration);
                    return;
                }
            }

            if (tracerRenderer != null)
            {
                tracerRenderer.enabled = true;
                tracerRenderer.startColor = color;
                tracerRenderer.endColor = color;
                tracerRenderer.SetPosition(0, start);
                tracerRenderer.SetPosition(1, end);
            }
        }

        private void SpawnMuzzleFlash(Transform point)
        {
            if (muzzleFlashPrefab == null || point == null)
            {
                return;
            }

            if (_localMuzzleFlash == null)
            {
                _localMuzzleFlash = Instantiate(muzzleFlashPrefab, point.position, point.rotation, point);
            }

            _localMuzzleFlash.transform.position = point.position;
            _localMuzzleFlash.transform.rotation = point.rotation;
            _localMuzzleFlash.Play();
        }

        private const string POOL_KEY_IMPACT = "BinaryRifle_Impact";

        private void SpawnImpactEffect(GameObject prefab, Vector3 pos, Vector3 normal, Vector3 incomingDir)
        {
            Vector3 reflectDir = incomingDir - 2f * Vector3.Dot(incomingDir, normal) * normal;
            if (reflectDir.sqrMagnitude < 0.01f) reflectDir = normal;
            reflectDir.Normalize();

            Quaternion rot = Quaternion.LookRotation(reflectDir);
            GameObject vfx = null;

            if (prefab != null)
            {
                if (CatKeeperPoolManager.Instance != null)
                {
                    if (!CatKeeperPoolManager.Instance.HasPool(POOL_KEY_IMPACT))
                    {
                        CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_IMPACT, prefab, 16, 32);
                    }
                    vfx = CatKeeperPoolManager.Instance.Get(POOL_KEY_IMPACT, pos, rot);
                }

                if (vfx != null)
                {
                    var wallSparks = vfx.GetComponent<WallRicochetSparks>();
                    if (wallSparks == null && vfx.name.Contains("Wall"))
                    {
                        wallSparks = vfx.AddComponent<WallRicochetSparks>();
                    }
                    if (wallSparks != null)
                    {
                        wallSparks.PlayRicochet(pos, normal, incomingDir);
                    }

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
                    var wallSparks = vfx.GetComponent<WallRicochetSparks>();
                    if (wallSparks == null && vfx.name.Contains("Wall"))
                    {
                        wallSparks = vfx.AddComponent<WallRicochetSparks>();
                    }
                    if (wallSparks != null)
                    {
                        wallSparks.PlayRicochet(pos, normal, incomingDir);
                    }
                    Destroy(vfx, 0.8f);
                }
            }
            else
            {
                if (CatKeeperPoolManager.Instance != null && CatKeeperPoolManager.Instance.HasPool("WallRicochetSparks_Fallback"))
                {
                    vfx = CatKeeperPoolManager.Instance.Get("WallRicochetSparks_Fallback", pos, rot);
                }
                else
                {
                    GameObject tempFallback = new GameObject("ProceduralRicochet", typeof(WallRicochetSparks), typeof(PooledAutoReturn));
                    tempFallback.GetComponent<PooledAutoReturn>().PoolKey = "WallRicochetSparks_Fallback";
                    tempFallback.GetComponent<PooledAutoReturn>().Lifetime = 0.8f;
                    if (CatKeeperPoolManager.Instance != null)
                    {
                        CatKeeperPoolManager.Instance.RegisterPool("WallRicochetSparks_Fallback", tempFallback, 12, 24);
                        Destroy(tempFallback);
                        vfx = CatKeeperPoolManager.Instance.Get("WallRicochetSparks_Fallback", pos, rot);
                    }
                    else
                    {
                        vfx = tempFallback;
                        Destroy(vfx, 0.8f);
                    }
                }

                if (vfx != null && vfx.TryGetComponent(out WallRicochetSparks ricochet))
                {
                    ricochet.PlayRicochet(pos, normal, incomingDir);
                }
            }
        }
    }
}
