using System.Collections;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// PlasmaOrbProjectile — Heavy dark-plasma orb fired by the Singularity Colossus.
    /// Moves at moderate speed allowing dodge reactions, deals area damage on impact,
    /// and triggers wall ricochet sparks on environment collision.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public class PlasmaOrbProjectile : MonoBehaviour, IPoolable
    {
        [Header("Projectile Settings")]
        [SerializeField] private float speed = 9.5f;
        [SerializeField] private float damage = 25f;
        [SerializeField] private float lifeTime = 4.5f;
        [SerializeField] private float explosionRadius = 2.2f;

        [Header("Visuals")]
        [SerializeField] private Color orbColor = new Color(0.85f, 0.15f, 1f, 1f); // Dark Violet / Magenta

        private SphereCollider _collider;
        private Rigidbody _rb;
        private TrailRenderer _trail;
        private Light _light;
        private Vector3 _velocity;
        private bool _hasDetonated;
        private float _elapsedLifetime;

        private void Awake()
        {
            _collider = GetComponent<SphereCollider>();
            _collider.isTrigger = true;
            _collider.radius = 0.45f;

            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.useGravity = false;

            EnsureVisuals();
        }

        private void EnsureVisuals()
        {
            // Emissive sphere mesh
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();

            GameObject tempSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            mf.sharedMesh = tempSphere.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempSphere);

            transform.localScale = Vector3.one * 0.7f;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.color = orbColor;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", orbColor * 4.0f);
                mr.material = mat;
            }

            // Trail
            _trail = GetComponent<TrailRenderer>();
            if (_trail == null) _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.time = 0.28f;
            _trail.startWidth = 0.5f;
            _trail.endWidth = 0.05f;
            _trail.startColor = orbColor;
            _trail.endColor = new Color(orbColor.r * 0.5f, orbColor.g * 0.2f, orbColor.b, 0f);
            if (shader != null)
            {
                Material trailMat = new Material(shader);
                trailMat.color = orbColor;
                trailMat.EnableKeyword("_EMISSION");
                trailMat.SetColor("_EmissionColor", orbColor * 3.0f);
                _trail.material = trailMat;
            }

            // Glow light
            _light = GetComponentInChildren<Light>();
            if (_light == null)
            {
                GameObject lightGO = new GameObject("OrbLight");
                lightGO.transform.SetParent(transform, false);
                _light = lightGO.AddComponent<Light>();
                _light.type = LightType.Point;
                _light.color = orbColor;
                _light.intensity = 3.5f;
                _light.range = 4.5f;
                _light.shadows = LightShadows.None;
            }
        }

        public void Launch(Vector3 origin, Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f) direction.Normalize();

            transform.position = origin;
            transform.rotation = Quaternion.LookRotation(direction);
            _velocity = direction * speed;
            _hasDetonated = false;
            _elapsedLifetime = 0f;
        }

        public void OnSpawn()
        {
            _hasDetonated = false;
            _elapsedLifetime = 0f;
            if (_trail != null) _trail.Clear();
        }

        public void OnDespawn()
        {
            _velocity = Vector3.zero;
            _hasDetonated = true;
        }

        private void Update()
        {
            if (_hasDetonated) return;

            _elapsedLifetime += Time.deltaTime;
            if (_elapsedLifetime >= lifeTime)
            {
                RecycleSelf();
                return;
            }

            transform.position += _velocity * Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_hasDetonated) return;

            // Ignore boss or enemies
            if (other.CompareTag("Enemy") || other.GetComponentInParent<EnemyAI>() != null)
            {
                return;
            }

            Detonate(other);
        }

        private static readonly Collider[] _detonationHits = new Collider[16];

        private void Detonate(Collider hitCollider)
        {
            if (_hasDetonated) return;
            _hasDetonated = true;

            Vector3 impactPos = transform.position;

            // Damage player if in blast radius (Zero-GC OverlapSphereNonAlloc)
            int hitCount = Physics.OverlapSphereNonAlloc(impactPos, explosionRadius, _detonationHits);
            for (int i = 0; i < hitCount; i++)
            {
                if (_detonationHits[i] != null && _detonationHits[i].CompareTag("Player"))
                {
                    CatSystem.RequestCameraShake(0.55f);
                    CatSystem cat = CatSystem.Instance;
                    if (cat != null)
                    {
                        cat.TakeStabilityDamage(damage);
                    }
                    break;
                }
            }

            RecycleSelf();
        }

        private void RecycleSelf()
        {
            _hasDetonated = true;
            if (CatKeeperPoolManager.Instance != null)
            {
                CatKeeperPoolManager.Return(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
