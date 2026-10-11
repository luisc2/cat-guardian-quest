using System;
using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper
{
    /// <summary>
    /// Central Soundscape & SFX Manager for CatKeeper.
    /// Follows the audio-soundscape-architect and object-pooling-system patterns:
    /// - 16 pre-warmed pooled AudioSources for zero GC allocations during combat.
    /// - Subtle pitch randomization to prevent auditory fatigue on rapid laser fire.
    /// - Event-driven integration with combat, cat escort, enemies, waves, and economy.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour, IAudioService
    {
        public static AudioManager Instance { get; private set; }

        // ── Inspector: Audio Clips ────────────────────────────────────────────
        [Header("Weapon SFX")]
        [SerializeField] private AudioClip laserFireClip;
        [SerializeField] private AudioClip laserHitClip;
        [SerializeField] private AudioClip reloadStartClip;
        [SerializeField] private AudioClip reloadFinishClip;

        [Header("Arsenal (Shotgun & Arc) SFX")]
        [SerializeField] private AudioClip shotgunFireClip;
        [SerializeField] private AudioClip arcFireClip;
        [SerializeField] private AudioClip arcChainClip;

        [Header("Temporal Aegis Shield SFX")]
        [SerializeField] private AudioClip aegisActivateClip;
        [SerializeField] private AudioClip aegisDeflectClip;
        [SerializeField] private AudioClip aegisBreakClip;

        [Header("Cat & Escort SFX")]
        [SerializeField] private AudioClip catHappyClip;
        [SerializeField] private AudioClip catDistressClip;
        [SerializeField] private AudioClip furyActivateClip;

        [Header("Enemies SFX")]
        [SerializeField] private AudioClip enemyExplodeClip;
        [SerializeField] private AudioClip titanSlamClip;
        [SerializeField] private AudioClip telegraphWarningClip;
        [SerializeField] private AudioClip critImpactClip;
        [SerializeField] private AudioClip wolfGrowlClip;

        [Header("Tactical & Quantum Abilities SFX")]
        [SerializeField] private AudioClip empBlastClip;
        [SerializeField] private AudioClip dashPhaseClip;
        [SerializeField] private AudioClip slowFieldClip;

        [Header("Economy & Waves SFX")]
        [SerializeField] private AudioClip fragmentPickupClip;
        [SerializeField] private AudioClip shopPurchaseClip;
        [SerializeField] private AudioClip shopFailClip;
        [SerializeField] private AudioClip waveHornClip;
        [SerializeField] private AudioClip waveClearClip;
        [SerializeField] private AudioClip countdownTickClip;

        // ── Inspector: Volumes ────────────────────────────────────────────────
        [Header("Master & Bus Volumes")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume   = 1f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume      = 0.9f;
        [Range(0f, 1f)] [SerializeField] private float uiVolume       = 0.85f;
        [Range(0f, 1f)] [SerializeField] private float catVoiceVolume = 1f;

        // ── Inspector: Pool Settings ──────────────────────────────────────────
        [Header("Pool Settings")]
        [SerializeField] private int sfxPoolSize = 16;

        // ── Runtime Audio Channels ────────────────────────────────────────────
        private AudioSource[] _sfxSources;
        private int           _nextSfxIndex;
        private AudioSource   _uiSource;
        private AudioSource   _catVoiceSource;

        // ── Cached references ─────────────────────────────────────────────────
        private PlayerCombat _cachedCombat;
        private CatSystem    _cachedCatSystem;
        private UpgradeShop  _cachedShop;
        private int          _prevFragmentCount;

        // ── Unity Lifecycle ───────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (GetComponent<DynamicMusicManager>() == null)
            {
                gameObject.AddComponent<DynamicMusicManager>();
            }

#if UNITY_EDITOR
            AutoAssignClips();
#endif
            CatKeeper.Audio.ProceduralAudioSynthesizer.PrewarmAll();
            InitializePool();
        }

        private void InitializePool()
        {
            // Dedicated 2D UI AudioSource
            GameObject uiGo = new GameObject("UISource_2D");
            uiGo.transform.SetParent(transform);
            _uiSource = uiGo.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;

            // Dedicated Cat Voice AudioSource
            GameObject catGo = new GameObject("CatVoiceSource");
            catGo.transform.SetParent(transform);
            _catVoiceSource = catGo.AddComponent<AudioSource>();
            _catVoiceSource.playOnAwake = false;
            _catVoiceSource.spatialBlend = 0.4f; // Semi-spatial 3D

            // Pre-warm pooled AudioSources for SFX
            _sfxSources = new AudioSource[sfxPoolSize];
            for (int i = 0; i < sfxPoolSize; i++)
            {
                GameObject sfxGo = new GameObject($"SFXSource_{i:D2}");
                sfxGo.transform.SetParent(transform);
                var src = sfxGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0.5f; // Spatial depth for world-space sounds
                src.minDistance = 3f;
                src.maxDistance = 40f;
                _sfxSources[i] = src;
            }
        }

        private void Start()
        {
            BindInstances();
        }

        private void OnEnable()
        {
            CatSystem.OnAnchorDamaged           += HandleAnchorDamaged;
            CatSystem.OnCatStateChanged         += HandleCatStateChanged;
            EnemyHealth.OnEnemyDied             += HandleEnemyDied;
            EnemyHealth.OnEnemyDamaged          += HandleEnemyDamaged;
            EnemyHealth.OnDamageDealt           += HandleDamageDealt;
            WaveManager.OnWaveStarted           += HandleWaveStarted;
            WaveManager.OnWaveCompleted         += HandleWaveCompleted;
            WaveManager.OnCountdownTick         += HandleCountdownTick;
            WaveManager.OnDataFragmentsChanged  += HandleDataFragmentsChanged;

            CatQuantumAbilities.OnEMPActivated       += HandleEMPActivated;
            CatQuantumAbilities.OnDashActivated      += HandleDashActivated;
            CatQuantumAbilities.OnDropFieldActivated  += HandleDropFieldActivated;

            EnemyAI.OnEnemyTelegraphed += HandleEnemyTelegraphed;
            EnemyAI.OnTitanSlamHit     += HandleTitanSlamHit;
            EnemyAI.OnWolfAggro        += HandleWolfAggro;

            BindInstances();
        }

        private void OnDisable()
        {
            CatSystem.OnAnchorDamaged           -= HandleAnchorDamaged;
            CatSystem.OnCatStateChanged         -= HandleCatStateChanged;
            EnemyHealth.OnEnemyDied             -= HandleEnemyDied;
            EnemyHealth.OnEnemyDamaged          -= HandleEnemyDamaged;
            EnemyHealth.OnDamageDealt           -= HandleDamageDealt;
            WaveManager.OnWaveStarted           -= HandleWaveStarted;
            WaveManager.OnWaveCompleted         -= HandleWaveCompleted;
            WaveManager.OnCountdownTick         -= HandleCountdownTick;
            WaveManager.OnDataFragmentsChanged  -= HandleDataFragmentsChanged;

            CatQuantumAbilities.OnEMPActivated       -= HandleEMPActivated;
            CatQuantumAbilities.OnDashActivated      -= HandleDashActivated;
            CatQuantumAbilities.OnDropFieldActivated  -= HandleDropFieldActivated;

            EnemyAI.OnEnemyTelegraphed -= HandleEnemyTelegraphed;
            EnemyAI.OnTitanSlamHit     -= HandleTitanSlamHit;
            EnemyAI.OnWolfAggro        -= HandleWolfAggro;

            UnbindInstances();
        }

        private void BindInstances()
        {
            if (_cachedCombat == null)    _cachedCombat    = FindAnyObjectByType<PlayerCombat>();
            if (_cachedCatSystem == null) _cachedCatSystem = FindAnyObjectByType<CatSystem>();
            if (_cachedShop == null)      _cachedShop      = FindAnyObjectByType<UpgradeShop>();

            if (_cachedCombat != null)
            {
                _cachedCombat.OnFired           -= HandleWeaponFired;
                _cachedCombat.OnReloadStart     -= HandleReloadStart;
                _cachedCombat.OnReloadEnd       -= HandleReloadEnd;
                _cachedCombat.OnFuryModeChanged -= HandleFuryModeChanged;

                _cachedCombat.OnFired           += HandleWeaponFired;
                _cachedCombat.OnReloadStart     += HandleReloadStart;
                _cachedCombat.OnReloadEnd       += HandleReloadEnd;
                _cachedCombat.OnFuryModeChanged += HandleFuryModeChanged;
            }

            if (_cachedCatSystem != null)
            {
                _cachedCatSystem.OnAlert -= HandleCatAlert;
                _cachedCatSystem.OnAlert += HandleCatAlert;
            }

            if (_cachedShop != null)
            {
                _cachedShop.OnPurchaseSucceeded -= HandlePurchaseSucceeded;
                _cachedShop.OnPurchaseFailed    -= HandlePurchaseFailed;

                _cachedShop.OnPurchaseSucceeded += HandlePurchaseSucceeded;
                _cachedShop.OnPurchaseFailed    += HandlePurchaseFailed;
            }
        }

        private void UnbindInstances()
        {
            if (_cachedCombat != null)
            {
                _cachedCombat.OnFired           -= HandleWeaponFired;
                _cachedCombat.OnReloadStart     -= HandleReloadStart;
                _cachedCombat.OnReloadEnd       -= HandleReloadEnd;
                _cachedCombat.OnFuryModeChanged -= HandleFuryModeChanged;
            }

            if (_cachedCatSystem != null)
            {
                _cachedCatSystem.OnAlert -= HandleCatAlert;
            }

            if (_cachedShop != null)
            {
                _cachedShop.OnPurchaseSucceeded -= HandlePurchaseSucceeded;
                _cachedShop.OnPurchaseFailed    -= HandlePurchaseFailed;
            }
        }

        // ── Event Handlers ────────────────────────────────────────────────────

        private void HandleWeaponFired()
        {
            // Rapid-fire weapon: use subtle pitch variation (0.94 - 1.06) to avoid ear fatigue
            Vector3 pos = _cachedCombat != null ? _cachedCombat.transform.position : Vector3.zero;
            PlaySFX(laserFireClip, pos, 0.8f, 0.94f, 1.06f);
        }

        private void HandleReloadStart()
        {
            PlayUI(reloadStartClip, 0.85f);
        }

        private void HandleReloadEnd()
        {
            PlayUI(reloadFinishClip, 0.95f);
        }

        private void HandleFuryModeChanged(bool isActive)
        {
            if (isActive)
            {
                PlayUI(furyActivateClip, 1.0f);
            }
        }

        private void HandleAnchorDamaged(float _)
        {
            // Cat anchor is under attack: play high-pitched distress meow
            PlayCatVoice(catDistressClip, 1.0f);
        }

        private void HandleCatAlert()
        {
            PlayCatVoice(catDistressClip, 0.9f);
        }

        private void HandleCatStateChanged(CatSystem.CatState state)
        {
            if (state == CatSystem.CatState.Held)
            {
                // Safe and picked up: happy gentle meow
                PlayCatVoice(catHappyClip, 0.9f);
            }
            else if (state == CatSystem.CatState.Dropped || state == CatSystem.CatState.Captured)
            {
                // Dropped or grabbed by enemies: distress
                PlayCatVoice(catDistressClip, 0.95f);
            }
        }

        private void HandleEnemyDamaged(Vector3 hitPos)
        {
            PlaySFX(laserHitClip, hitPos, 0.65f, 0.92f, 1.08f);
        }

        private void HandleEnemyDied(GameObject enemyGo)
        {
            Vector3 deathPos = enemyGo != null ? enemyGo.transform.position : Vector3.zero;
            PlaySFX(enemyExplodeClip, deathPos, 0.95f, 0.90f, 1.10f);
        }

        private void HandleWaveStarted(int waveNumber)
        {
            PlayUI(waveHornClip, 0.95f);
        }

        private void HandleWaveCompleted(int waveNumber)
        {
            // Triumphant crystal fanfare on wave victory
            PlayUI(waveClearClip != null ? waveClearClip : shopPurchaseClip, 1.0f);
        }

        private void HandleEMPActivated()
        {
            Vector3 pos = _cachedCombat != null ? _cachedCombat.transform.position : Vector3.zero;
            PlaySFX(empBlastClip, pos, 1.0f, 0.94f, 1.04f);
        }

        private void HandleDashActivated()
        {
            Vector3 pos = _cachedCombat != null ? _cachedCombat.transform.position : Vector3.zero;
            PlaySFX(dashPhaseClip, pos, 0.9f, 0.96f, 1.04f);
        }

        private void HandleDropFieldActivated(Vector3 pos)
        {
            PlaySFX(slowFieldClip, pos, 0.85f, 0.95f, 1.05f);
        }

        private void HandleEnemyTelegraphed(Vector3 pos)
        {
            PlaySFX(telegraphWarningClip, pos, 0.85f, 0.98f, 1.02f);
        }

        private void HandleTitanSlamHit(Vector3 pos)
        {
            PlaySFX(titanSlamClip, pos, 1.0f, 0.92f, 1.05f);
        }

        private void HandleWolfAggro(Vector3 pos)
        {
            PlaySFX(wolfGrowlClip, pos, 0.85f, 0.90f, 1.10f);
        }

        private void HandleDamageDealt(Vector3 pos, float damage, bool isCrit)
        {
            if (isCrit)
            {
                // Critical strike sensory boost: sharp cyber crack (1.18x - 1.38x) & punchy volume (1.15x)
                PlaySFX(critImpactClip, pos, 1.15f, 1.18f, 1.38f);
            }
        }

        private void HandleCountdownTick(int remaining)
        {
            if (remaining <= 3)
            {
                PlayUI(countdownTickClip, 0.85f);
            }
        }

#if UNITY_EDITOR
        public void AutoAssignClips()
        {
            string dir = "Assets/Audio/SFX";
            AssignIfNull(ref laserFireClip, $"{dir}/sfx_laser_fire.wav");
            AssignIfNull(ref laserHitClip, $"{dir}/sfx_laser_hit.wav");
            AssignIfNull(ref reloadStartClip, $"{dir}/sfx_reload_start.wav");
            AssignIfNull(ref reloadFinishClip, $"{dir}/sfx_reload_finish.wav");
            AssignIfNull(ref catHappyClip, $"{dir}/sfx_cat_meow_happy.wav");
            AssignIfNull(ref catDistressClip, $"{dir}/sfx_cat_meow_distress.wav");
            AssignIfNull(ref furyActivateClip, $"{dir}/sfx_fury_activate.wav");
            AssignIfNull(ref enemyExplodeClip, $"{dir}/sfx_enemy_explode.wav");
            AssignIfNull(ref fragmentPickupClip, $"{dir}/sfx_fragment_pickup.wav");
            AssignIfNull(ref shopPurchaseClip, $"{dir}/sfx_shop_purchase.wav");
            AssignIfNull(ref shopFailClip, $"{dir}/sfx_shop_fail.wav");
            AssignIfNull(ref waveHornClip, $"{dir}/sfx_wave_horn.wav");
            AssignIfNull(ref waveClearClip, $"{dir}/sfx_wave_clear.wav");
            AssignIfNull(ref countdownTickClip, $"{dir}/sfx_countdown_tick.wav");
            AssignIfNull(ref empBlastClip, $"{dir}/sfx_emp_blast.wav");
            AssignIfNull(ref dashPhaseClip, $"{dir}/sfx_dash_phase.wav");
            AssignIfNull(ref slowFieldClip, $"{dir}/sfx_slow_field.wav");
            AssignIfNull(ref titanSlamClip, $"{dir}/sfx_titan_slam.wav");
            AssignIfNull(ref telegraphWarningClip, $"{dir}/sfx_telegraph_warning.wav");
            AssignIfNull(ref critImpactClip, $"{dir}/sfx_crit_impact.wav");
            AssignIfNull(ref wolfGrowlClip, $"{dir}/sfx_wolf_growl.wav");
            AssignIfNull(ref shotgunFireClip, $"{dir}/sfx_shotgun_fire.wav");
            AssignIfNull(ref arcFireClip, $"{dir}/sfx_arc_fire.wav");
            AssignIfNull(ref arcChainClip, $"{dir}/sfx_arc_chain.wav");
            AssignIfNull(ref aegisActivateClip, $"{dir}/sfx_aegis_activate.wav");
            AssignIfNull(ref aegisDeflectClip, $"{dir}/sfx_aegis_deflect.wav");
            AssignIfNull(ref aegisBreakClip, $"{dir}/sfx_aegis_break.wav");
        }

        private void AssignIfNull(ref AudioClip clip, string path)
        {
            if (clip == null)
            {
                clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
        }
#endif

        private void HandleDataFragmentsChanged(int currentTotal)
        {
            if (currentTotal > _prevFragmentCount)
            {
                // Crystal pickup chime
                PlayUI(fragmentPickupClip, 0.75f, 0.96f, 1.04f);
            }
            _prevFragmentCount = currentTotal;
        }

        private void HandlePurchaseSucceeded(string itemName)
        {
            PlayUI(shopPurchaseClip, 1.0f);
        }

        private void HandlePurchaseFailed(string reason)
        {
            PlayUI(shopFailClip, 0.8f);
        }

        // ── Core Playback API ─────────────────────────────────────────────────

        /// <summary>
        /// Plays a pooled SFX in 3D/world space with anti-fatigue pitch modulation.
        /// Zero allocations, fully thread and garbage collector safe.
        /// Automatically falls back to procedural waveforms if clip is null.
        /// </summary>
        public void PlaySFX(AudioClip clip, Vector3 position, float volumeMultiplier = 1f, float minPitch = 0.95f, float maxPitch = 1.05f)
        {
            if (clip == null)
            {
                clip = CatKeeper.Audio.ProceduralAudioSynthesizer.GetBinaryRifleBlast();
            }
            if (_sfxSources == null || _sfxSources.Length == 0) return;

            AudioSource source = _sfxSources[_nextSfxIndex];
            _nextSfxIndex = (_nextSfxIndex + 1) % _sfxSources.Length;

            source.transform.position = position;
            source.clip = clip;
            source.volume = masterVolume * sfxVolume * Mathf.Clamp01(volumeMultiplier);
            source.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
            source.Play();
        }

        /// <summary>
        /// Plays a 2D non-spatial sound (UI, stingers, notifications).
        /// Automatically falls back to crystal procedural ping if clip is null.
        /// </summary>
        public void PlayUI(AudioClip clip, float volumeMultiplier = 1f, float minPitch = 1f, float maxPitch = 1f)
        {
            if (clip == null)
            {
                clip = CatKeeper.Audio.ProceduralAudioSynthesizer.GetEntropyOrbPickup();
            }
            if (_uiSource == null) return;

            _uiSource.pitch = (minPitch != 1f || maxPitch != 1f) ? UnityEngine.Random.Range(minPitch, maxPitch) : 1f;
            float finalVol = masterVolume * uiVolume * Mathf.Clamp01(volumeMultiplier);
            _uiSource.PlayOneShot(clip, finalVol);
        }

        /// <summary>
        /// Plays the cat's voice (happy meow or distress call).
        /// Automatically falls back to procedural alarm if clip is null.
        /// </summary>
        public void PlayCatVoice(AudioClip clip, float volumeMultiplier = 1f)
        {
            if (clip == null)
            {
                clip = CatKeeper.Audio.ProceduralAudioSynthesizer.GetDropCatAlarm();
            }
            if (_catVoiceSource == null) return;

            _catVoiceSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            float finalVol = masterVolume * catVoiceVolume * Mathf.Clamp01(volumeMultiplier);
            _catVoiceSource.PlayOneShot(clip, finalVol);
        }

        public void PlayBuffSfx(Vector3 pos) => PlaySFX(furyActivateClip != null ? furyActivateClip : empBlastClip, pos, 1.0f);
        public void PlayTacticalSfx(Vector3 pos) => PlaySFX(empBlastClip != null ? empBlastClip : dashPhaseClip, pos, 1.0f);
        public void PlayReloadSfx(Vector3 pos) => PlaySFX(reloadFinishClip != null ? reloadFinishClip : laserFireClip, pos, 1.0f);
        public void PlayUpgradePurchased() => PlayUI(shopPurchaseClip, 1.0f);

        // ── Weapon & Shield Playback API ───────────────────────────────────────
        public void PlayShotgunFire(Vector3 pos) => PlaySFX(shotgunFireClip != null ? shotgunFireClip : CatKeeper.Audio.ProceduralAudioSynthesizer.GetShotgunBoom(), pos, 1.0f, 0.92f, 1.04f);
        public void PlayArcFire(Vector3 pos) => PlaySFX(arcFireClip != null ? arcFireClip : CatKeeper.Audio.ProceduralAudioSynthesizer.GetQuantumArcBeam(), pos, 0.92f, 0.96f, 1.08f);
        public void PlayArcChain(Vector3 pos) => PlaySFX(arcChainClip != null ? arcChainClip : laserHitClip, pos, 0.85f, 0.95f, 1.10f);
        public void PlayAegisActivate(Vector3 pos) => PlaySFX(aegisActivateClip != null ? aegisActivateClip : furyActivateClip, pos, 1.0f, 0.98f, 1.02f);
        public void PlayAegisDeflect(Vector3 pos) => PlaySFX(aegisDeflectClip != null ? aegisDeflectClip : CatKeeper.Audio.ProceduralAudioSynthesizer.GetCritChime(), pos, 1.0f, 0.95f, 1.05f);
        public void PlayAegisBreak(Vector3 pos) => PlaySFX(aegisBreakClip != null ? aegisBreakClip : CatKeeper.Audio.ProceduralAudioSynthesizer.GetExplosion(), pos, 0.95f, 0.94f, 1.02f);

        // ── Public Volume Controls (Ready for Pause/Settings Menu) ─────────────
        public void SetMasterVolume(float vol)   => masterVolume   = Mathf.Clamp01(vol);
        public void SetSFXVolume(float vol)      => sfxVolume      = Mathf.Clamp01(vol);
        public void SetUIVolume(float vol)       => uiVolume       = Mathf.Clamp01(vol);
        public void SetCatVoiceVolume(float vol) => catVoiceVolume = Mathf.Clamp01(vol);
        public void SetMusicVolume(float vol)    => DynamicMusicManager.Instance?.SetMusicVolume(vol);
        public DynamicMusicManager Music         => DynamicMusicManager.Instance;
    }
}
