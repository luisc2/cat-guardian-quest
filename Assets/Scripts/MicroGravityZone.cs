using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// MicroGravityZone — Physical vacuum zone trigger for Sector 04 (Orbital Graveyard).
    /// Applies zero-gravity physics modifications to the player, enemies, and loot drops.
    /// Manages smooth audio low-pass filtering to simulate acoustic dampening in the vacuum of space.
    /// Zero-GC compliant: uses TryGetComponent and avoids per-frame allocations.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public class MicroGravityZone : MonoBehaviour
    {
        [Header("Microgravity Physics")]
        [Tooltip("Drag multiplier applied to entities in vacuum (lower = more drift/inertia).")]
        [Range(0.05f, 1f)]
        [SerializeField] private float dragMultiplier = 0.35f;

        [Tooltip("Amplification factor for player dash distance in vacuum.")]
        [Range(1f, 3f)]
        [SerializeField] private float dashDistanceMultiplier = 1.8f;

        [Header("Acoustic Vacuum Dampening")]
        [Tooltip("Low pass cutoff frequency when inside the vacuum zone (Hz).")]
        [SerializeField] private float vacuumAudioCutoff = 800f;

        [Tooltip("Low pass cutoff frequency when inside the pressurized ship (Hz).")]
        [SerializeField] private float normalAudioCutoff = 22000f;

        [Tooltip("Speed of audio filter transition between atmospheres.")]
        [SerializeField] private float audioTransitionSpeed = 6f;

        // Runtime state
        private bool _isPlayerInside;
        private AudioLowPassFilter _cameraLowPassFilter;
        private float _currentAudioCutoff = 22000f;

        public bool IsPlayerInside => _isPlayerInside;

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            _currentAudioCutoff = normalAudioCutoff;
        }

        private void Start()
        {
            ResolveCameraAudioFilter();
        }

        private void ResolveCameraAudioFilter()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            _cameraLowPassFilter = cam.GetComponent<AudioLowPassFilter>();
            if (_cameraLowPassFilter == null)
            {
                _cameraLowPassFilter = cam.gameObject.AddComponent<AudioLowPassFilter>();
            }

            _cameraLowPassFilter.cutoffFrequency = normalAudioCutoff;
            _cameraLowPassFilter.enabled = true;
        }

        private void Update()
        {
            if (_cameraLowPassFilter == null)
            {
                ResolveCameraAudioFilter();
                if (_cameraLowPassFilter == null) return;
            }

            float targetCutoff = _isPlayerInside ? vacuumAudioCutoff : normalAudioCutoff;
            if (Mathf.Abs(_currentAudioCutoff - targetCutoff) > 1f)
            {
                _currentAudioCutoff = Mathf.MoveTowards(_currentAudioCutoff, targetCutoff, Time.deltaTime * audioTransitionSpeed * 3000f);
                _cameraLowPassFilter.cutoffFrequency = _currentAudioCutoff;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<IMicroGravityTarget>(out var target))
            {
                target.OnEnterMicroGravity(dragMultiplier, dashDistanceMultiplier);
            }

            if (other.CompareTag("Player"))
            {
                _isPlayerInside = true;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<IMicroGravityTarget>(out var target))
            {
                target.OnExitMicroGravity();
            }

            if (other.CompareTag("Player"))
            {
                _isPlayerInside = false;
            }
        }

        private void OnDisable()
        {
            if (_cameraLowPassFilter != null)
            {
                _cameraLowPassFilter.cutoffFrequency = normalAudioCutoff;
            }
            _isPlayerInside = false;
        }
    }
}
