using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// QuantumArcBeam — High-tech electric discharge weapon.
    /// Hits a primary target and instantly chains electrical arcs to up to 2 nearby enemies.
    /// Fast tactical discharge with high crowd control capability.
    /// Zero-GC allocation during firing.
    /// </summary>
    [DisallowMultipleComponent]
    public class QuantumArcBeam : WeaponBase
    {
        [Header("Arc Chaining")]
        [SerializeField] private int maxChains = 2;
        [SerializeField] private float chainRadius = 8.5f;
        [SerializeField] private float chainDamageRatio = 0.65f;
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("Visual Feedback")]
        [SerializeField] private Color arcColor = new Color(0.75f, 0.25f, 1f, 1f); // Electric Violet / Neon Magenta
        [SerializeField] private float tracerDuration = 0.14f;
        [SerializeField] private int tracerPoolSize = 12;
        [SerializeField] private ParticleSystem muzzleFlashPrefab;
        [SerializeField] private GameObject impactVfxPrefab;

        [Header("Audio")]
        [SerializeField] private AudioClip fireArcClip;

        private readonly List<PlasmaTracerEffect> _tracerPool = new List<PlasmaTracerEffect>(16);
        private int _nextTracerIndex;
        private ParticleSystem _localMuzzleFlash;

        private static readonly RaycastHit[] _raycastHits = new RaycastHit[16];
        private static readonly Collider[] _chainBuffer = new Collider[32];
        private static readonly IDamageable[] _chainedTargets = new IDamageable[8];

        protected override void Awake()
        {
            weaponName = "Quantum Arc Beam";
            baseDamage = 30f;
            fireRate = 0.28f;
            maxAmmo = 24;
            reloadTime = 1.9f;
            range = 35f;

            base.Awake();
            InitializeTracerPool();
        }

        private void InitializeTracerPool()
        {
            _tracerPool.Clear();
            GameObject poolRoot = new GameObject("_ArcTracerPool");
            poolRoot.transform.SetParent(transform, false);

            for (int i = 0; i < tracerPoolSize; i++)
            {
                GameObject tracerGO = new GameObject($"QuantumArc_{i}", typeof(LineRenderer), typeof(PlasmaTracerEffect));
                tracerGO.transform.SetParent(poolRoot.transform, false);
                var tracer = tracerGO.GetComponent<PlasmaTracerEffect>();
                _tracerPool.Add(tracer);
            }
        }

        protected override void ExecuteFire(Transform firePoint, Vector3 direction, IDamageable primaryTarget)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = transform.forward;
                direction.y = 0f;
            }
            direction.Normalize();

            Vector3 origin = firePoint.position;
            Vector3 targetPoint = origin + direction * range;

            SpawnMuzzleFlash(firePoint);
            PlayArcSound(origin);
            CameraFeedbackController.Instance?.Shake(0.09f, 0.08f);

            IDamageable hitTarget = null;
            Vector3 hitPoint = targetPoint;

            int hitCount = Physics.RaycastNonAlloc(origin, direction, _raycastHits, range, hitMask, QueryTriggerInteraction.Ignore);
            if (hitCount > 0)
            {
                float closestDist = float.MaxValue;
                int closestIdx = -1;

                for (int i = 0; i < hitCount; i++)
                {
                    if (_raycastHits[i].collider.transform.root == transform.root) continue;
                    if (_raycastHits[i].distance < closestDist)
                    {
                        closestDist = _raycastHits[i].distance;
                        closestIdx = i;
                    }
                }

                if (closestIdx >= 0)
                {
                    RaycastHit hit = _raycastHits[closestIdx];
                    hitPoint = hit.point;
                    hitTarget = hit.collider.GetComponentInParent<IDamageable>();
                    SpawnImpactEffect(hitPoint, hit.normal);
                }
            }

            // Draw primary electric tracer
            ShowArcTracer(origin, hitPoint);

            // Apply damage to primary target and chain
            if (hitTarget != null)
            {
                hitTarget.TakeDamage(new DamageInfo(baseDamage));
                ChainArcs(hitPoint, hitTarget);
            }
        }

        private void ChainArcs(Vector3 originPos, IDamageable primaryTarget)
        {
            int chainedCount = 0;
            _chainedTargets[chainedCount++] = primaryTarget;

            Vector3 currentOrigin = originPos;
            float currentDamage = baseDamage * chainDamageRatio;

            int totalChains = Mathf.Min(_chainedTargets.Length - 1, maxChains + QuantumSurgeManager.BonusLaserRicochets);
            for (int chain = 0; chain < totalChains; chain++)
            {
                int count = Physics.OverlapSphereNonAlloc(currentOrigin, chainRadius, _chainBuffer, hitMask, QueryTriggerInteraction.Ignore);
                IDamageable nextTarget = null;
                Vector3 nextPos = Vector3.zero;
                float bestSqrDist = float.MaxValue;

                for (int i = 0; i < count; i++)
                {
                    Collider col = _chainBuffer[i];
                    if (col.transform.root == transform.root) continue;

                    IDamageable candidate = col.GetComponentInParent<IDamageable>();
                    if (candidate == null) continue;

                    // Check if already chained in this shot
                    bool alreadyChained = false;
                    for (int c = 0; c < chainedCount; c++)
                    {
                        if (_chainedTargets[c] == candidate)
                        {
                            alreadyChained = true;
                            break;
                        }
                    }

                    if (alreadyChained) continue;

                    Vector3 candPos = col.bounds.center;
                    float sqrDist = (candPos - currentOrigin).sqrMagnitude;
                    if (sqrDist < bestSqrDist)
                    {
                        bestSqrDist = sqrDist;
                        nextTarget = candidate;
                        nextPos = candPos;
                    }
                }

                if (nextTarget == null) break;

                // Hit chained target
                _chainedTargets[chainedCount++] = nextTarget;
                nextTarget.TakeDamage(new DamageInfo(currentDamage));
                ShowArcTracer(currentOrigin, nextPos);
                SpawnImpactEffect(nextPos, Vector3.up);
                AudioManager.Instance?.PlayArcChain(nextPos);

                currentOrigin = nextPos;
                currentDamage *= chainDamageRatio;
            }
        }

        private void ShowArcTracer(Vector3 start, Vector3 end)
        {
            if (_tracerPool.Count > 0)
            {
                var tracer = _tracerPool[_nextTracerIndex];
                _nextTracerIndex = (_nextTracerIndex + 1) % _tracerPool.Count;
                if (tracer != null)
                {
                    tracer.Shoot(start, end, arcColor, tracerDuration);
                }
            }

            if (CatKeeper.VFX.CombatVFXManager.Instance != null)
            {
                CatKeeper.VFX.CombatVFXManager.Instance.SpawnQuantumArcBeam(start, end, arcColor);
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
                // Procedural electric burst spark
                GameObject muzzleGO = new GameObject("ProceduralArcMuzzle", typeof(WallRicochetSparks));
                var sparks = muzzleGO.GetComponent<WallRicochetSparks>();
                sparks.PlayRicochet(point.position, point.forward, point.forward);
                Destroy(muzzleGO, 0.35f);
            }
        }

                private const string POOL_KEY_IMPACT = "ImpactVFX_QuantumArc";

        private void SpawnImpactEffect(Vector3 pos, Vector3 normal)
        {
            Quaternion rot = normal != Vector3.zero ? Quaternion.LookRotation(normal) : Quaternion.identity;

            if (impactVfxPrefab != null)
            {
                GameObject vfx = null;
                if (CatKeeperPoolManager.Instance != null)
                {
                    if (!CatKeeperPoolManager.Instance.HasPool(POOL_KEY_IMPACT))
                    {
                        CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_IMPACT, impactVfxPrefab, 24, 48);
                    }
                    vfx = CatKeeperPoolManager.Instance.Get(POOL_KEY_IMPACT, pos, rot);
                }

                if (vfx != null)
                {
                    if (!vfx.TryGetComponent(out PooledAutoReturn autoReturn))
                    {
                        autoReturn = vfx.AddComponent<PooledAutoReturn>();
                        autoReturn.PoolKey = POOL_KEY_IMPACT;
                        autoReturn.Lifetime = 0.6f;
                    }
                }
                else
                {
                    vfx = Instantiate(impactVfxPrefab, pos, rot);
                    Destroy(vfx, 0.6f);
                }
            }
            else
            {
                GameObject hitGO = null;
                const string POOL_KEY_FALLBACK_SPARKS = "WallRicochetSparks_Fallback";
                if (CatKeeperPoolManager.Instance != null && CatKeeperPoolManager.Instance.HasPool(POOL_KEY_FALLBACK_SPARKS))
                {
                    hitGO = CatKeeperPoolManager.Instance.Get(POOL_KEY_FALLBACK_SPARKS, pos, rot);
                }
                else
                {
                    hitGO = new GameObject("ProceduralArcHit", typeof(WallRicochetSparks), typeof(PooledAutoReturn));
                    hitGO.GetComponent<PooledAutoReturn>().PoolKey = POOL_KEY_FALLBACK_SPARKS;
                    hitGO.GetComponent<PooledAutoReturn>().Lifetime = 0.45f;
                    if (CatKeeperPoolManager.Instance != null)
                    {
                        CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_FALLBACK_SPARKS, hitGO, 16, 32);
                        Destroy(hitGO);
                        hitGO = CatKeeperPoolManager.Instance.Get(POOL_KEY_FALLBACK_SPARKS, pos, rot);
                    }
                    else
                    {
                        Destroy(hitGO, 0.45f);
                    }
                }

                if (hitGO != null && hitGO.TryGetComponent(out WallRicochetSparks sparks))
                {
                    sparks.PlayRicochet(pos, normal, Vector3.up);
                }
            }
        }

        private void PlayArcSound(Vector3 origin)
        {
            if (AudioManager.Instance == null) return;

            if (fireArcClip != null)
            {
                AudioManager.Instance.PlaySFX(fireArcClip, origin, 0.90f, 0.96f, 1.08f);
            }
            else
            {
                AudioManager.Instance.PlayArcFire(origin);
            }
        }
    }
}
