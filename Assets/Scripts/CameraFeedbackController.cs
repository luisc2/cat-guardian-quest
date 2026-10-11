using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CatKeeper
{
    /// <summary>
    /// Receives feedback events (camera shake + damage flash + hit-stop micro-freeze) from gameplay systems.
    /// Attach to the Main Camera. Mobile-friendly: zero per-frame allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public class CameraFeedbackController : MonoBehaviour
    {
        [Header("Shake Settings")]
        [Tooltip("Global multiplier applied to every shake call.")]
        [SerializeField] private float shakeMagnitude = 0.25f;

        [Tooltip("How quickly the shake decays (higher = snappier).")]
        [SerializeField] private float decayCurvePower = 2f;

        [Tooltip("Hard clamp so we never throw the camera off-screen on mobile.")]
        [SerializeField] private float maxOffset = 0.6f;

        [Header("Damage Overlay (Red Flash)")]
        [Tooltip("Optional CanvasGroup for the red flash UI. Leave null to disable.")]
        [SerializeField] private CanvasGroup damageOverlay;

        [SerializeField] private float flashInTime = 0.05f;
        [SerializeField] private float flashOutTime = 0.25f;
        [SerializeField] private float flashMaxAlpha = 0.6f;

        [Tooltip("Shake intensities at or above this value also trigger the red flash.")]
        [SerializeField] private float flashIntensityThreshold = 0.8f;

        public static CameraFeedbackController Instance { get; private set; }

        // Internal state
        private Vector3 _basePosition;
        private CameraFollow _cameraFollow;
        private Coroutine _shakeRoutine;
        private Coroutine _flashRoutine;
        private Coroutine _hitStopRoutine;
        private float _previousTimeScale = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _basePosition = transform.localPosition;
            TryGetComponent(out _cameraFollow);
            if (_cameraFollow == null) _cameraFollow = GetComponentInParent<CameraFollow>();

            if (damageOverlay != null) damageOverlay.alpha = 0f;
        }

        private void OnDestroy()
        {
            if (_hitStopRoutine != null)
            {
                Time.timeScale = _previousTimeScale;
            }
            if (_cameraFollow != null)
            {
                _cameraFollow.ShakeOffset = Vector3.zero;
            }
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            CatSystem.OnCameraShakeRequested += HandleShakeRequested;
            CatSystem.OnAnchorDamaged        += HandleAnchorDamaged;
            GameEvents.OnCameraShakeRequested += HandleGameEventsShake;
            WeaponBase.OnActiveReloadSuccess += HandleActiveReloadSuccess;
            EnemyAI.OnEchoShardDetonated     += HandleEchoShardDetonated;
            EnemyAI.OnTitanSlamHit           += HandleTitanSlamHit;
            EnemyHealth.OnEnemyDied          += HandleEnemyDied;
            EnemyHealth.OnDamageDealt        += HandleDamageDealt;
        }

        private void OnDisable()
        {
            CatSystem.OnCameraShakeRequested -= HandleShakeRequested;
            CatSystem.OnAnchorDamaged        -= HandleAnchorDamaged;
            GameEvents.OnCameraShakeRequested -= HandleGameEventsShake;
            WeaponBase.OnActiveReloadSuccess -= HandleActiveReloadSuccess;
            EnemyAI.OnEchoShardDetonated     -= HandleEchoShardDetonated;
            EnemyAI.OnTitanSlamHit           -= HandleTitanSlamHit;
            EnemyHealth.OnEnemyDied          -= HandleEnemyDied;
            EnemyHealth.OnDamageDealt        -= HandleDamageDealt;

            if (_cameraFollow != null)
            {
                _cameraFollow.ShakeOffset = Vector3.zero;
            }

            if (_hitStopRoutine != null)
            {
                Time.timeScale = _previousTimeScale;
                _hitStopRoutine = null;
            }
        }

        // --- Event handlers ---
        private void HandleDamageDealt(Vector3 worldPos, float damage, bool isCrit)
        {
            if (isCrit)
            {
                TriggerHitStop(0.045f, 0.05f);
                Shake(0.38f, 0.16f);
                CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
            }
        }

        private void HandleTitanSlamHit(Vector3 origin)
        {
            TriggerHitStop(0.06f, 0.04f);
            Shake(0.85f, 0.35f);
            CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();
        }

        private void HandleAnchorDamaged(float stabilityFraction)
        {
            Flash();
            Shake(0.70f, 0.28f);
            CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();
        }

        private void HandleGameEventsShake(float intensity, float duration)
        {
            Shake(intensity, duration);

            if (intensity >= flashIntensityThreshold)
                Flash();
        }

        private void HandleShakeRequested(float intensity)
        {
            float duration = Mathf.Lerp(0.15f, 0.45f, Mathf.Clamp01(intensity));
            Shake(intensity, duration);

            if (intensity >= flashIntensityThreshold)
                Flash();
        }

        private void HandleActiveReloadSuccess()
        {
            TriggerHitStop(0.04f, 0.12f);
        }

        private void HandleEchoShardDetonated(Vector3 origin)
        {
            TriggerHitStop(0.065f, 0.04f);
            Shake(0.85f, 0.35f);
        }

        private void HandleEnemyDied(GameObject enemyGO)
        {
            if (enemyGO == null) return;
            var ai = enemyGO.GetComponent<EnemyAI>();
            if (ai != null && (ai.Archetype == EnemyAI.EnemyArchetype.Titan || enemyGO.GetComponent<BossSingularityColossus>() != null))
            {
                TriggerHitStop(0.06f, 0.04f);
                Shake(0.7f, 0.3f);
            }
        }

        // --- Public API ---

        /// <summary>
        /// Trigger a smooth decaying shake. Safe to call from any system.
        /// </summary>
        public void Shake(float intensity, float duration)
        {
            if (intensity <= 0f || duration <= 0f) return;

            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(ShakeRoutine(intensity, duration));
        }

        /// <summary>
        /// Alias for Shake compatible with both (intensity, duration) and (intensity, frequency) signatures.
        /// </summary>
        public void TriggerShake(float intensity, float durationOrFreq = 0.35f)
        {
            float duration = durationOrFreq > 1.0f ? 0.35f : durationOrFreq;
            Shake(intensity, duration);
        }

        /// <summary>
        /// Trigger the red damage flash overlay.
        /// </summary>
        public void Flash()
        {
            if (damageOverlay == null) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        /// <summary>
        /// Zero-GC Hit-Stop (Micro-freeze) for heavy impacts, crits, and perfect reloads.
        /// Uses WaitForSecondsRealtime to guarantee execution regardless of scaled time.
        /// </summary>
        public void TriggerHitStop(float durationSeconds = 0.045f, float timeScale = 0.05f)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_hitStopRoutine != null)
            {
                StopCoroutine(_hitStopRoutine);
                Time.timeScale = _previousTimeScale;
            }
            _hitStopRoutine = StartCoroutine(HitStopRoutine(durationSeconds, timeScale));
        }

        // --- Coroutines ---

        private IEnumerator HitStopRoutine(float duration, float scale)
        {
            if (Time.timeScale < 0.001f) yield break;

            _previousTimeScale = Time.timeScale;
            Time.timeScale = scale;

            yield return new WaitForSecondsRealtime(duration);

            Time.timeScale = _previousTimeScale > 0.001f ? _previousTimeScale : 1f;
            _hitStopRoutine = null;
        }

        private IEnumerator ShakeRoutine(float intensity, float duration)
        {
            _basePosition = transform.localPosition;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = 1f - Mathf.Clamp01(elapsed / duration);
                float decay = Mathf.Pow(t, decayCurvePower);

                Vector3 offset = Random.insideUnitSphere * (intensity * shakeMagnitude * decay);
                offset = Vector3.ClampMagnitude(offset, maxOffset);
                Vector3 cleanOffset = new Vector3(offset.x, offset.y, 0f);

                if (_cameraFollow != null)
                {
                    _cameraFollow.ShakeOffset = cleanOffset;
                }
                else
                {
                    transform.localPosition = _basePosition + cleanOffset;
                }

                yield return null;
            }

            if (_cameraFollow != null)
            {
                _cameraFollow.ShakeOffset = Vector3.zero;
            }
            else
            {
                transform.localPosition = _basePosition;
            }
            _shakeRoutine = null;
        }

        private IEnumerator FlashRoutine()
        {
            float t = 0f;
            while (t < flashInTime)
            {
                t += Time.deltaTime;
                damageOverlay.alpha = Mathf.Lerp(0f, flashMaxAlpha, t / flashInTime);
                yield return null;
            }
            damageOverlay.alpha = flashMaxAlpha;

            t = 0f;
            while (t < flashOutTime)
            {
                t += Time.deltaTime;
                damageOverlay.alpha = Mathf.Lerp(flashMaxAlpha, 0f, t / flashOutTime);
                yield return null;
            }
            damageOverlay.alpha = 0f;
            _flashRoutine = null;
        }
    }
}
