using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// FlickeringLabLight — Simula tubos fluorescentes e lâmpadas de emergência com falha em instalações pós-colapso.
    /// Performance-first: zero GC allocations, baseado em ruído Perlin e dips estocásticos discretos.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlickeringLabLight : MonoBehaviour
    {
        [Header("Intensity Settings")]
        [SerializeField] private float baseIntensity = 1.2f;
        [SerializeField] private float minIntensity = 0.2f;
        [SerializeField] private float maxIntensity = 1.35f;

        [Header("Flicker Behavior")]
        [Tooltip("Velocidade do tremor suave.")]
        [SerializeField] private float noiseSpeed = 15f;
        [Tooltip("Probabilidade por segundo de ocorrer um corte rápido (estalo).")]
        [Range(0f, 1f)]
        [SerializeField] private float blackoutChance = 0.08f;
        [SerializeField] private float blackoutDuration = 0.06f;

        [Header("Linked Visual (Optional)")]
        [Tooltip("Renderer com emissão que acompanha a intensidade da luz.")]
        [SerializeField] private Renderer linkedEmissiveRenderer;
        [SerializeField] private Color emissiveColor = new Color(0.85f, 0.95f, 1.0f);

        private Light _light;
        private float _timeOffset;
        private float _blackoutTimer;
        private MaterialPropertyBlock _mpb;
        private static readonly int _emissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _light = GetComponent<Light>();
            _timeOffset = Random.Range(0f, 1000f);
            if (baseIntensity <= 0f) baseIntensity = _light.intensity;
            if (linkedEmissiveRenderer != null)
                _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (_blackoutTimer > 0f)
            {
                _blackoutTimer -= Time.deltaTime;
                _light.intensity = minIntensity * 0.3f;
                UpdateEmissive(0.1f);
                return;
            }

            // Test blackout spike
            if (Random.value < blackoutChance * Time.deltaTime)
            {
                _blackoutTimer = Random.Range(0.03f, blackoutDuration);
                _light.intensity = minIntensity * 0.1f;
                UpdateEmissive(0.05f);
                return;
            }

            // Perlin micro-tremble
            float n = Mathf.PerlinNoise((Time.time + _timeOffset) * noiseSpeed, 0.5f);
            float targetIntensity = Mathf.Lerp(minIntensity, maxIntensity, n);
            _light.intensity = targetIntensity;

            UpdateEmissive(targetIntensity / Mathf.Max(0.01f, baseIntensity));
        }

        private void UpdateEmissive(float normalizedFactor)
        {
            if (linkedEmissiveRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            linkedEmissiveRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(_emissionColorId, emissiveColor * normalizedFactor);
            linkedEmissiveRenderer.SetPropertyBlock(_mpb);
        }
    }
}
