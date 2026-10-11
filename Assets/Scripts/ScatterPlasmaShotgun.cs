using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// ScatterPlasmaShotgun — Heavy close-quarters plasma weapon.
    /// Fires 6 high-density plasma pellets in a horizontal spread cone,
    /// delivering massive burst damage and strong physical knockback to enemies.
    /// Optimized for mobile: zero GC per trigger pull, pooled tracers.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScatterPlasmaShotgun : WeaponBase
    {
        [Header("Shotgun Spread & Blast")]
        [SerializeField] private int pelletCount = 6;
        [SerializeField] private float coneSpreadAngle = 20f;
        [SerializeField] private float knockbackForce = 6.0f;
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("Visual Feedback")]
        [SerializeField] private Color pelletColor = new Color(1f, 0.45f, 0.1f, 1f); // Fiery Plasma Orange
        [SerializeField] private float tracerDuration = 0.10f;
        [SerializeField] private int tracerPoolSize = 12;
        [SerializeField] private ParticleSystem muzzleFlashPrefab;
        [SerializeField] private GameObject wallImpactPrefab;
        [SerializeField] private GameObject enemyImpactPrefab;

        [Header("Audio")]
        [SerializeField] private AudioClip fireShotgunClip;

        private readonly List<PlasmaTracerEffect> _tracerPool = new List<PlasmaTracerEffect>(16);
        private int _nextTracerIndex;
        private ParticleSystem _localMuzzleFlash;
        private static readonly RaycastHit[] _pelletHits = new RaycastHit[16];

        protected override void Awake()
        {
            weaponName = "Scatter Shotgun";
            baseDamage = 54f;
            fireRate = 0.65f;
            maxAmmo = 12;
            reloadTime = 2.0f;
            range = 22f;

            base.Awake();
            InitializeTracerPool();
        }

        private void InitializeTracerPool()
        {
            _tracerPool.Clear();
            GameObject poolRoot = new GameObject("_ShotgunTracerPool");
            poolRoot.transform.SetParent(transform, false);

            for (int i = 0; i < tracerPoolSize; i++)
            {
                GameObject tracerGO = new GameObject($"ShotgunPellet_{i}", typeof(LineRenderer), typeof(PlasmaTracerEffect));
                tracerGO.transform.SetParent(poolRoot.transform, false);
                var tracer = tracerGO.GetComponent<PlasmaTracerEffect>();
                _tracerPool.Add(tracer);
            }
        }

        protected override void ExecuteFire(Transform firePoint, Vector3 direction, IDamageable _)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = transform.forward;
                direction.y = 0f;
            }
            direction.Normalize();

            Vector3 origin = firePoint.position;
            float damagePerPellet = baseDamage / pelletCount;

            SpawnMuzzleFlash(firePoint);
            PlayShotgunSound(origin);
            CameraFeedbackController.Instance?.Shake(0.18f, 0.12f);

            // Compute symmetric horizontal angular spread
            float stepAngle = pelletCount > 1 ? coneSpreadAngle / (pelletCount - 1) : 0f;
            float startAngle = pelletCount > 1 ? -coneSpreadAngle * 0.5f : 0f;

            for (int i = 0; i < pelletCount; i++)
            {
                float angle = startAngle + stepAngle * i;
                // Add slight subtle vertical micro-jitter without heap allocation
                float microJitterY = UnityEngine.Random.Range(-1.5f, 1.5f);
                Quaternion rot = Quaternion.AngleAxis(angle, Vector3.up) * Quaternion.AngleAxis(microJitterY, firePoint.right);
                Vector3 pelletDir = rot * direction;
                Vector3 targetPoint = origin + pelletDir * range;

                int closestIdx = -1;
                int hitCount = Physics.RaycastNonAlloc(origin, pelletDir, _pelletHits, range, hitMask, QueryTriggerInteraction.Ignore);
                if (hitCount > 0)
                {
                    float closestDist = float.MaxValue;

                    for (int h = 0; h < hitCount; h++)
                    {
                        if (_pelletHits[h].collider.transform.root == transform.root) continue;
                        if (_pelletHits[h].distance < closestDist)
                        {
                            closestDist = _pelletHits[h].distance;
                            closestIdx = h;
                        }
                    }

                    if (closestIdx >= 0)
                    {
                        RaycastHit hit = _pelletHits[closestIdx];
                        targetPoint = hit.point;

                        IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                        if (target != null)
                        {
                            target.TakeDamage(new DamageInfo(damagePerPellet));
                            SpawnImpactEffect(enemyImpactPrefab, hit.point, hit.normal, pelletDir);

                            // Apply tactical physical knockback
                            ApplyKnockback(hit.collider, pelletDir);
                        }
                        else
                        {
                            SpawnImpactEffect(wallImpactPrefab, hit.point, hit.normal, pelletDir);
                        }
                    }
                }

                ShowPelletTracer(origin, targetPoint);

                if (CatKeeper.VFX.CombatVFXManager.Instance != null)
                {
                    bool isWall = closestIdx >= 0 && _pelletHits[closestIdx].collider.GetComponentInParent<IDamageable>() == null;
                    Vector3 norm = closestIdx >= 0 ? _pelletHits[closestIdx].normal : -pelletDir;
                    CatKeeper.VFX.CombatVFXManager.Instance.SpawnPlasmaPelletTracer(origin, targetPoint, norm, isWall);
                }
            }
        }

        private void ApplyKnockback(Collider col, Vector3 dir)
        {
            dir.y = 0f;
            dir.Normalize();

            // 1. Direct EnemyAI NavMesh knockback
            EnemyAI enemyAI = col.GetComponentInParent<EnemyAI>();
            if (enemyAI != null)
            {
                enemyAI.ApplyKnockback(dir, knockbackForce);
                return;
            }

            // 2. Rigidbody physics knockback
            Rigidbody rb = col.GetComponentInParent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.AddForce(dir * knockbackForce, ForceMode.Impulse);
                return;
            }

            // 3. CharacterController knockback
            CharacterController cc = col.GetComponentInParent<CharacterController>();
            if (cc != null)
            {
                cc.Move(dir * (knockbackForce * 0.2f));
            }
        }

        private void ShowPelletTracer(Vector3 start, Vector3 end)
        {
            if (_tracerPool.Count == 0) return;

            var tracer = _tracerPool[_nextTracerIndex];
            _nextTracerIndex = (_nextTracerIndex + 1) % _tracerPool.Count;
            if (tracer != null)
            {
                tracer.Shoot(start, end, pelletColor, tracerDuration);
            }
        }

        private void SpawnMuzzleFlash(Transform point)
        {
            if (point == null) return;

            if (muzzleFlashPrefab != null)
            {
                if (_localMuzzleFlash == null)
                {
                    _localMuzzleFlash = Instantiate(muzzleFlashPrefab, point.position, point.rotation, point);
                }

                _localMuzzleFlash.transform.position = point.position;
                _localMuzzleFlash.transform.rotation = point.rotation;
                _localMuzzleFlash.Play();
            }
            else
            {
                // Procedural fiery burst if prefab unassigned
                GameObject muzzleGO = new GameObject("ProceduralShotgunMuzzle", typeof(WallRicochetSparks));
                var sparks = muzzleGO.GetComponent<WallRicochetSparks>();
                sparks.PlayRicochet(point.position, point.forward, point.forward);
                Destroy(muzzleGO, 0.4f);
            }
        }

                private const string POOL_KEY_IMPACT = "ImpactVFX_Shotgun";

        private void SpawnImpactEffect(GameObject prefab, Vector3 pos, Vector3 normal, Vector3 incomingDir)
        {
            if (prefab == null)
            {
                GameObject fallback = new GameObject("ProceduralShotgunSparks", typeof(WallRicochetSparks));
                var ricochet = fallback.GetComponent<WallRicochetSparks>();
                ricochet.PlayRicochet(pos, normal, incomingDir);
                Destroy(fallback, 0.8f);
                return;
            }

            Vector3 reflectDir = incomingDir - 2f * Vector3.Dot(incomingDir, normal) * normal;
            if (reflectDir.sqrMagnitude < 0.01f) reflectDir = normal;
            reflectDir.Normalize();

            Quaternion rot = Quaternion.LookRotation(reflectDir);
            GameObject vfx = null;
            if (CatKeeperPoolManager.Instance != null)
            {
                if (!CatKeeperPoolManager.Instance.HasPool(POOL_KEY_IMPACT))
                {
                    CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_IMPACT, prefab, 24, 48);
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

        private void PlayShotgunSound(Vector3 origin)
        {
            if (AudioManager.Instance == null) return;

            if (fireShotgunClip != null)
            {
                AudioManager.Instance.PlaySFX(fireShotgunClip, origin, 0.95f, 0.92f, 1.05f);
            }
            else
            {
                AudioManager.Instance.PlayShotgunFire(origin);
            }
        }
    }
}
