using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using CatKeeper.Animation;

namespace CatKeeper
{
    /// <summary>
    /// BossSingularityColossus — Multi-phase colossus boss encounter (GÓRGONA-09).
    /// Features Super Ground Slam, Plasma Orb Barrages, Phase Transition with Minions,
    /// and the iconic Phase 2 Gravitational Singularity Vortex counterable via the Cat's EMP.
    /// Follows the ai-behavior-trees and damage-health-framework patterns (Zero-GC).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(EnemyHitFeedback))]
    [DisallowMultipleComponent]
    public class BossSingularityColossus : MonoBehaviour, IDamageable
    {
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => bossMaxHealth;
        public float HealthPercent => bossMaxHealth > 0f ? _currentHealth / bossMaxHealth : 0f;
        public bool IsAlive => _currentHealth > 0f && _phase != BossPhase.Dead;
        public bool CanBeDamaged => !_isInvulnerable && _phase != BossPhase.Dead;
        
        public DamageResult TakeDamage(DamageInfo info)
        {
            float amount = info.GetFinalDamage();
            ApplyDamage(amount);
            return new DamageResult { DamageType = info.Type, WasCritical = info.IsCritical, DamageDealt = amount, WasKilled = _currentHealth <= 0f };
        }
        
        public void Kill() { ApplyDamage(9999f); }

        public enum BossPhase
        {
            Intro,
            Phase1_Assault,
            Transitioning,
            Phase2_Singularity,
            Stunned,
            Dead
        }

        [Header("Boss Identity & Stats")]
        [SerializeField] private string bossName = "GÓRGONA-09 // A SINGULARIDADE COLOSSAL";
        [SerializeField] private float bossMaxHealth = 850f;
        [SerializeField] private float bossScale = 1.8f;
        [SerializeField] private int bonusCrystalDrop = 35;

        [Header("Phase 1: Attacks")]
        [SerializeField] private float groundSlamRadius = 6.0f;
        [SerializeField] private float groundSlamDamage = 35f;
        [SerializeField] private float groundSlamCooldown = 5.0f;
        [SerializeField] private float plasmaBarrageCooldown = 4.0f;
        [SerializeField] private float baseWalkSpeed = 1.1f;
        [SerializeField] private float chargeSpeed = 2.1f;
        [SerializeField] private float phase2Speed = 1.5f;

        [Header("Phase 2: Singularity Vortex")]
        [SerializeField] private float vortexRadius = 14.0f;
        [SerializeField] private float vortexPullForce = 5.5f;
        [SerializeField] private float vortexDuration = 4.5f;
        [SerializeField] private float vortexCooldown = 8.0f;
        [SerializeField] private float stunDurationOnEMP = 3.5f;

        [Header("Prefabs & Effects")]
        [SerializeField] private GameObject plasmaOrbPrefab;
        [SerializeField] private GameObject shockwavePrefab;

        private NavMeshAgent _agent;
        private EnemyHealth _health;
        private EnemyHitFeedback _hitFeedback;
        private CharacterAnimationBridge _animBridge;
        private Transform _playerTransform;
        private CatSystem _catSystem;

        private BossPhase _phase = BossPhase.Intro;
        public BossPhase CurrentPhase => _phase;

        private float _currentHealth;
        private bool _isInvulnerable = false;
        private bool _isChannelingVortex = false;

        private float _nextSlamTime;
        private float _nextBarrageTime;
        private float _nextVortexTime;

        private static readonly Collider[] _vortexBuffer = new Collider[16];

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<EnemyHealth>();
            _hitFeedback = GetComponent<EnemyHitFeedback>();
            _animBridge = GetComponentInChildren<CharacterAnimationBridge>();

            // Ensure enemy tag for layer-based targeting and abilities
            if (!gameObject.CompareTag("Enemy"))
            {
                gameObject.tag = "Enemy";
            }

            // Disable standard minion AI if present to prevent destination fighting
            if (TryGetComponent(out EnemyAI standardAI))
            {
                standardAI.enabled = false;
            }

            // Scale the boss visually and for collision
            transform.localScale = Vector3.one * bossScale;
            if (_agent != null)
            {
                _agent.radius = 1.2f;
                _agent.height = 3.2f;
                _agent.speed = baseWalkSpeed;
                _agent.acceleration = 6f;
            }
        }

        public void InitializeBoss(int cycle, float hpMultiplier)
        {
            bossMaxHealth = 850f * hpMultiplier;
            _currentHealth = bossMaxHealth;
            bossName = cycle > 1 ? $"GÓRGONA-09 // CICLO {cycle}" : "GÓRGONA-09 // A SINGULARIDADE COLOSSAL";
            bonusCrystalDrop = 35 + (cycle - 1) * 10;

            _phase = BossPhase.Phase1_Assault;
            _isInvulnerable = false;
            _isChannelingVortex = false;
            _nextSlamTime = Time.time + 3.0f;
            _nextBarrageTime = Time.time + 1.5f;
            _nextVortexTime = Time.time + 4.0f;

            if (_agent != null)
            {
                _agent.isStopped = false;
                _agent.speed = baseWalkSpeed;
                _agent.acceleration = 6f;
            }

            if (GameContext.Instance != null && GameContext.Instance.PlayerTransform != null)
            {
                _playerTransform = GameContext.Instance.PlayerTransform;
            }
            else
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) _playerTransform = player.transform;
            }

            EnsureBossUI();
            if (BossHealthBarUI.Instance != null)
            {
                BossHealthBarUI.Instance.Show(bossName, bossMaxHealth);
            }
        }

        private void Start()
        {
            if (_currentHealth <= 0f)
            {
                _currentHealth = bossMaxHealth;
            }

            if (GameContext.Instance != null && GameContext.Instance.PlayerTransform != null) _playerTransform = GameContext.Instance.PlayerTransform; else { var player = GameObject.FindGameObjectWithTag("Player"); if (player != null) _playerTransform = player.transform; }
            _catSystem = CatSystem.Instance;

            // Ensure Boss Health Bar is active and displayed
            EnsureBossUI();

            _nextSlamTime = Time.time + 3.0f;
            _nextBarrageTime = Time.time + 1.5f;
            _nextVortexTime = Time.time + 4.0f;

            _phase = BossPhase.Phase1_Assault;
        }

        private void EnsureBossUI()
        {
            if (BossHealthBarUI.Instance == null)
            {
                var canvas = FindAnyObjectByType<Canvas>();
                if (canvas != null)
                {
                    GameObject uiGO = new GameObject("BossHealthBarPanel", typeof(BossHealthBarUI));
                    uiGO.transform.SetParent(canvas.transform, false);
                }
            }

            if (BossHealthBarUI.Instance != null)
            {
                BossHealthBarUI.Instance.Show(bossName, bossMaxHealth);
            }
        }

        private void OnEnable()
        {
            CatQuantumAbilities.OnEMPActivated += HandlePlayerEMPActivated;
            _phase = BossPhase.Phase1_Assault;
            _isInvulnerable = false;
            _isChannelingVortex = false;
            if (_agent != null)
            {
                _agent.isStopped = false;
                _agent.speed = baseWalkSpeed;
                _agent.acceleration = 6f;
            }
        }

        private void OnDisable()
        {
            CatQuantumAbilities.OnEMPActivated -= HandlePlayerEMPActivated;
            if (BossHealthBarUI.Instance != null)
            {
                BossHealthBarUI.Instance.Hide();
            }
        }

        private void Update()
        {
            if (_phase == BossPhase.Dead || _phase == BossPhase.Stunned || _phase == BossPhase.Transitioning)
            {
                return;
            }

            if (_playerTransform == null)
            {
                if (GameContext.Instance != null && GameContext.Instance.PlayerTransform != null) _playerTransform = GameContext.Instance.PlayerTransform; else { var player = GameObject.FindGameObjectWithTag("Player"); if (player != null) _playerTransform = player.transform; }
                if (_playerTransform == null) return;
            }

            // Target Tracking
            Vector3 targetPos = _playerTransform.position;
            float distToPlayer = Vector3.Distance(transform.position, targetPos);

            if (_phase == BossPhase.Phase1_Assault)
            {
                HandlePhase1(distToPlayer, targetPos);
            }
            else if (_phase == BossPhase.Phase2_Singularity)
            {
                HandlePhase2(distToPlayer, targetPos);
            }

            if (_animBridge != null && _agent != null)
            {
                float currentSpeed = _agent.isStopped ? 0f : _agent.velocity.magnitude;
                _animBridge.SetMovementSpeed(currentSpeed);
            }
        }

        // ── Phase 1 Combat Logic ───────────────────────────────────────────────
        private void HandlePhase1(float distToPlayer, Vector3 targetPos)
        {
            if (!_agent.isStopped)
            {
                if (chargeSpeed > 0.1f) _agent.speed = chargeSpeed;
                _agent.SetDestination(targetPos);
            }

            // 1. Super Ground Slam
            if (distToPlayer <= groundSlamRadius && Time.time >= _nextSlamTime)
            {
                _nextSlamTime = Time.time + groundSlamCooldown;
                StartCoroutine(CoExecuteSuperGroundSlam());
                return;
            }

            // 2. Plasma Orb Barrage
            if (Time.time >= _nextBarrageTime)
            {
                _nextBarrageTime = Time.time + plasmaBarrageCooldown;
                StartCoroutine(CoFirePlasmaBarrage());
                return;
            }
        }

        // ── Phase 2 Combat Logic ───────────────────────────────────────────────
        private void HandlePhase2(float distToPlayer, Vector3 targetPos)
        {
            if (_isChannelingVortex)
            {
                ApplySingularityVortexForces();
                return;
            }

            if (!_agent.isStopped)
            {
                _agent.SetDestination(targetPos);
            }

            // Channel Singularity Vortex
            if (Time.time >= _nextVortexTime)
            {
                _nextVortexTime = Time.time + vortexCooldown;
                StartCoroutine(CoChannelSingularityVortex());
                return;
            }

            // Slam or Barrage with accelerated cooldowns
            if (distToPlayer <= groundSlamRadius && Time.time >= _nextSlamTime)
            {
                _nextSlamTime = Time.time + (groundSlamCooldown * 0.75f);
                StartCoroutine(CoExecuteSuperGroundSlam());
            }
            else if (Time.time >= _nextBarrageTime)
            {
                _nextBarrageTime = Time.time + (plasmaBarrageCooldown * 0.75f);
                StartCoroutine(CoFirePlasmaBarrage());
            }
        }

        // ── Attacks ───────────────────────────────────────────────────────────
        private IEnumerator CoExecuteSuperGroundSlam()
        {
            _agent.isStopped = true;
            if (_animBridge != null) _animBridge.TriggerAttack();

            // Telegraph: Intense crimson glow
            if (_hitFeedback != null)
            {
                _hitFeedback.TriggerAttackTelegraph(0.65f, new Color(1f, 0.05f, 0.1f, 1f));
            }

            // Slight wind-up elevation
            Vector3 startPos = transform.position;
            float elapsed = 0f;
            while (elapsed < 0.65f)
            {
                elapsed += Time.deltaTime;
                transform.position = startPos + Vector3.up * Mathf.Sin(elapsed / 0.65f * Mathf.PI) * 0.8f;
                yield return null;
            }
            transform.position = startPos;

            // Impact Detonation
            CatSystem.RequestCameraShake(1.1f);

            // Ground Shockwave VFX
            if (shockwavePrefab != null)
            {
                Instantiate(shockwavePrefab, transform.position + Vector3.up * 0.05f, Quaternion.identity);
            }
            else
            {
                GameObject shockGO = new GameObject("BossSlamShockwave", typeof(EMPShockwaveEffect));
                shockGO.transform.position = transform.position + Vector3.up * 0.05f;
                var eff = shockGO.GetComponent<EMPShockwaveEffect>();
                eff.TriggerShockwave(groundSlamRadius);
            }

            // Area Damage & Knockback
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, groundSlamRadius, _vortexBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _vortexBuffer[i];
                if (col.CompareTag("Player"))
                {
                    var pc = col.GetComponent<PlayerController>();
                    if (pc != null)
                    {
                        Vector3 knockDir = (col.transform.position - transform.position).normalized;
                        knockDir.y = 0f;
                        pc.PerformDash(knockDir, 4.5f, 0.25f);
                    }

                    if (_catSystem != null)
                    {
                        _catSystem.TakeStabilityDamage(groundSlamDamage);
                    }
                }
            }

            yield return new WaitForSeconds(0.4f);
            _agent.isStopped = false;
        }

        private IEnumerator CoFirePlasmaBarrage()
        {
            _agent.isStopped = true;
            if (_animBridge != null) _animBridge.TriggerAttack();

            // Telegraph
            if (_hitFeedback != null)
            {
                _hitFeedback.TriggerAttackTelegraph(0.4f, new Color(0.8f, 0.1f, 1f, 1f));
            }
            yield return new WaitForSeconds(0.4f);

            Vector3 aimDir = (_playerTransform.position - transform.position);
            aimDir.y = 0f;
            aimDir.Normalize();

            // Fire 3 orbs in 25-degree spread
            float[] spreadAngles = { -14f, 0f, 14f };
            Vector3 spawnOrigin = transform.position + Vector3.up * 1.5f + aimDir * 1.2f;

            for (int i = 0; i < spreadAngles.Length; i++)
            {
                Quaternion rot = Quaternion.Euler(0f, spreadAngles[i], 0f);
                Vector3 shotDir = rot * aimDir;

                GameObject orb = null;
                const string POOL_KEY_PLASMA_ORB = "Boss_PlasmaOrb";
                if (plasmaOrbPrefab != null)
                {
                    if (CatKeeperPoolManager.Instance != null)
                    {
                        if (!CatKeeperPoolManager.Instance.HasPool(POOL_KEY_PLASMA_ORB))
                        {
                            CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_PLASMA_ORB, plasmaOrbPrefab, 16, 32);
                        }
                        orb = CatKeeperPoolManager.Instance.Get(POOL_KEY_PLASMA_ORB, spawnOrigin, Quaternion.identity);
                    }
                    if (orb == null) orb = Instantiate(plasmaOrbPrefab, spawnOrigin, Quaternion.identity);
                }
                else
                {
                    if (CatKeeperPoolManager.Instance != null && CatKeeperPoolManager.Instance.HasPool(POOL_KEY_PLASMA_ORB))
                    {
                        orb = CatKeeperPoolManager.Instance.Get(POOL_KEY_PLASMA_ORB, spawnOrigin, Quaternion.identity);
                    }
                    else
                    {
                        orb = new GameObject("ProceduralPlasmaOrb", typeof(PlasmaOrbProjectile));
                        if (CatKeeperPoolManager.Instance != null)
                        {
                            CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_PLASMA_ORB, orb, 16, 32);
                            Destroy(orb);
                            orb = CatKeeperPoolManager.Instance.Get(POOL_KEY_PLASMA_ORB, spawnOrigin, Quaternion.identity);
                        }
                    }
                }

                var proj = orb != null ? orb.GetComponent<PlasmaOrbProjectile>() : null;
                if (proj != null)
                {
                    proj.Launch(spawnOrigin, shotDir);
                }

                yield return new WaitForSeconds(0.08f);
            }

            yield return new WaitForSeconds(0.3f);
            _agent.isStopped = false;
        }

        // ── Phase 2 Singularity Vortex ────────────────────────────────────────
        private IEnumerator CoChannelSingularityVortex()
        {
            _isChannelingVortex = true;
            _agent.isStopped = true;

            // Spawn visual vortex indicator
            GameObject vortexVFX = new GameObject("SingularityVortexAura", typeof(EMPShockwaveEffect));
            vortexVFX.transform.position = transform.position + Vector3.up * 0.1f;
            var shock = vortexVFX.GetComponent<EMPShockwaveEffect>();
            shock.TriggerShockwave(vortexRadius);

            float elapsed = 0f;
            while (elapsed < vortexDuration && _isChannelingVortex)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            _isChannelingVortex = false;
            _agent.isStopped = false;
        }

        private void ApplySingularityVortexForces()
        {
            Vector3 center = transform.position;

            // Pull Player
            if (_playerTransform != null)
            {
                Vector3 toBoss = (center - _playerTransform.position);
                toBoss.y = 0f;
                float dist = toBoss.magnitude;
                if (dist < vortexRadius && dist > 1.5f)
                {
                    _playerTransform.position += toBoss.normalized * vortexPullForce * Time.deltaTime;
                }
            }

            // Pull Cat if dropped on floor/pedestal
            if (_catSystem != null && !_catSystem.IsHeld && _catSystem.CatWorldTransform != null)
            {
                Transform catTrans = _catSystem.CatWorldTransform;
                Vector3 toBoss = (center - catTrans.position);
                toBoss.y = 0f;
                float dist = toBoss.magnitude;
                if (dist < vortexRadius && dist > 1.2f)
                {
                    catTrans.position += toBoss.normalized * (vortexPullForce * 0.65f) * Time.deltaTime;
                }
            }
        }

        // ── EMP Interruption Tactic ───────────────────────────────────────────
        private void HandlePlayerEMPActivated()
        {
            if (_phase == BossPhase.Dead) return;

            float distToPlayer = _playerTransform != null ? Vector3.Distance(transform.position, _playerTransform.position) : 999f;

            // If player detonates EMP near the boss during Vortex or Phase 2, break vortex and STUN!
            if (distToPlayer <= 7.5f)
            {
                if (_isChannelingVortex || _phase == BossPhase.Phase2_Singularity)
                {
                    Debug.Log("<color=cyan>[BossSingularityColossus]</color> EMP Overloaded the Singularity Vortex! Boss Stunned!");
                    StopAllCoroutines();
                    StartCoroutine(CoStunBoss(stunDurationOnEMP));
                }
            }
        }

        private IEnumerator CoStunBoss(float duration)
        {
            _isChannelingVortex = false;
            _phase = BossPhase.Stunned;
            _agent.isStopped = true;

            // Blue electrical sparks
            if (_hitFeedback != null)
            {
                _hitFeedback.TriggerAttackTelegraph(duration, new Color(0.1f, 0.9f, 1f, 1f));
            }

            yield return new WaitForSeconds(duration);

            _agent.isStopped = false;
            _phase = (_currentHealth <= bossMaxHealth * 0.5f) ? BossPhase.Phase2_Singularity : BossPhase.Phase1_Assault;
        }

        // ── Damage & Phase Transitions ────────────────────────────────────────
        public void ApplyDamage(float amount)
        {
            if (_phase == BossPhase.Dead || _isInvulnerable) return;

            _currentHealth -= amount;
            if (_animBridge != null) _animBridge.TriggerDamage();

            if (BossHealthBarUI.Instance != null)
            {
                BossHealthBarUI.Instance.UpdateHealth(_currentHealth, bossMaxHealth);
            }

            // Check Phase 2 Transition
            if (_phase == BossPhase.Phase1_Assault && _currentHealth <= bossMaxHealth * 0.5f)
            {
                StartCoroutine(CoTriggerPhaseTransition());
                return;
            }

            if (_currentHealth <= 0f)
            {
                StartCoroutine(CoExecuteBossDeath());
            }
        }

        private IEnumerator CoTriggerPhaseTransition()
        {
            _phase = BossPhase.Transitioning;
            _isInvulnerable = true;
            _agent.isStopped = true;

            CatSystem.RequestCameraShake(1.3f);

            // Audio & Music escalation
            if (DynamicMusicManager.Instance != null)
            {
                DynamicMusicManager.Instance.TransitionTo(DynamicMusicManager.MusicState.Fury, 0.6f);
            }

            // Spawn Minion escort
            SpawnMinionEscort();

            yield return new WaitForSeconds(2.0f);

            _isInvulnerable = false;
            _agent.isStopped = false;
            _agent.speed = phase2Speed; // Faster in Phase 2 (1.5f)
            _phase = BossPhase.Phase2_Singularity;
        }

        private void SpawnMinionEscort()
        {
            var waveMgr = WaveManager.Instance;
            if (waveMgr == null) return;

            // Spawn 2 wolves and 2 voidlings flanking the boss
            Vector3 center = transform.position;
            Vector3[] offsets = { new Vector3(-3.5f, 0f, 2f), new Vector3(3.5f, 0f, 2f), new Vector3(-2.5f, 0f, -3f), new Vector3(2.5f, 0f, -3f) };

            for (int i = 0; i < offsets.Length; i++)
            {
                string key = (i < 2) ? "Enemy_wolf" : "Enemy_void";
                if (ObjectPooler.Instance != null)
                {
                    Vector3 spawnPos = center + offsets[i];
                    GameObject minion = ObjectPooler.Instance.Get(key, spawnPos, Quaternion.identity);
                    if (minion != null)
                    {
                        if (minion.TryGetComponent(out EnemyAI ai)) ai.Cleanup();
                        if (minion.TryGetComponent(out EnemyHealth health)) health.Revive(spawnPos, 1.35f);
                    }
                }
            }
        }

        // ── Boss Death & Rewards ──────────────────────────────────────────────
        private IEnumerator CoExecuteBossDeath()
        {
            _phase = BossPhase.Dead;
            _agent.isStopped = true;
            _isChannelingVortex = false;
            if (_animBridge != null) _animBridge.TriggerDeath();

            // Hitstop: Dramatic Slow Motion
            Time.timeScale = 0.2f;
            CatSystem.RequestCameraShake(1.4f);

            if (BossHealthBarUI.Instance != null)
            {
                BossHealthBarUI.Instance.Hide();
            }

            yield return new WaitForSecondsRealtime(0.75f);
            Time.timeScale = 1.0f;

            // Fountain of bonus data crystals
            SpawnBonusFragments();

            if (TryGetComponent(out BossLootDropper dropper))
            {
                dropper.DropBossLoot(transform.position);
            }

            // Notify death through standard health lifecycle
            if (_health != null)
            {
                _health.ForceDie();
            }
            else
            {
                Destroy(gameObject, 0.1f);
            }
        }

        private void SpawnBonusFragments()
        {
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            for (int i = 0; i < bonusCrystalDrop; i++)
            {
                float angle = (i / (float)bonusCrystalDrop) * Mathf.PI * 2f;
                float radius = Random.Range(1.8f, 5.5f);
                Vector3 dropPos = origin + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

                if (ObjectPooler.Instance != null)
                {
                    ObjectPooler.Instance.Get("DataFragment", dropPos, Quaternion.identity);
                }
            }
        }
    }
}
