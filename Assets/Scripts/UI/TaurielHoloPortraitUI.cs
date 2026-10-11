using UnityEngine;
using UnityEngine.UI;

namespace CatKeeper.UI
{
    [RequireComponent(typeof(RawImage))]
    public sealed class TaurielHoloPortraitUI : MonoBehaviour
    {
        [Header("Render References")]
        [SerializeField] private RawImage _portraitImage;
        [SerializeField] private Image _frameBorder;
        [SerializeField] private Image _healthFill;

        [Header("Holo Colors")]
        [SerializeField] private Color _stableColor = new Color(0f, 0.94f, 1f, 0.9f);       // Ciano Quântico
        [SerializeField] private Color _criticalColor = new Color(1f, 0.05f, 0.35f, 0.95f); // Magenta Alerta
        [SerializeField] private Color _interferenceColor = new Color(1f, 1f, 1f, 0.8f);

        [Header("Animation Tuning")]
        [SerializeField, Range(1f, 15f)] private float _scanlineSpeed = 6f;
        [SerializeField, Range(0.01f, 0.2f)] private float _glitchFrequency = 0.06f;

        public float GlitchFrequency => _glitchFrequency;

        private float _glitchTimer;
        private Material _runtimeMat;

        private void Awake()
        {
            if (_portraitImage == null) _portraitImage = GetComponent<RawImage>();

            // Cria instância isolada de material para evitar vazamento entre cenas
            if (_portraitImage != null && _portraitImage.material != null)
            {
                _runtimeMat = new Material(_portraitImage.material);
                _portraitImage.material = _runtimeMat;
            }
        }

        private void Update()
        {
            // Zero-GC loop para pulsação e scanlines
            float time = Time.unscaledTime;
            float pulse = Mathf.Sin(time * _scanlineSpeed) * 0.1f + 0.9f;

            _glitchTimer -= Time.unscaledDeltaTime;
            bool isGlitching = _glitchTimer <= 0f;
            if (isGlitching)
            {
                _glitchTimer = Random.Range(1.5f, 4.0f);
            }

            Color activeColor = Color.Lerp(_stableColor, _interferenceColor, isGlitching ? 0.4f : 0f);
            activeColor.a *= pulse;

            if (_portraitImage != null) _portraitImage.color = activeColor;
            if (_frameBorder != null) _frameBorder.color = activeColor;
        }

        /// <summary>
        /// Chamado via evento pelo CatSystem ao alterar a integridade da Âncora
        /// </summary>
        public void UpdateAnchorStatus(float currentHealth, float maxHealth)
        {
            float ratio = Mathf.Clamp01(currentHealth / Mathf.Max(1f, maxHealth));

            if (_healthFill != null)
                _healthFill.fillAmount = ratio;

            // Se integridade abaixo de 35%, muda para tons magenta de crise
            if (ratio < 0.35f)
            {
                _stableColor = _criticalColor;
                _scanlineSpeed = 14f; // Acelera flickering
            }
            else
            {
                _stableColor = new Color(0f, 0.94f, 1f, 0.9f);
                _scanlineSpeed = 6f;
            }
        }

        private void OnDestroy()
        {
            if (_runtimeMat != null)
            {
                Destroy(_runtimeMat);
                _runtimeMat = null;
            }
        }
    }
}
