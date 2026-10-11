using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CatKeeper.Player;
using CatKeeper.Combat;

namespace CatKeeper
{
    /// <summary>
    /// DynamicMusicManager — Adaptive Retro-Cyberpunk Soundtrack & Atmosphere Controller.
    /// Manages seamless crossfades between Ambient Drone, Combat Synthwave, and Fury Adrenaline,
    /// responding dynamically to wave progression, cat stability, and combat intensity.
    /// Follows the audio-soundscape-architect and juice-game-feel patterns (Zero-GC).
    /// </summary>
    [DisallowMultipleComponent]
    public class DynamicMusicManager : MonoBehaviour
    {
        public static DynamicMusicManager Instance { get; private set; }

        public enum MusicState
        {
            Ambient,
            Combat,
            Fury
        }

        [Header("Soundtrack Clips")]
        [SerializeField] private AudioClip ambientDroneClip;
        [SerializeField] private AudioClip combatSynthwaveClip;
        [SerializeField] private AudioClip furyAdrenalineClip;

        [Header("Volume & Transitions")]
        [Range(0f, 1f)] [SerializeField] private float musicMasterVolume = 0.70f;
        [SerializeField] private float defaultCrossfadeDuration = 1.4f;

        [Header("Post-Processing Reactive Feedback")]
        [SerializeField] private bool syncPostProcessing = true;
        [SerializeField] private float furyVignetteIntensity = 0.42f;
        [SerializeField] private float normalVignetteIntensity = 0.22f;

        [Header("Reactive Cyber Immersion — Low-Pass Filter")]
        [SerializeField] private bool enableLowPassFilter = true;
        [SerializeField] private float normalCutoffFrequency = 22000f;
        [SerializeField] private float lowStabilityCutoffFrequency = 750f;
        [SerializeField] private float filterTransitionSpeed = 5.0f;

        private AudioLowPassFilter _lowPassFilter;
        private float _targetCutoff = 22000f;
        private float _traumaMuffleEndTime = -1f;

        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private bool _isSourceAActive = true;
        private Coroutine _crossfadeCoroutine;

        private MusicState _currentState = MusicState.Ambient;
        public MusicState CurrentState => _currentState;

        // Post-Processing components
        private Volume _globalVolume;
        private Vignette _vignette;
        private ChromaticAberration _chromaticAberration;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitializeAudioSources();
            InitializeLowPassFilter();
            FindPostProcessingVolume();
            AutoAssignClips();
        }

        private void InitializeLowPassFilter()
        {
            if (!enableLowPassFilter) return;

            var listener = FindAnyObjectByType<AudioListener>();
            if (listener != null)
            {
                _lowPassFilter = listener.GetComponent<AudioLowPassFilter>();
                if (_lowPassFilter == null)
                {
                    _lowPassFilter = listener.gameObject.AddComponent<AudioLowPassFilter>();
                }
            }
            else
            {
                _lowPassFilter = GetComponent<AudioLowPassFilter>();
                if (_lowPassFilter == null)
                {
                    _lowPassFilter = gameObject.AddComponent<AudioLowPassFilter>();
                }
            }

            if (_lowPassFilter != null)
            {
                _lowPassFilter.cutoffFrequency = normalCutoffFrequency;
                _targetCutoff = normalCutoffFrequency;
            }
        }

        private void InitializeAudioSources()
        {
            GameObject a = new GameObject("MusicSource_A");
            a.transform.SetParent(transform, false);
            _sourceA = a.AddComponent<AudioSource>();
            ConfigureSource(_sourceA);

            GameObject b = new GameObject("MusicSource_B");
            b.transform.SetParent(transform, false);
            _sourceB = b.AddComponent<AudioSource>();
            ConfigureSource(_sourceB);
        }

        private void ConfigureSource(AudioSource src)
        {
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f; // 2D Master stereo music
            src.volume = 0f;
            src.priority = 10; // High audio priority
        }

        private void AutoAssignClips()
        {
#if UNITY_EDITOR
            if (ambientDroneClip == null)
                ambientDroneClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/music_ambient_drone.wav");
            if (combatSynthwaveClip == null)
                combatSynthwaveClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/music_combat_synthwave.wav");
            if (furyAdrenalineClip == null)
                furyAdrenalineClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/music_fury_adrenaline.wav");
#endif
        }

        private void FindPostProcessingVolume()
        {
            if (!syncPostProcessing) return;

            _globalVolume = FindAnyObjectByType<Volume>();
            if (_globalVolume != null && _globalVolume.profile != null)
            {
                _globalVolume.profile.TryGet(out _vignette);
                _globalVolume.profile.TryGet(out _chromaticAberration);
            }
        }

        private void Start()
        {
            // Start game with Ambient Drone
            PlayInitialState(MusicState.Ambient);
        }

        private void Update()
        {
            UpdateLowPassFilter();
        }

        private void UpdateLowPassFilter()
        {
            if (_lowPassFilter == null || !enableLowPassFilter) return;

            float currentTarget = _targetCutoff;
            if (Time.unscaledTime < _traumaMuffleEndTime)
            {
                currentTarget = lowStabilityCutoffFrequency;
            }

            if (Mathf.Abs(_lowPassFilter.cutoffFrequency - currentTarget) > 1f)
            {
                _lowPassFilter.cutoffFrequency = Mathf.Lerp(
                    _lowPassFilter.cutoffFrequency,
                    currentTarget,
                    Time.unscaledDeltaTime * filterTransitionSpeed
                );
            }
        }

        private void OnEnable()
        {
            WaveManager.OnWaveStarted                       += HandleWaveStarted;
            WaveManager.OnWaveCompleted                     += HandleWaveCompleted;
            CatSystem.OnCatStateChanged                     += HandleCatStateChanged;
            CatSystem.OnAnchorDamaged                       += HandleAnchorDamaged;
            CatQuantumAbilities.OnEMPActivated              += HandleEMPActivated;
            GameEvents.OnFuryStateToggled                   += HandleFuryModeChanged;
            PlayerHealthAndDropController.OnPlayerDamaged   += HandlePlayerDamaged;
        }

        private void OnDisable()
        {
            WaveManager.OnWaveStarted                       -= HandleWaveStarted;
            WaveManager.OnWaveCompleted                     -= HandleWaveCompleted;
            CatSystem.OnCatStateChanged                     -= HandleCatStateChanged;
            CatSystem.OnAnchorDamaged                       -= HandleAnchorDamaged;
            CatQuantumAbilities.OnEMPActivated              -= HandleEMPActivated;
            GameEvents.OnFuryStateToggled                   -= HandleFuryModeChanged;
            PlayerHealthAndDropController.OnPlayerDamaged   -= HandlePlayerDamaged;
        }

        // ── Event Handlers ────────────────────────────────────────────────────
        private void HandlePlayerDamaged(DamageData damage)
        {
            if (damage.Amount >= 12f)
            {
                // Momentary trauma acoustic muffle (Zero-GC)
                _traumaMuffleEndTime = Time.unscaledTime + 0.65f;
            }
        }

        private void HandleWaveStarted(int waveNumber)
        {
            EvaluateMusicState();
        }

        private void HandleWaveCompleted(int waveNumber)
        {
            TransitionTo(MusicState.Ambient);
        }

        private void HandleCatStateChanged(CatSystem.CatState state)
        {
            EvaluateMusicState();
        }

        private void HandleAnchorDamaged(float currentStability)
        {
            EvaluateMusicState();
        }

        private void HandleFuryModeChanged(bool isFury)
        {
            EvaluateMusicState();
        }

        private void HandleEMPActivated()
        {
            if (_chromaticAberration != null)
            {
                StartCoroutine(CoFlashChromaticAberration(0.85f, 0.35f));
            }
        }

        /// <summary>
        /// Evaluates game parameters to determine appropriate music state and low-pass filter cutoff.
        /// </summary>
        public void EvaluateMusicState()
        {
            var cat = CatSystem.Instance;
            bool isCatInPeril = false;

            if (cat != null)
            {
                if (cat.State == CatSystem.CatState.Captured ||
                    cat.CurrentStability <= 30f)
                {
                    isCatInPeril = true;
                }
            }

            if (isCatInPeril)
            {
                _targetCutoff = lowStabilityCutoffFrequency;
                TransitionTo(MusicState.Fury, 0.8f); // Fast panic transition
                return;
            }

            _targetCutoff = normalCutoffFrequency;

            var waveMgr = WaveManager.Instance;
            if (waveMgr != null && !waveMgr.IsInterWavePhase && waveMgr.CurrentWave > 0)
            {
                TransitionTo(MusicState.Combat);
            }
            else
            {
                TransitionTo(MusicState.Ambient);
            }
        }

        private void PlayInitialState(MusicState state)
        {
            _currentState = state;
            AudioClip clip = GetClipForState(state);
            if (clip == null) return;

            _sourceA.clip = clip;
            _sourceA.volume = musicMasterVolume;
            _sourceA.Play();
            _isSourceAActive = true;
        }

        /// <summary>
        /// Smoothly crossfades between the current track and the target music state.
        /// </summary>
        public void TransitionTo(MusicState newState, float crossfadeDuration = -1f)
        {
            if (newState == _currentState && (_sourceA.isPlaying || _sourceB.isPlaying)) return;

            AudioClip nextClip = GetClipForState(newState);
            if (nextClip == null) return;

            _currentState = newState;
            float duration = crossfadeDuration > 0f ? crossfadeDuration : defaultCrossfadeDuration;

            if (_crossfadeCoroutine != null)
            {
                StopCoroutine(_crossfadeCoroutine);
            }

            _crossfadeCoroutine = StartCoroutine(CoCrossfade(nextClip, duration));
            UpdatePostProcessing(newState);
        }

        private AudioClip GetClipForState(MusicState state)
        {
            return state switch
            {
                MusicState.Ambient => ambientDroneClip,
                MusicState.Combat  => combatSynthwaveClip,
                MusicState.Fury    => furyAdrenalineClip,
                _                  => ambientDroneClip
            };
        }

        private IEnumerator CoCrossfade(AudioClip nextClip, float duration)
        {
            AudioSource activeSource = _isSourceAActive ? _sourceA : _sourceB;
            AudioSource incomingSource = _isSourceAActive ? _sourceB : _sourceA;

            incomingSource.clip = nextClip;
            incomingSource.time = 0f;
            incomingSource.volume = 0f;
            incomingSource.Play();

            float elapsed = 0f;
            float startActiveVol = activeSource.volume;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Equal power crossfade curve: sin / cos
                float inVol = Mathf.Sin(t * Mathf.PI * 0.5f) * musicMasterVolume;
                float outVol = Mathf.Cos(t * Mathf.PI * 0.5f) * startActiveVol;

                incomingSource.volume = inVol;
                activeSource.volume = outVol;

                yield return null;
            }

            incomingSource.volume = musicMasterVolume;
            activeSource.volume = 0f;
            activeSource.Stop();

            _isSourceAActive = !_isSourceAActive;
            _crossfadeCoroutine = null;
        }

        private void UpdatePostProcessing(MusicState state)
        {
            if (_vignette == null) return;

            float targetVignette = (state == MusicState.Fury) ? furyVignetteIntensity : normalVignetteIntensity;
            StartCoroutine(CoAnimateVignette(targetVignette, 1.0f));
        }

        private IEnumerator CoAnimateVignette(float targetIntensity, float duration)
        {
            if (_vignette == null) yield break;

            float startVal = _vignette.intensity.value;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _vignette.intensity.value = Mathf.Lerp(startVal, targetIntensity, t);
                yield return null;
            }

            _vignette.intensity.value = targetIntensity;
        }

        private IEnumerator CoFlashChromaticAberration(float peak, float duration)
        {
            if (_chromaticAberration == null) yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _chromaticAberration.intensity.value = Mathf.Lerp(peak, 0f, t);
                yield return null;
            }

            _chromaticAberration.intensity.value = 0f;
        }

        // ── Public API ────────────────────────────────────────────────────────
        public void SetMusicVolume(float volume)
        {
            musicMasterVolume = Mathf.Clamp01(volume);
            AudioSource active = _isSourceAActive ? _sourceA : _sourceB;
            if (active != null && active.isPlaying)
            {
                active.volume = musicMasterVolume;
            }
        }

        /// <summary>
        /// Aplica filtro de brilho/ressonância quântica na trilha sonora quando o Rank SSS é atingido.
        /// </summary>
        public void SetQuantumSurgeSheen(bool active)
        {
            if (_sourceA != null) _sourceA.pitch = active ? 1.05f : 1.0f;
            if (_sourceB != null) _sourceB.pitch = active ? 1.05f : 1.0f;
            if (_lowPassFilter != null)
            {
                _lowPassFilter.cutoffFrequency = active ? 22000f : _targetCutoff;
            }
        }
    }
}
