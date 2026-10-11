using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// CatQuantumAbilities — Central orchestrator for the Quantum Cat's active and passive combat abilities:
    /// 1. EMP Shockwave (Purr Blast): 6m AOE stun (2.5s) & knockback while held.
    /// 2. Dash Phasing: Rapid evasive displacement with quantum trail when held at >= 70% stability.
    /// 3. Tactical Drop Field: 3.5m temporal slow dome deployed when releasing the cat.
    /// </summary>
    [DisallowMultipleComponent]
    public class CatQuantumAbilities : MonoBehaviour
    {
        public static CatQuantumAbilities Instance { get; private set; }

        // ── Inspector: EMP Shockwave ──────────────────────────────────────────
        [Header("EMP Shockwave (Purr Blast)")]
        [SerializeField] private float _empCooldown = 8.0f;
        [SerializeField] private float _empRadius = 6.0f;
        [SerializeField] private float _empStunDuration = 2.5f;
        [SerializeField] private float _empKnockbackForce = 3.8f;
        [SerializeField] private float _empDamage = 15f;
        [SerializeField] private GameObject _empVFXPrefab;
        [SerializeField] private AudioClip _empSFX;

        // ── Inspector: Dash Phasing ───────────────────────────────────────────
        [Header("Dash Phasing")]
        [SerializeField] private float _dashCooldown = 3.5f;
        [SerializeField] private float _minStabilityPercent = 0.70f;
        [SerializeField] private float _dashDistance = 5.2f;
        [SerializeField] private float _dashDuration = 0.20f;
        [SerializeField] private AudioClip _dashSFX;

        // ── Inspector: Tactical Drop Field ────────────────────────────────────
        [Header("Tactical Drop Field")]
        [SerializeField] private float _dropFieldCooldown = 10.0f;
        [SerializeField] private GameObject _dropFieldPrefab;
        [SerializeField] private AudioClip _dropFieldSFX;

        // ── Events ────────────────────────────────────────────────────────────
        public static event Action<float> OnEMPCooldownTick;      // (remaining fraction 0..1)
        public static event Action<float> OnDashCooldownTick;     // (remaining fraction 0..1)
        public static event Action        OnEMPActivated;
        public static event Action        OnDashActivated;
        public static event Action<Vector3> OnDropFieldActivated;

        // ── Runtime Timers & State ────────────────────────────────────────────
        private float _nextEmpReadyTime;
        private float _nextDashReadyTime;
        private float _nextDropFieldReadyTime;

        private PlayerController _playerController;
        private CatSystem _catSystem;
        private AudioSource _audioSource;

        private readonly Collider[] _hitBuffer = new Collider[32];

        // ── Public Properties for UI ──────────────────────────────────────────
        public float EMPCooldownProgress => Mathf.Clamp01((_nextEmpReadyTime - Time.time) / _empCooldown);
        public float DashCooldownProgress => Mathf.Clamp01((_nextDashReadyTime - Time.time) / _dashCooldown);

        public bool CanUseEMP => _catSystem != null && _catSystem.IsHeld && Time.time >= _nextEmpReadyTime;

        public bool CanUseDash
        {
            get
            {
                if (_playerController == null || _playerController.IsDashing) return false;
                if (Time.time < _nextDashReadyTime) return false;

                // If carrying the cat, check stability requirement
                if (_catSystem != null && _catSystem.IsHeld)
                {
                    float stabilityFrac = _catSystem.MaxStability > 0
                        ? _catSystem.CurrentStability / _catSystem.MaxStability
                        : 1f;

                    if (stabilityFrac < _minStabilityPercent) return false;
                }

                return true;
            }
        }

        // ── Unity Lifecycle ───────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _playerController = GetComponent<PlayerController>();
            if (_playerController == null) _playerController = FindAnyObjectByType<PlayerController>();

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
        }

        private void OnEnable()
        {
            _catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindAnyObjectByType<CatSystem>();
            CatSystem.OnCatStateChanged += HandleCatStateChanged;
        }

        private void OnDisable()
        {
            CatSystem.OnCatStateChanged -= HandleCatStateChanged;
        }

        private void Update()
        {
            // Update cooldown tickers for UI
            float empFrac = Mathf.Clamp01((_nextEmpReadyTime - Time.time) / _empCooldown);
            OnEMPCooldownTick?.Invoke(empFrac);

            float dashFrac = Mathf.Clamp01((_nextDashReadyTime - Time.time) / _dashCooldown);
            OnDashCooldownTick?.Invoke(dashFrac);
        }

        // ── 1. EMP Shockwave (Active Ability) ──────────────────────────────────
        public bool TryTriggerEMP()
        {
            if (!CanUseEMP) return false;

            _nextEmpReadyTime = Time.time + _empCooldown;

            Vector3 center = transform.position;

            // Zero-GC OverlapSphereNonAlloc
            int hitCount = Physics.OverlapSphereNonAlloc(center, _empRadius, _hitBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null) continue;

                if (col.CompareTag("Enemy") || col.GetComponent<EnemyAI>() != null)
                {
                    var enemyAI = col.GetComponent<EnemyAI>();
                    if (enemyAI != null)
                    {
                        enemyAI.ApplyStun(_empStunDuration);

                        Vector3 knockbackDir = (col.transform.position - center);
                        knockbackDir.y = 0f;
                        if (knockbackDir.sqrMagnitude < 0.01f) knockbackDir = col.transform.forward;
                        knockbackDir.Normalize();

                        enemyAI.ApplyKnockback(knockbackDir, _empKnockbackForce);
                    }

                    var damageable = col.GetComponent<IDamageable>();
                    if (damageable != null && _empDamage > 0f)
                    {
                        damageable.TakeDamage(new DamageInfo(_empDamage));
                    }
                }
            }

            // VFX & Camera Feedback
            Vector3 spawnPos = center + Vector3.up * 0.05f;
            if (_empVFXPrefab != null)
            {
                GameObject vfx = Instantiate(_empVFXPrefab, spawnPos, Quaternion.identity);
                var shockwave = vfx.GetComponent<EMPShockwaveEffect>();
                if (shockwave == null)
                {
                    shockwave = vfx.AddComponent<EMPShockwaveEffect>();
                }
                shockwave.TriggerShockwave(_empRadius);
                Destroy(vfx, 2.0f);
            }
            else
            {
                GameObject shockwaveGO = new GameObject("ProceduralEMPShockwave", typeof(EMPShockwaveEffect));
                shockwaveGO.transform.position = spawnPos;
                var shockwave = shockwaveGO.GetComponent<EMPShockwaveEffect>();
                shockwave.TriggerShockwave(_empRadius);
            }

            CatSystem.RequestCameraShake(0.65f);

            if (_empSFX != null && _audioSource != null)
                _audioSource.PlayOneShot(_empSFX);

            OnEMPActivated?.Invoke();
            Debug.Log("[CatQuantumAbilities] EMP Shockwave detonated!");
            return true;
        }

        // ── 2. Dash Phasing (Tactical Evasion) ─────────────────────────────────
        public bool TryTriggerDash()
        {
            if (!CanUseDash) return false;

            float cd = _dashCooldown;
            if (_catSystem != null && _catSystem.IsHeld && _catSystem.CurrentArchetype != null)
            {
                cd *= _catSystem.CurrentArchetype.DashCooldownMultiplier;
            }
            _nextDashReadyTime = Time.time + cd;

            Vector3 dashDir = _playerController != null && _playerController.moveInput.sqrMagnitude > 0.01f
                ? new Vector3(_playerController.moveInput.x, 0f, _playerController.moveInput.y).normalized
                : transform.forward;

            if (_playerController != null)
            {
                _playerController.PerformDash(dashDir, _dashDistance, _dashDuration);
            }

            if (_dashSFX != null && _audioSource != null)
                _audioSource.PlayOneShot(_dashSFX);

            OnDashActivated?.Invoke();
            Debug.Log("[CatQuantumAbilities] Dash Phasing executed!");
            return true;
        }

        // ── 3. Tactical Drop Field (Passive on Drop) ──────────────────────────
        private void HandleCatStateChanged(CatSystem.CatState newState)
        {
            if (newState == CatSystem.CatState.Dropped)
            {
                if (Time.time < _nextDropFieldReadyTime) return;
                _nextDropFieldReadyTime = Time.time + _dropFieldCooldown;

                Vector3 dropPos = transform.position;
                if (_catSystem != null && _catSystem.CatWorldTransform != null)
                {
                    dropPos = _catSystem.CatWorldTransform.position;
                }

                if (_dropFieldPrefab != null)
                {
                    Vector3 fieldPos = dropPos;
                    fieldPos.y = Mathf.Max(0.1f, fieldPos.y);
                    Instantiate(_dropFieldPrefab, fieldPos, Quaternion.identity);
                    OnDropFieldActivated?.Invoke(fieldPos);
                }

                if (_dropFieldSFX != null && _audioSource != null)
                    _audioSource.PlayOneShot(_dropFieldSFX);

                Debug.Log($"[CatQuantumAbilities] Tactical Drop Field deployed at {dropPos}!");
            }
        }
    }
}
