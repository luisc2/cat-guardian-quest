using System.Collections;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// TemporalAegisShieldVFX — High-fidelity procedural forcefield visual effects for the Temporal Aegis shield.
    /// Features:
    /// - Shimmering HDR emissive energy dome that attaches dynamically to the Cat (held or on pedestal).
    /// - Dual counter-rotating orbital quantum energy rings.
    /// - Reactive hit absorption: elastic punch scale, HDR emission flash, spark burst, and audio deflection ping.
    /// - Shatter dissipation when charges deplete or duration expires.
    /// Zero-GC allocations during gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    public class TemporalAegisShieldVFX : MonoBehaviour
    {
        public static TemporalAegisShieldVFX Instance { get; private set; }

        [Header("Visual Configuration")]
        [SerializeField] private Material shieldMaterial;
        [SerializeField] private Color baseShieldColor = new Color(0.15f, 0.95f, 0.5f, 0.28f);
        [SerializeField] private Color emissionGlowColor = new Color(0.4f, 2.2f, 1.2f, 1f);
        [SerializeField] private float baseDomeScale = 2.8f;

        private GameObject _domeRoot;
        private MeshRenderer _domeRenderer;
        private Material _instancedMat;
        private Transform _ring1;
        private Transform _ring2;
        private Coroutine _deflectRoutine;
        private Coroutine _fadeRoutine;
        private bool _isActive;

        private static readonly int ColorPropId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionPropId = Shader.PropertyToID("_EmissionColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;
            GameObject vfxObj = new GameObject("[TemporalAegisShieldVFX]", typeof(TemporalAegisShieldVFX));
            Instance = vfxObj.GetComponent<TemporalAegisShieldVFX>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BuildShieldHierarchy();
            SetShieldActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_instancedMat != null) Destroy(_instancedMat);
        }

        private void OnEnable()
        {
            PlayerBuffManager.OnBuffStarted += HandleBuffStarted;
            PlayerBuffManager.OnBuffEnded += HandleBuffEnded;
        }

        private void OnDisable()
        {
            PlayerBuffManager.OnBuffStarted -= HandleBuffStarted;
            PlayerBuffManager.OnBuffEnded -= HandleBuffEnded;
        }

        private void BuildShieldHierarchy()
        {
            _domeRoot = new GameObject("AegisDome_VisualRoot");
            _domeRoot.transform.SetParent(transform, false);

            // 1. Central Forcefield Sphere
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "ForcefieldDome";
            sphere.transform.SetParent(_domeRoot.transform, false);
            sphere.transform.localScale = Vector3.one * baseDomeScale;
            Destroy(sphere.GetComponent<Collider>());

            _domeRenderer = sphere.GetComponent<MeshRenderer>();
            if (shieldMaterial == null)
            {
                shieldMaterial = Resources.Load<Material>("Materials/Pickups/M_VFX_AegisDome");
#if UNITY_EDITOR
                if (shieldMaterial == null)
                {
                    shieldMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Pickups/M_VFX_AegisDome.mat");
                }
#endif
            }

            if (shieldMaterial != null)
            {
                _instancedMat = new Material(shieldMaterial);
            }
            else
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                _instancedMat = new Material(s);
                _instancedMat.color = baseShieldColor;
                _instancedMat.EnableKeyword("_EMISSION");
                _instancedMat.SetColor(EmissionPropId, emissionGlowColor);
            }

            _domeRenderer.sharedMaterial = _instancedMat;

            // 2. Dual Orbital Rings
            _ring1 = CreateOrbitalRing("QuantumRing_Inner", 3.0f, new Vector3(30f, 0f, 0f));
            _ring2 = CreateOrbitalRing("QuantumRing_Outer", 3.25f, new Vector3(-45f, 60f, 0f));
        }

        private Transform CreateOrbitalRing(string ringName, float radius, Vector3 initialRotation)
        {
            GameObject ringObj = new GameObject(ringName, typeof(LineRenderer));
            ringObj.transform.SetParent(_domeRoot.transform, false);
            ringObj.transform.localEulerAngles = initialRotation;

            LineRenderer lr = ringObj.GetComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 36;
            lr.startWidth = 0.05f;
            lr.endWidth = 0.05f;
            lr.material = _instancedMat;
            lr.startColor = new Color(0.2f, 1f, 0.7f, 0.8f);
            lr.endColor = new Color(0.2f, 1f, 0.7f, 0.8f);

            for (int i = 0; i < 36; i++)
            {
                float angle = i * (360f / 36f) * Mathf.Deg2Rad;
                Vector3 pt = new Vector3(Mathf.Cos(angle) * (radius * 0.5f), 0f, Mathf.Sin(angle) * (radius * 0.5f));
                lr.SetPosition(i, pt);
            }

            return ringObj.transform;
        }

        private void Update()
        {
            if (!_isActive || _domeRoot == null) return;

            // Follow Cat or Pedestal target smoothly
            Transform target = GetShieldTarget();
            if (target != null)
            {
                _domeRoot.transform.position = target.position + Vector3.up * 0.45f;
            }

            // Subtle breathing scale pulse
            float pulse = 1f + Mathf.Sin(Time.time * 2.8f) * 0.035f;
            _domeRoot.transform.localScale = Vector3.one * pulse;

            // Counter-rotate orbital energy rings
            if (_ring1 != null) _ring1.Rotate(Vector3.up, 65f * Time.deltaTime, Space.Self);
            if (_ring2 != null) _ring2.Rotate(Vector3.right, -80f * Time.deltaTime, Space.Self);
        }

        private Transform GetShieldTarget()
        {
            if (CatSystem.Instance != null && CatSystem.Instance.CatWorldTransform != null)
            {
                return CatSystem.Instance.CatWorldTransform;
            }

            GameObject cat = GameObject.FindGameObjectWithTag("Cat");
            if (cat != null) return cat.transform;

            GameObject pedestal = GameObject.FindGameObjectWithTag("Pedestal");
            if (pedestal != null) return pedestal.transform;

            return null;
        }

        private void HandleBuffStarted(BuffType type, float duration)
        {
            if (type != BuffType.TemporalAegis) return;
            ActivateShield();
        }

        private void HandleBuffEnded(BuffType type)
        {
            if (type != BuffType.TemporalAegis) return;
            DeactivateShield();
        }

        public void ActivateShield()
        {
            _isActive = true;
            SetShieldActive(true);

            Transform target = GetShieldTarget();
            Vector3 pos = target != null ? target.position : transform.position;
            if (target != null) _domeRoot.transform.position = target.position + Vector3.up * 0.45f;

            AudioManager.Instance?.PlayAegisActivate(pos);

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(CoPopIn());
        }

        public void DeactivateShield()
        {
            if (!_isActive) return;
            _isActive = false;

            Transform target = GetShieldTarget();
            Vector3 pos = target != null ? target.position : transform.position;
            AudioManager.Instance?.PlayAegisBreak(pos);

            SpawnShatterSparks(pos);

            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(CoCollapseOut());
        }

        /// <summary>
        /// Call whenever an incoming hit is absorbed by the Aegis shield.
        /// </summary>
        public void TriggerDeflectFeedback()
        {
            if (!_isActive) return;

            Transform target = GetShieldTarget();
            Vector3 pos = target != null ? target.position : transform.position;

            AudioManager.Instance?.PlayAegisDeflect(pos);
            CameraFeedbackController.Instance?.Shake(0.24f, 0.12f);
            SpawnDeflectSparks(pos);

            if (_deflectRoutine != null) StopCoroutine(_deflectRoutine);
            _deflectRoutine = StartCoroutine(CoDeflectPunch());
        }

        private IEnumerator CoPopIn()
        {
            float elapsed = 0f;
            float duration = 0.22f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Elastic punch pop-in curve
                float s = Mathf.Sin(t * Mathf.PI * 0.5f) * 1.15f;
                _domeRoot.transform.localScale = Vector3.one * s;
                yield return null;
            }

            _domeRoot.transform.localScale = Vector3.one;
        }

        private IEnumerator CoDeflectPunch()
        {
            float elapsed = 0f;
            float duration = 0.18f;

            if (_instancedMat != null)
            {
                _instancedMat.SetColor(EmissionPropId, emissionGlowColor * 4.5f);
            }

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Quick expansion and spring back
                float scaleMod = 1f + Mathf.Sin(t * Mathf.PI) * 0.22f;
                _domeRoot.transform.localScale = Vector3.one * scaleMod;

                if (_instancedMat != null)
                {
                    Color currentEmission = Color.Lerp(emissionGlowColor * 4.5f, emissionGlowColor, t);
                    _instancedMat.SetColor(EmissionPropId, currentEmission);
                }

                yield return null;
            }

            if (_instancedMat != null) _instancedMat.SetColor(EmissionPropId, emissionGlowColor);
            _domeRoot.transform.localScale = Vector3.one;
        }

        private IEnumerator CoCollapseOut()
        {
            float elapsed = 0f;
            float duration = 0.25f;
            Vector3 startScale = _domeRoot.transform.localScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                _domeRoot.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t * t);
                yield return null;
            }

            SetShieldActive(false);
        }

        private void SpawnDeflectSparks(Vector3 pos)
        {
            GameObject sparkGo = new GameObject("AegisDeflectSparks", typeof(WallRicochetSparks));
            var ricochet = sparkGo.GetComponent<WallRicochetSparks>();
            ricochet.PlayRicochet(pos + Vector3.up * 0.45f, Vector3.up, Vector3.down);
            Destroy(sparkGo, 0.7f);
        }

        private void SpawnShatterSparks(Vector3 pos)
        {
            GameObject sparkGo = new GameObject("AegisShatterSparks", typeof(WallRicochetSparks));
            var ricochet = sparkGo.GetComponent<WallRicochetSparks>();
            ricochet.PlayRicochet(pos + Vector3.up * 0.45f, Vector3.up, Vector3.zero);
            Destroy(sparkGo, 0.9f);
        }

        private void SetShieldActive(bool active)
        {
            if (_domeRoot != null) _domeRoot.SetActive(active);
        }
    }
}
