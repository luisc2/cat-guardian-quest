using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// DataFragmentPickup — Physical collectible dropped by defeated enemies.
    /// Inherits ballistic trajectory, ground settle, idle bobbing, and magnetic homing from PickupBase.
    /// Integrates with the Scavenge Phase risk-reward loop (2x value during inter-wave) and decay warning.
    /// </summary>
    [DisallowMultipleComponent]
    public class DataFragmentPickup : PickupBase
    {
        [Header("Value & Feedback")]
        [SerializeField] private int _fragmentValue = 1;
        [SerializeField] private ParticleSystem _collectFX;

        [Header("Scavenge Risk-Reward Mechanics")]
        [Tooltip("Lifetime in seconds during active combat waves before fragment decays if left uncollected.")]
        [SerializeField] private float _decayTime = 25f;
        [Tooltip("Whether this fragment blinks when close to decaying.")]
        [SerializeField] private bool _enableDecay = true;

        private Renderer _renderer;
        private MaterialPropertyBlock _propBlock;
        private static readonly int _emissionColorId = Shader.PropertyToID("_EmissionColor");
        private readonly Color _baseEmission = new Color(0.2f, 0.85f, 1f, 1f);

        protected override void Awake()
        {
            base.Awake();
            _renderer = GetComponentInChildren<Renderer>();
            _propBlock = new MaterialPropertyBlock();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_renderer != null)
            {
                _propBlock.SetColor(_emissionColorId, _baseEmission);
                _renderer.SetPropertyBlock(_propBlock);
            }
        }

        protected override void Update()
        {
            base.Update();

            if (_enableDecay && !WaveManager.IsScavengePhaseActive)
            {
                float remainingLifetime = _decayTime - _timeAlive;
                if (remainingLifetime <= 5f && remainingLifetime > 0f)
                {
                    // Urgent blinking warning before dissipation
                    float blink = Mathf.PingPong(Time.time * 8f, 1f);
                    Color warnColor = Color.Lerp(_baseEmission, new Color(1f, 0.2f, 0.1f, 1f), blink);
                    _propBlock.SetColor(_emissionColorId, warnColor);
                    if (_renderer != null) _renderer.SetPropertyBlock(_propBlock);
                }
                else if (remainingLifetime <= 0f && !_isForcePulled)
                {
                    // Fragment dissipated due to delay!
                    if (_poolTag != null) _poolTag.ReturnToPool();
                    else gameObject.SetActive(false);
                }
            }
        }

        public void SetValue(int value)
        {
            _fragmentValue = Mathf.Max(1, value);
        }

        protected override void OnCollected(GameObject collector)
        {
            int multiplier = WaveManager.IsScavengePhaseActive ? Mathf.RoundToInt(WaveManager.ScavengeMultiplier) : 1;
            if (WaveManager.Instance != null && WaveManager.Instance.CurrentWaveEvent == WaveEventType.EntropicStorm)
            {
                multiplier = Mathf.Max(multiplier, 2);
            }
            int totalAwarded = _fragmentValue * multiplier;

            // Award fragments / entropy orbs to economy
            if (InRunWallet.Instance != null)
            {
                InRunWallet.Instance.AddOrbs(totalAwarded);
            }
            else if (WaveManager.Instance != null)
            {
                WaveManager.Instance.AddDataFragments(totalAwarded);
            }

            if (multiplier > 1)
            {
                CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
                Debug.Log($"<color=yellow>[DataFragmentPickup]</color> Coletado na FASE DE COLETA! +{totalAwarded} (Bônus ×{multiplier})");
            }
            else
            {
                CatKeeper.Core.MobileHaptics.TriggerLightImpact();
            }

            // Play collection FX if provided
            if (_collectFX != null)
            {
                _collectFX.Play();
            }
        }
    }
}
