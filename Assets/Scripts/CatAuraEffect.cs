using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// CatAuraEffect — Provides visual feedback and highlighting for the cat when held in player's arms.
    /// Manages breathing quantum light pulse, particle motes, and soft material emission.
    /// </summary>
    [DisallowMultipleComponent]
    public class CatAuraEffect : MonoBehaviour
    {
        [Header("Quantum Point Light")]
        [SerializeField] private Light _auraLight;
        [SerializeField] private float _baseIntensity = 1.0f;
        [SerializeField] private float _pulseAmplitude = 0.35f;
        [SerializeField] private float _pulseSpeed = 3.0f;
        [SerializeField] private float _minRange = 2.0f;
        [SerializeField] private float _maxRange = 2.7f;
        [SerializeField] private Color _coreColor = new Color(0.18f, 0.82f, 1.0f, 1.0f);
        [SerializeField] private Color _peakColor = new Color(0.55f, 0.95f, 1.0f, 1.0f);

        [Header("Quantum Particles")]
        [SerializeField] private ParticleSystem _auraParticles;

        [Header("Cat Mesh Emission")]
        [SerializeField] private Renderer _catRenderer;
        [SerializeField] private Color _emissionColor = new Color(0.06f, 0.22f, 0.32f, 1.0f);

        private Material _instancedMat;
        private float _timeOffset;

        private void Awake()
        {
            if (_auraLight == null)
                _auraLight = GetComponentInChildren<Light>(true);

            if (_auraParticles == null)
                _auraParticles = GetComponentInChildren<ParticleSystem>(true);

            if (_catRenderer == null)
                _catRenderer = GetComponentInChildren<Renderer>(true);

            if (_catRenderer != null)
            {
                // Create an instance so we don't permanently modify the shared asset
                _instancedMat = _catRenderer.material;
                if (_instancedMat != null && _instancedMat.HasProperty("_EmissionColor"))
                {
                    _instancedMat.EnableKeyword("_EMISSION");
                    _instancedMat.SetColor("_EmissionColor", _emissionColor);
                }
            }

            _timeOffset = Random.Range(0f, 10f);
        }

        private void OnEnable()
        {
            if (_auraParticles != null && !_auraParticles.isPlaying)
            {
                _auraParticles.Play();
            }

            if (_auraLight != null)
            {
                _auraLight.enabled = true;
                _auraLight.intensity = _baseIntensity;
                _auraLight.color = _coreColor;
            }
        }

        private void OnDisable()
        {
            if (_auraParticles != null && _auraParticles.isPlaying)
            {
                _auraParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (_auraLight != null)
            {
                _auraLight.enabled = false;
            }
        }

        private void Update()
        {
            if (_auraLight == null || !_auraLight.enabled) return;

            float wave = (Mathf.Sin((Time.time + _timeOffset) * _pulseSpeed) + 1.0f) * 0.5f; // 0 to 1
            _auraLight.intensity = _baseIntensity + (wave * _pulseAmplitude);
            _auraLight.range = Mathf.Lerp(_minRange, _maxRange, wave);
            _auraLight.color = Color.Lerp(_coreColor, _peakColor, wave);

            if (_instancedMat != null && _instancedMat.HasProperty("_EmissionColor"))
            {
                Color currentEmission = Color.Lerp(_emissionColor * 0.7f, _emissionColor * 1.4f, wave);
                _instancedMat.SetColor("_EmissionColor", currentEmission);
            }
        }

        private void OnDestroy()
        {
            if (_instancedMat != null)
            {
                Destroy(_instancedMat);
                _instancedMat = null;
            }
        }
    }
}
