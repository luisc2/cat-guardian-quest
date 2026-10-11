using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatKeeper.Core
{
    /// <summary>
    /// AdaptivePerformanceScaler — Dynamic Thermal & Framerate Regulator.
    /// Continuously samples rolling framerate in 3-second windows with zero memory allocation.
    /// When sustained drops under 50 FPS are detected, gracefully scales down URP renderScale (0.85)
    /// and particle emission budgets (50%) to prevent thermal throttling and battery drain.
    /// Restores full fidelity once 58+ FPS is maintained for 10 continuous seconds.
    /// </summary>
    [DisallowMultipleComponent]
    public class AdaptivePerformanceScaler : MonoBehaviour
    {
        public static AdaptivePerformanceScaler Instance { get; private set; }

        /// <summary>Global multiplier for particle bursts and impact effects.</summary>
        public static float ParticleEmissionMultiplier { get; private set; } = 1.0f;

        [Header("Framerate Thresholds")]
        [Tooltip("Sustained FPS threshold that triggers performance scaling.")]
        [SerializeField] private float lowFpsThreshold = 50.0f;

        [Tooltip("Sustained FPS threshold required to recover back to full quality.")]
        [SerializeField] private float recoveryFpsThreshold = 58.0f;

        [Header("Render Scaling")]
        [Tooltip("URP renderScale during thermal reduction (0.85 = 85% internal resolution).")]
        [Range(0.6f, 0.95f)]
        [SerializeField] private float throttledRenderScale = 0.85f;

        [Tooltip("Baseline full resolution render scale.")]
        [Range(0.95f, 1.2f)]
        [SerializeField] private float baselineRenderScale = 1.0f;

        [Header("Timing Windows")]
        [Tooltip("Measurement window in seconds (rolling average).")]
        [SerializeField] private float sampleWindow = 3.0f;

        [Tooltip("Time in seconds above recovery threshold needed to restore full quality.")]
        [SerializeField] private float recoveryDurationRequired = 10.0f;

        // Runtime Zero-GC counters
        private int _frameCount;
        private float _elapsedTime;
        private float _currentFps;
        private float _recoveryTimer;
        private bool _isThrottled;
        private UniversalRenderPipelineAsset _urpAsset;

        public float CurrentAverageFPS => _currentFps;
        public bool IsThrottled => _isThrottled;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveURPAsset();
            ParticleEmissionMultiplier = 1.0f;
        }

        private void ResolveURPAsset()
        {
            _urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (_urpAsset == null)
            {
                _urpAsset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            }

            if (_urpAsset != null)
            {
                baselineRenderScale = _urpAsset.renderScale;
            }
        }

        private void Update()
        {
            _frameCount++;
            _elapsedTime += Time.unscaledDeltaTime;

            if (_elapsedTime >= sampleWindow)
            {
                _currentFps = _frameCount / _elapsedTime;
                _frameCount = 0;
                _elapsedTime = 0f;

                EvaluatePerformance();
            }
        }

        private void EvaluatePerformance()
        {
            // Drop detected
            if (_currentFps < lowFpsThreshold)
            {
                if (!_isThrottled)
                {
                    ApplyThrottledMode();
                }
                _recoveryTimer = 0f;
            }
            // Recovery candidate
            else if (_isThrottled && _currentFps >= recoveryFpsThreshold)
            {
                _recoveryTimer += sampleWindow;
                if (_recoveryTimer >= recoveryDurationRequired)
                {
                    RestoreBaselineMode();
                }
            }
            // Fluctuation within margin
            else if (_isThrottled && _currentFps < recoveryFpsThreshold)
            {
                _recoveryTimer = 0f;
            }
        }

        private void ApplyThrottledMode()
        {
            _isThrottled = true;
            _recoveryTimer = 0f;

            if (_urpAsset != null)
            {
                _urpAsset.renderScale = throttledRenderScale;
            }

            ParticleEmissionMultiplier = 0.5f;
            Debug.Log($"<color=orange>[AdaptivePerformanceScaler]</color> Thermal throttling engaged (Avg FPS: {_currentFps:F1}). URP renderScale set to {throttledRenderScale:F2}, particle budget 50%.");
        }

        private void RestoreBaselineMode()
        {
            _isThrottled = false;
            _recoveryTimer = 0f;

            if (_urpAsset != null)
            {
                _urpAsset.renderScale = baselineRenderScale;
            }

            ParticleEmissionMultiplier = 1.0f;
            Debug.Log($"<color=green>[AdaptivePerformanceScaler]</color> Performance recovered (Avg FPS: {_currentFps:F1}). URP renderScale restored to {baselineRenderScale:F2}, particle budget 100%.");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            // Restore baseline on unload
            if (_urpAsset != null && _isThrottled)
            {
                _urpAsset.renderScale = baselineRenderScale;
            }
            ParticleEmissionMultiplier = 1.0f;
        }
    }
}
