using UnityEngine;
using CatKeeper.Player;

namespace CatKeeper.Environment
{
    /// <summary>
    /// QuantumInterferencePillar — Pilar hexagonal neon com interferência quântica para Setor 03: Data Cathedral.
    /// Reduz cooldown do pulso EMP e habilidades quando o jogador estiver no raio de proximidade.
    /// Zero-GC runtime com MaterialPropertyBlock e verificação de distância em intervalos espaçados.
    /// </summary>
    [DisallowMultipleComponent]
    public class QuantumInterferencePillar : MonoBehaviour
    {
        [Header("Quantum Resonance Radius")]
        [SerializeField] private float resonanceRadius = 6.5f;
        [SerializeField] private Color neonGlowColor = new Color(0f, 0.95f, 1f, 1f);

        private static int _activeResonanceZonesCount = 0;
        public static bool IsPlayerInInterferenceZone => _activeResonanceZonesCount > 0;
        public static float AbilityCooldownMultiplier => IsPlayerInInterferenceZone ? 0.55f : 1.0f;

        private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private static readonly int EmissionColorProp = Shader.PropertyToID("_EmissionColor");

        private Transform _cachedPlayerTransform;
        private bool _isCurrentlyInRange = false;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _propBlock = new MaterialPropertyBlock();
        }

        private void OnDisable()
        {
            if (_isCurrentlyInRange)
            {
                _isCurrentlyInRange = false;
                _activeResonanceZonesCount = Mathf.Max(0, _activeResonanceZonesCount - 1);
            }
        }

        private void Update()
        {
            // Pulso neon cibernético
            if (_renderer != null)
            {
                float freq = _isCurrentlyInRange ? 8f : 3f;
                float pulse = 1.5f + 0.5f * Mathf.Sin(Time.time * freq);
                _renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(EmissionColorProp, neonGlowColor * pulse);
                _renderer.SetPropertyBlock(_propBlock);
            }

            // Otimização: verifica distância a cada 4 frames
            if (Time.frameCount % 4 != 0) return;

            if (_cachedPlayerTransform == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null) _cachedPlayerTransform = player.transform;
            }

            if (_cachedPlayerTransform == null) return;

            float distSqr = (transform.position - _cachedPlayerTransform.position).sqrMagnitude;
            bool inRange = distSqr <= (resonanceRadius * resonanceRadius);

            if (inRange != _isCurrentlyInRange)
            {
                _isCurrentlyInRange = inRange;
                if (_isCurrentlyInRange)
                {
                    _activeResonanceZonesCount++;
                }
                else
                {
                    _activeResonanceZonesCount = Mathf.Max(0, _activeResonanceZonesCount - 1);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 1f, 1f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, resonanceRadius);
        }
    }
}
