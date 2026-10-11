// ═══════════════════════════════════════════════════════════════════════════
// EnemyAI.cs  — Tactical Archetypes & Deterministic Navigation Edition
// Attach : Enemy prefab root (same GO as NavMeshAgent + EnemyHealth).
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.AI;
using VContainer;
using CatKeeper.Core;

namespace CatKeeper
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyAI : MonoBehaviour, IPoolable, IMicroGravityTarget
    {
        // ── Explicit State Machine (Pilar 4) ──────────────────────────────────
        public enum EnemyStateType
        {
            ChasePedestal,
            StealCat,
            EscapeWithCat,
            StunnedByEMP,
            SlowedByStasis,
            DriftingInVacuum,
            KamikazeCountdown,
            Dying
        }

        public enum EnemyArchetype 
        { 
            Voidling, 
            Wolf, 
            Titan,
            ShadowStrider,
            Snatcher,
            EchoShard
        }

        public static readonly System.Collections.Generic.List<EnemyAI> ActiveEnemies = new System.Collections.Generic.List<EnemyAI>(32);

        public static event System.Action<Vector3> OnEnemyTelegraphed;
        public static event System.Action<Vector3> OnTitanSlamHit;
        public static event System.Action<Vector3> OnWolfAggro;
        public static event System.Action<Vector3> OnEchoShardWarning;
        public static event System.Action<Vector3> OnEchoShardDetonated;

        public EnemyArchetype Archetype => archetype;
        public bool IsCarryingCat => _isCarryingCat;
        public EnemyStateType CurrentState => _currentState;

        // ── Inspector ─────────────────────────────────────────────────────────
        [Header("Data-Driven Config (Pilar 2)")]
        [SerializeField] private EnemyDataSO enemyData;

        [Header("Archetype & Telegraphing")]
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.Voidling;
        [SerializeField] private float telegraphTime = 0.35f;
        [SerializeField] private float titanSlamRadius = 3.2f;

        [Header("Kamikaze (EchoShard) Settings")]
        [SerializeField] private float kamikazeCriticalRadius = 2.5f;
        [SerializeField] private float kamikazeCountdownDuration = 1.2f;
        [SerializeField] private float kamikazeExplosionRadius = 4.5f;
        [SerializeField] private float kamikazeExplosionDamage = 25f;
        [SerializeField] private float kamikazeKnockbackForce = 6.5f;

        [Header("Flanker (ShadowStrider) Settings")]
        [SerializeField] private float shadowStriderSprintSpeed = 5.6f;
        [SerializeField] private float shadowStriderZigZagFreq = 7.5f;
        [SerializeField] private float shadowStriderZigZagAmp = 3.6f;

        [Header("Movement")]
        [SerializeField] private float chaseCatSpeed  = 3.8f;
        [SerializeField] private float escapeSpeed    = 3.6f;

        [Header("Capture")]
        [SerializeField] private float grabRadius     = 2.2f;
        [SerializeField] private float escapeBoundary = 22f;

        [Header("Combat / Melee Attack")]
        [Tooltip("Distance at which this enemy can hit the player.")]
        [SerializeField] private float attackRange = 1.6f;
        [Tooltip("Stability damage dealt to the anchor per attack.")]
        [SerializeField] private float attackDamage = 10f;
        [Tooltip("Cooldown time between attacks in seconds.")]
        [SerializeField] private float attackInterval = 1.2f;
        [Tooltip("Camera shake intensity triggered on hit.")]
        [SerializeField] private float attackShakeIntensity = 0.85f;

        [Header("Navigation")]
        [SerializeField] private float destinationUpdateInterval = 0.2f;   // throttle SetDestination

        [Header("Visuals")]
        [SerializeField] private GameObject carriedCatVisual;

        // ── Cached References (set once in OnEnable) ──────────────────────────
        private NavMeshAgent     _agent;
        private CatSystem        _catSystem;
        private Transform        _playerTransform;
        private EnemyHitFeedback _hitFeedback;
        private Vector3          _originalEnemyScale = Vector3.one;

        private IMapAnchors _mapAnchors;
        private ICatSystem _injectedCatSystem;

        [Inject]
        public void Construct(IMapAnchors mapAnchors, ICatSystem injectedCatSystem = null)
        {
            _mapAnchors = mapAnchors;
            _injectedCatSystem = injectedCatSystem;
        }

        // ── Runtime State ─────────────────────────────────────────────────────
        private EnemyStateType _currentState = EnemyStateType.ChasePedestal;
        private bool  _isCarryingCat;
        private bool  _isAttacking;
        private float _nextDodgeTime;

        // Throttle timers — avoids SetDestination every frame
        private float _nextDestinationTime;
        private float _nextAttackTime;

        // Precomputed squared boundary — eliminates Sqrt in escape check
        private float _escapeBoundarySqr;

        // Crowd Control State
        private bool  _isStunned;
        private float _stunEndTime;
        private float _slowMultiplier = 1f;
        private float _slowEndTime;

        // Aggro Shift (Quantum Toss)
        private bool    _isDistracted;
        private float   _distractionEndTime;
        private Vector3 _distractionPoint;

        // Kamikaze Coroutine & Buffer
        private Coroutine _detonationCoroutine;
        private static readonly Collider[] _explosionHitBuffer = new Collider[16];

        // Microgravity (Vacuum) State
        private bool _isInMicroGravity;
        public bool IsInMicroGravity => _isInMicroGravity;

        private CatKeeper.Animation.CharacterAnimationBridge _animBridge;

        // ── Unity ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            TryGetComponent(out _agent);
            TryGetComponent(out _hitFeedback);
            TryGetComponent(out _animBridge);
            if (_animBridge == null) _animBridge = GetComponentInChildren<CatKeeper.Animation.CharacterAnimationBridge>();

            _originalEnemyScale = transform.localScale;

            ApplyEnemyDataSO();

            if (archetype == EnemyArchetype.Titan && telegraphTime < 0.5f)
                telegraphTime = 0.6f;

            if (archetype == EnemyArchetype.ShadowStrider && chaseCatSpeed <= 3.8f)
                chaseCatSpeed = 4.8f;

            if (archetype == EnemyArchetype.EchoShard && chaseCatSpeed <= 3.8f)
                chaseCatSpeed = 4.4f;

            // Precompute to avoid per-frame multiply in Update
            _escapeBoundarySqr = escapeBoundary * escapeBoundary;
        }

        private void ApplyEnemyDataSO()
        {
            if (enemyData == null) return;
            archetype = enemyData.archetype;
            chaseCatSpeed = enemyData.moveSpeed;
            escapeSpeed = enemyData.escapeSpeed;
            grabRadius = enemyData.grabRadius;
            attackDamage = enemyData.attackDamage;
            attackRange = enemyData.attackRange;
            attackInterval = enemyData.attackInterval;
            telegraphTime = enemyData.telegraphTime;
        }

        private int _activeEnemyIndex = -1;

        private void RegisterToActiveList()
        {
            if (_activeEnemyIndex >= 0 && _activeEnemyIndex < ActiveEnemies.Count && ActiveEnemies[_activeEnemyIndex] == this)
                return;

            _activeEnemyIndex = ActiveEnemies.Count;
            ActiveEnemies.Add(this);
        }

        private void UnregisterFromActiveList()
        {
            if (_activeEnemyIndex < 0 || _activeEnemyIndex >= ActiveEnemies.Count)
                return;

            int lastIndex = ActiveEnemies.Count - 1;
            if (_activeEnemyIndex != lastIndex)
            {
                EnemyAI lastEnemy = ActiveEnemies[lastIndex];
                ActiveEnemies[_activeEnemyIndex] = lastEnemy;
                if (lastEnemy != null)
                    lastEnemy._activeEnemyIndex = _activeEnemyIndex;
            }

            ActiveEnemies.RemoveAt(lastIndex);
            _activeEnemyIndex = -1;
        }

        public void OnSpawn()
        {
            ResetAIState();
            ChangeState(EnemyStateType.ChasePedestal);
            RegisterToActiveList();
        }

        public void OnDespawn()
        {
            Cleanup();
            UnregisterFromActiveList();
        }

        private void OnEnable()
        {
            RegisterToActiveList();

            CatTossController.OnCatLanded += HandleCatTossLanded;
            GameEvents.OnCatLanded += HandleCatTossLanded;

            if (_mapAnchors != null)
                _playerTransform = _mapAnchors.ActivePlayer;
            else
                _playerTransform = GameObject.FindWithTag("Player")?.transform;

            _catSystem = (_injectedCatSystem as CatSystem) ?? CatSystem.Instance;

            // Reset state for this pool cycle
            ResetAIState();
        }

        private void OnDisable()
        {
            UnregisterFromActiveList();

            CatTossController.OnCatLanded -= HandleCatTossLanded;
            GameEvents.OnCatLanded -= HandleCatTossLanded;

            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                _agent.ResetPath();
        }

        private void OnDestroy()
        {
            UnregisterFromActiveList();

            CatTossController.OnCatLanded -= HandleCatTossLanded;
            GameEvents.OnCatLanded -= HandleCatTossLanded;
        }

        private void HandleCatTossLanded(Vector3 landingPoint)
        {
            if (_isCarryingCat || _currentState == EnemyStateType.Dying || _currentState == EnemyStateType.DriftingInVacuum)
                return;

            Vector3 diff = landingPoint - transform.position;
            diff.y = 0f;
            if (diff.sqrMagnitude <= 14f * 14f)
            {
                _isDistracted = true;
                _distractionEndTime = Time.time + UnityEngine.Random.Range(3.5f, 4.5f);
                _distractionPoint = landingPoint;

                if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                {
                    _agent.SetDestination(_distractionPoint);
                    _nextDestinationTime = Time.time + 0.5f;
                }
            }
        }

        /// <summary>
        /// Explicit zero-allocation state transition method.
        /// </summary>
        public void ChangeState(EnemyStateType newState)
        {
            if (_currentState == newState) return;
            _currentState = newState;

            switch (newState)
            {
                case EnemyStateType.ChasePedestal:
                    if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                        _agent.isStopped = false;
                    break;

                case EnemyStateType.StealCat:
                    ExecuteStealCat();
                    break;

                case EnemyStateType.EscapeWithCat:
                    if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                        _agent.isStopped = false;
                    break;

                case EnemyStateType.StunnedByEMP:
                    if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                    {
                        _agent.isStopped = true;
                        _agent.velocity = Vector3.zero;
                    }
                    break;

                case EnemyStateType.SlowedByStasis:
                    if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                    {
                        _agent.speed = (_isCarryingCat ? escapeSpeed : chaseCatSpeed) * _slowMultiplier;
                    }
                    break;

                case EnemyStateType.DriftingInVacuum:
                    if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                    {
                        _agent.isStopped = true;
                        _agent.ResetPath();
                    }
                    if (_agent != null) _agent.enabled = false;
                    break;

                case EnemyStateType.KamikazeCountdown:
                    if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                    {
                        _agent.isStopped = true;
                        _agent.velocity = Vector3.zero;
                    }
                    break;

                case EnemyStateType.Dying:
                    _animBridge?.TriggerDeath();
                    Cleanup();
                    break;
            }
        }

        private void Update()
        {
            if (_currentState == EnemyStateType.DriftingInVacuum || 
                _currentState == EnemyStateType.Dying ||
                _currentState == EnemyStateType.KamikazeCountdown)
                return;

            // ── Deterministic guard ──────────────────────────────────────────
            if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return;

            if (_animBridge != null)
            {
                _animBridge.SetMovementSpeed(_agent.velocity.magnitude);
            }

            if (_catSystem == null)
            {
                _catSystem = CatSystem.Instance;
                if (_catSystem == null) return;
            }

            if (_playerTransform == null)
            {
                _playerTransform = GameObject.FindWithTag("Player")?.transform;
            }

            switch (_currentState)
            {
                case EnemyStateType.ChasePedestal:
                    UpdateChasePedestal();
                    break;

                case EnemyStateType.StealCat:
                    break;

                case EnemyStateType.EscapeWithCat:
                    UpdateEscapeWithCat();
                    break;

                case EnemyStateType.StunnedByEMP:
                    UpdateStunnedByEMP();
                    break;

                case EnemyStateType.SlowedByStasis:
                    UpdateSlowedByStasis();
                    break;

                case EnemyStateType.DriftingInVacuum:
                case EnemyStateType.KamikazeCountdown:
                case EnemyStateType.Dying:
                    break;
            }
        }

        private void UpdateChasePedestal()
        {
            _agent.speed = chaseCatSpeed;
            bool shouldUpdateDestination = Time.time >= _nextDestinationTime;

            // ── Aggro Shift from Quantum Toss Landing ─────────────────────────
            if (_isDistracted)
            {
                if (Time.time < _distractionEndTime)
                {
                    if (shouldUpdateDestination && _agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                    {
                        _agent.SetDestination(_distractionPoint);
                        _nextDestinationTime = Time.time + destinationUpdateInterval;
                    }
                    return;
                }
                else
                {
                    _isDistracted = false;
                }
            }

            // ── Target Selection ──────────────────────────────────────────────
            Transform target = null;
            if (_catSystem.State == CatSystem.CatState.Dropped &&
                _catSystem.CatWorldTransform != null &&
                _catSystem.CatWorldTransform.gameObject.activeInHierarchy &&
                Vector3.Distance(_catSystem.CatWorldTransform.position, _catSystem.PedestalAnchor != null ? _catSystem.PedestalAnchor.position : Vector3.zero) > 3.0f)
            {
                target = _catSystem.CatWorldTransform;
            }
            else
            {
                target = _playerTransform;
            }

            // ── Archetype 1: EchoShard (Disruptor Kamikaze) Proximity Check ──
            if (archetype == EnemyArchetype.EchoShard)
            {
                Transform kamikazeTarget = _playerTransform;
                if (_catSystem != null && _catSystem.State == CatSystem.CatState.Dropped &&
                    _catSystem.CatWorldTransform != null && _catSystem.CatWorldTransform.gameObject.activeInHierarchy)
                {
                    float distToCatSqr = (_catSystem.CatWorldTransform.position - transform.position).sqrMagnitude;
                    float distToPlayerSqr = _playerTransform != null ? (_playerTransform.position - transform.position).sqrMagnitude : float.MaxValue;
                    if (distToCatSqr < distToPlayerSqr)
                    {
                        kamikazeTarget = _catSystem.CatWorldTransform;
                    }
                }

                if (kamikazeTarget != null)
                {
                    Vector3 diff = kamikazeTarget.position - transform.position;
                    diff.y = 0f;
                    if (diff.sqrMagnitude <= kamikazeCriticalRadius * kamikazeCriticalRadius)
                    {
                        StartKamikazeCountdown();
                        return;
                    }
                }
            }

            // ── Pathfinding & Navigation ──────────────────────────────────────
            if (target != null && shouldUpdateDestination)
            {
                Vector3 dest = target.position;

                // Wolf archetype: flanking arc offset
                if (archetype == EnemyArchetype.Wolf)
                {
                    Vector3 dirToTarget = (target.position - transform.position).normalized;
                    Vector3 perp = Vector3.Cross(dirToTarget, Vector3.up);
                    float flankOffset = Mathf.Sin(Time.time * 3.5f + (float)GetInstanceID()) * 2.5f;
                    dest += perp * flankOffset;
                }
                // Archetype 2: ShadowStrider (Flanqueador Evasivo)
                else if (archetype == EnemyArchetype.ShadowStrider)
                {
                    if (_playerTransform != null)
                    {
                        Vector3 toEnemy = (transform.position - _playerTransform.position).normalized;
                        toEnemy.y = 0f;
                        float lookDot = Vector3.Dot(_playerTransform.forward, toEnemy);

                        if (lookDot > 0.30f)
                        {
                            // Player is looking towards ShadowStrider: evasive flank in zig-zag
                            Vector3 lateral = Vector3.Cross(toEnemy, Vector3.up);
                            float zig = Mathf.Sin(Time.time * shadowStriderZigZagFreq + (float)GetInstanceID()) * shadowStriderZigZagAmp;
                            dest += lateral * zig;
                            _agent.speed = chaseCatSpeed;
                        }
                        else
                        {
                            // Player is looking away: sprint ambush directly at pedestal / target
                            _agent.speed = shadowStriderSprintSpeed;
                        }
                    }
                }

                _agent.SetDestination(dest);
                _nextDestinationTime = Time.time + destinationUpdateInterval;
            }

            // ── Melee check (Non-Kamikaze) ───────────────────────────────────
            if (archetype != EnemyArchetype.EchoShard && _playerTransform != null)
            {
                Vector3 toPlayer = _playerTransform.position - transform.position;
                toPlayer.y = 0f;
                float playerDistSqr = toPlayer.sqrMagnitude;

                if (target == _playerTransform || playerDistSqr <= attackRange * attackRange)
                {
                    if (playerDistSqr <= attackRange * attackRange)
                        AttemptAttackPlayer();
                }
            }

            // ── Grab check (EchoShard never steals) ───────────────────────────
            if (archetype != EnemyArchetype.EchoShard &&
                _catSystem.State == CatSystem.CatState.Dropped &&
                _catSystem.CatWorldTransform != null &&
                target == _catSystem.CatWorldTransform &&
                Vector3.Distance(_catSystem.CatWorldTransform.position, _catSystem.PedestalAnchor != null ? _catSystem.PedestalAnchor.position : Vector3.zero) > 3.0f)
            {
                Vector3 toCat = target.position - transform.position;
                toCat.y = 0f;
                float catDistSqr = toCat.sqrMagnitude;
                if (catDistSqr <= grabRadius * grabRadius)
                {
                    ChangeState(EnemyStateType.StealCat);
                }
            }
        }

        // ── Kamikaze Detonation Lifecycle (EchoShard) ────────────────────────
        private void StartKamikazeCountdown()
        {
            if (_detonationCoroutine != null || _isStunned) return;

            ChangeState(EnemyStateType.KamikazeCountdown);
            _detonationCoroutine = StartCoroutine(KamikazeDetonationCoroutine());
        }

        private System.Collections.IEnumerator KamikazeDetonationCoroutine()
        {
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
            }

            OnEchoShardWarning?.Invoke(transform.position);
            OnEnemyTelegraphed?.Invoke(transform.position);

            // Blazing warning telegraph (HDR Orange-Red) with expanding ground radius
            if (_hitFeedback != null)
            {
                _hitFeedback.TriggerAttackTelegraph(kamikazeCountdownDuration, kamikazeExplosionRadius, new Color(4.5f, 1.2f, 0.1f, 1f));
            }
            CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();

            // Visual scale vibration / swell during countdown
            float elapsed = 0f;
            Vector3 baseScale = _originalEnemyScale;
            while (elapsed < kamikazeCountdownDuration)
            {
                if (_isStunned || _currentState == EnemyStateType.Dying)
                {
                    if (_hitFeedback != null) _hitFeedback.CancelTelegraph();
                    transform.localScale = baseScale;
                    _detonationCoroutine = null;
                    yield break;
                }

                elapsed += Time.deltaTime;
                float pulse = 1f + Mathf.PingPong(elapsed * 7f, 0.28f);
                transform.localScale = baseScale * pulse;
                yield return null;
            }

            transform.localScale = baseScale;
            ExecuteKamikazeExplosion();
        }

        private void ExecuteKamikazeExplosion()
        {
            _detonationCoroutine = null;
            OnEchoShardDetonated?.Invoke(transform.position);
            CatSystem.RequestCameraShake(0.95f);
            CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();

            // Zero-GC OverlapSphereNonAlloc
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, kamikazeExplosionRadius, _explosionHitBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _explosionHitBuffer[i];
                if (col == null) continue;

                if (col.CompareTag("Player"))
                {
                    var pc = col.GetComponent<PlayerController>();
                    if (pc != null && pc.IsInvulnerable)
                    {
                        Debug.Log("<color=cyan>[EnemyAI - EchoShard]</color> Player evaded kamikaze detonation with Dash I-Frames!");
                        continue;
                    }

                    if (pc != null)
                    {
                        Vector3 knockDir = (col.transform.position - transform.position).normalized;
                        knockDir.y = 0f;
                        if (knockDir.sqrMagnitude < 0.01f) knockDir = transform.forward;
                        pc.PerformDash(knockDir, kamikazeKnockbackForce, 0.22f);

                        // Route damage through PlayerController.TakeDamage (which alerts CatSystem & absorbs/breaks links)
                        pc.TakeDamage(new DamageInfo(kamikazeExplosionDamage));

                        var playerHealth = col.GetComponent<CatKeeper.Player.PlayerHealthAndDropController>();
                        if (playerHealth != null)
                        {
                            playerHealth.TakeDamage(new CatKeeper.Combat.DamageData(kamikazeExplosionDamage, knockDir, kamikazeKnockbackForce, causesForceDrop: true));
                        }
                    }
                    else if (_catSystem != null)
                    {
                        _catSystem.RestoreStability(-kamikazeExplosionDamage);
                    }
                }
                else if (col.CompareTag("Pedestal") || col.name.Contains("Pedestal"))
                {
                    if (_catSystem != null)
                    {
                        _catSystem.RestoreStability(-kamikazeExplosionDamage * 0.75f);
                    }
                }
            }

            // Zero-out buffer references
            System.Array.Clear(_explosionHitBuffer, 0, hitCount);

            // Self-destruct via EnemyHealth
            if (TryGetComponent(out EnemyHealth health))
            {
                health.ForceDie();
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void ExecuteStealCat()
        {
            if (archetype == EnemyArchetype.EchoShard)
            {
                // EchoShard never steals the cat
                ChangeState(EnemyStateType.ChasePedestal);
                return;
            }

            if (_isCarryingCat)
            {
                ChangeState(EnemyStateType.EscapeWithCat);
                return;
            }

            if (_catSystem == null || _catSystem.State != CatSystem.CatState.Dropped)
            {
                ChangeState(EnemyStateType.ChasePedestal);
                return;
            }

            _isCarryingCat = true;
            if (carriedCatVisual != null) carriedCatVisual.SetActive(true);
            _catSystem.CaptureCat(this);

            Debug.Log($"[EnemyAI] {name} captured the cat!");
            ChangeState(EnemyStateType.EscapeWithCat);
        }

        private void UpdateEscapeWithCat()
        {
            _agent.speed = escapeSpeed;
            bool shouldUpdateDestination = Time.time >= _nextDestinationTime;

            Vector3 playerPos = _playerTransform != null ? _playerTransform.position : Vector3.zero;

            if (shouldUpdateDestination)
            {
                Vector3 fleeDir = (transform.position - playerPos).normalized;
                Vector3 fleeGoal = transform.position + fleeDir * 8f;
                _agent.SetDestination(fleeGoal);
                _nextDestinationTime = Time.time + destinationUpdateInterval;
            }

            Vector3 basePos = (_catSystem != null && _catSystem.PedestalAnchor != null)
                ? _catSystem.PedestalAnchor.position
                : Vector3.zero;

            Vector3 distFromBase = transform.position - basePos;
            distFromBase.y = 0f;

            if (distFromBase.sqrMagnitude >= _escapeBoundarySqr)
                TriggerEscape();
        }

        private void UpdateStunnedByEMP()
        {
            if (Time.time >= _stunEndTime)
            {
                _isStunned = false;
                if (_agent != null && _agent.isOnNavMesh)
                    _agent.isStopped = false;

                ChangeState(_isCarryingCat ? EnemyStateType.EscapeWithCat : EnemyStateType.ChasePedestal);
            }
        }

        private void UpdateSlowedByStasis()
        {
            if (Time.time >= _slowEndTime)
            {
                _slowMultiplier = 1f;
                ChangeState(_isCarryingCat ? EnemyStateType.EscapeWithCat : EnemyStateType.ChasePedestal);
            }
            else
            {
                if (_isCarryingCat)
                {
                    UpdateEscapeWithCat();
                    _agent.speed = escapeSpeed * _slowMultiplier;
                }
                else
                {
                    UpdateChasePedestal();
                    _agent.speed = chaseCatSpeed * _slowMultiplier;
                }
            }
        }

        // ── Melee Attack & Telegraphing ───────────────────────────────────────
        private void AttemptAttackPlayer()
        {
            if (_isAttacking || _isStunned || Time.time < _nextAttackTime) return;
            _nextAttackTime = Time.time + attackInterval;

            if (archetype == EnemyArchetype.Wolf)
                OnWolfAggro?.Invoke(transform.position);

            StartCoroutine(AttackTelegraphCoroutine());
        }

        private System.Collections.IEnumerator AttackTelegraphCoroutine()
        {
            _isAttacking = true;

            // 1. Face target and freeze movement during anticipation
            if (_playerTransform != null)
            {
                Vector3 lookDir = _playerTransform.position - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(lookDir);
            }

            if (_agent != null && _agent.isOnNavMesh)
                _agent.isStopped = true;

            // 2. Trigger Red HDR telegraph flash, Ground Warning Indicator & warning audio
            float telegraphRadius = (archetype == EnemyArchetype.Titan) ? titanSlamRadius : attackRange;
            if (_hitFeedback != null)
            {
                Color warningColor = (archetype == EnemyArchetype.Titan)
                    ? new Color(1.0f, 0.12f, 0.38f, 0.90f) // Neon Magenta-Red for Titan Slam
                    : new Color(3.5f, 0.20f, 0.20f, 0.85f); // Red for Standard Melee
                _hitFeedback.TriggerAttackTelegraph(telegraphTime, telegraphRadius, warningColor);
            }

            OnEnemyTelegraphed?.Invoke(transform.position);

            yield return new WaitForSeconds(telegraphTime);

            // 3. Verify conditions after telegraph
            if (!_isStunned && gameObject.activeInHierarchy)
            {
                // Check if target is still in range (player might have dashed away!)
                float maxHitDist = attackRange * 1.4f;
                if (archetype == EnemyArchetype.Titan) maxHitDist = titanSlamRadius;

                if (_playerTransform != null)
                {
                    Vector3 toPlayer = _playerTransform.position - transform.position;
                    toPlayer.y = 0f;

                    if (toPlayer.sqrMagnitude <= maxHitDist * maxHitDist)
                    {
                        var pc = _playerTransform.GetComponent<PlayerController>();
                        if (pc != null && pc.IsInvulnerable)
                        {
                            Debug.Log($"[EnemyAI] {name} attack ignored — Player used Dash I-Frames!");
                        }
                        else
                        {
                            // Successful hit
                            float damageToDeal = attackDamage;

                            if (archetype == EnemyArchetype.Titan)
                            {
                                damageToDeal *= 1.4f;
                                CatSystem.RequestCameraShake(0.95f);
                                OnTitanSlamHit?.Invoke(transform.position);

                                // Knock back the player
                                if (pc != null)
                                {
                                    Vector3 knockDir = (_playerTransform.position - transform.position).normalized;
                                    knockDir.y = 0f;
                                    pc.PerformDash(knockDir, 4.0f, 0.18f); // push player away
                                }
                            }
                            else
                            {
                                CatSystem.RequestCameraShake(attackShakeIntensity);
                            }

                            var playerHealth = _playerTransform.GetComponent<CatKeeper.Player.PlayerHealthAndDropController>();
                            Vector3 hitDir = (_playerTransform.position - transform.position).normalized;
                            hitDir.y = 0f;
                            if (hitDir.sqrMagnitude < 0.01f) hitDir = -transform.forward;

                            if (playerHealth != null)
                            {
                                playerHealth.TakeDamage(new CatKeeper.Combat.DamageData(damageToDeal, hitDir, knockbackForce: 4.5f, causesForceDrop: true));
                            }

                            if (pc != null)
                            {
                                pc.TakeDamage(new DamageInfo(damageToDeal));
                            }
                            else if (_catSystem != null && playerHealth == null)
                            {
                                _catSystem.RestoreStability(-damageToDeal);
                            }

                            Debug.Log($"[EnemyAI] {name} ({archetype}) strike landed! -{damageToDeal} stability.");
                        }
                    }
                    else
                    {
                        Debug.Log($"[EnemyAI] {name} attack MISSED — Player dodged in time!");
                    }
                }
            }

            if (_agent != null && _agent.isOnNavMesh && !_isStunned)
                _agent.isStopped = false;

            _isAttacking = false;
        }

        // ── Escape ────────────────────────────────────────────────────────────
        private void TriggerEscape()
        {
            if (_catSystem == null) return;

            Debug.LogError($"[EnemyAI] {name} escaped with the cat — Game Over.");

            // Clear state BEFORE CatLost() so that if CatLost fires events that
            // query this enemy's state, _isCarryingCat is already false
            _isCarryingCat = false;

            _catSystem.CatLost();

            // Return to pool — EnemyHealth.Cleanup() will be called by Die()
            // if CatLost() triggers damage. Otherwise, disable directly.
            gameObject.SetActive(false);
        }

        // ── Cat Drop ──────────────────────────────────────────────────────────

        /// <summary>
        /// Called by EnemyHealth.Die() BEFORE the pool return.
        /// Drops the cat at the current world position if this enemy was carrying it.
        /// </summary>
        public void ForceDropCat()
        {
            if (!_isCarryingCat) return;

            _catSystem?.DropCat(transform.position, transform.forward);
            ResetAIState();

            Debug.Log($"[EnemyAI] {name} dropped the cat on death.");
        }

        // ── Crowd Control API ─────────────────────────────────────────────────

        /// <summary>Stuns this enemy, interrupting movement and attacks for duration.</summary>
        public void ApplyStun(float duration)
        {
            _isStunned = true;
            _stunEndTime = Mathf.Max(_stunEndTime, Time.time + duration);

            if (_isCarryingCat)
            {
                ForceDropCat();
            }

            if (_isAttacking)
            {
                StopCoroutine(nameof(AttackTelegraphCoroutine));
                _hitFeedback?.CancelTelegraph();
                _isAttacking = false;
            }

            if (_detonationCoroutine != null)
            {
                StopCoroutine(_detonationCoroutine);
                _detonationCoroutine = null;
                transform.localScale = _originalEnemyScale;
                _hitFeedback?.CancelTelegraph();
            }

            ChangeState(EnemyStateType.StunnedByEMP);
        }

        /// <summary>Slows this enemy by multiplier (e.g. 0.4f = 40% speed) for duration.</summary>
        public void ApplySlow(float multiplier, float duration)
        {
            _slowMultiplier = Mathf.Min(_slowMultiplier, multiplier);
            _slowEndTime = Mathf.Max(_slowEndTime, Time.time + duration);

            if (_currentState != EnemyStateType.StunnedByEMP && 
                _currentState != EnemyStateType.KamikazeCountdown &&
                _currentState != EnemyStateType.Dying)
            {
                ChangeState(EnemyStateType.SlowedByStasis);
            }
        }

        /// <summary>Applies a physics knockback push along NavMesh.</summary>
        public void ApplyKnockback(Vector3 direction, float force)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
                direction = -transform.forward;
            direction.Normalize();

            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.Move(direction * force);
            }
        }

        /// <summary>
        /// Voidling micro-teleport dodge when targeted at distance.
        /// </summary>
        public bool TryDodgeShot(Vector3 shooterPosition)
        {
            if (archetype != EnemyArchetype.Voidling) return false;
            if (_isStunned || _isAttacking || _currentState == EnemyStateType.KamikazeCountdown || Time.time < _nextDodgeTime) return false;

            float dist = Vector3.Distance(transform.position, shooterPosition);
            if (dist < 6.0f) return false; // only dodges long-range shots

            _nextDodgeTime = Time.time + 4.0f; // 4s cooldown

            Vector3 shotDir = (transform.position - shooterPosition).normalized;
            Vector3 perp = Vector3.Cross(shotDir, Vector3.up) * (UnityEngine.Random.value > 0.5f ? 1f : -1f);

            Vector3 targetPos = transform.position + perp * 2.2f;
            if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                if (_agent != null && _agent.isOnNavMesh)
                {
                    _agent.Warp(hit.position);
                    _hitFeedback?.TriggerAttackTelegraph(0.12f);
                    Debug.Log($"[EnemyAI] Voidling micro-teleported to dodge shot!");
                    return true;
                }
            }
            return false;
        }

        // ── Cleanup ───────────────────────────────────────────────────────────

        /// <summary>
        /// Halt all navigation and clear visual state.
        /// Called by EnemyHealth.Die() before broadcasting OnEnemyDied and
        /// before returning to pool.
        /// </summary>
        public void Cleanup()
        {
            StopAllCoroutines();

            if (_detonationCoroutine != null)
            {
                _detonationCoroutine = null;
                transform.localScale = _originalEnemyScale;
            }

            _isAttacking    = false;
            _isStunned      = false;
            _stunEndTime    = 0f;
            _slowMultiplier = 1f;
            _slowEndTime    = 0f;
            _isDistracted   = false;
            _distractionEndTime = 0f;
            _hitFeedback?.CancelTelegraph();

            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.ResetPath();
            }

            // Reset timers
            _nextDestinationTime = 0f;
            _nextAttackTime      = 0f;
        }

        // ── Internal Reset ────────────────────────────────────────────────────
        private void ResetAIState()
        {
            _isCarryingCat  = false;
            _currentState   = EnemyStateType.ChasePedestal;
            _nextAttackTime = 0f;

            if (_detonationCoroutine != null)
            {
                StopCoroutine(_detonationCoroutine);
                _detonationCoroutine = null;
            }
            transform.localScale = _originalEnemyScale;

            _isAttacking    = false;
            _isStunned      = false;
            _stunEndTime    = 0f;
            _slowMultiplier = 1f;
            _slowEndTime    = 0f;
            _isDistracted   = false;
            _distractionEndTime = 0f;
            _hitFeedback?.CancelTelegraph();

            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                _agent.isStopped = false;

            if (carriedCatVisual != null)
                carriedCatVisual.SetActive(false);

            _isInMicroGravity = false;
        }

        // ── IMicroGravityTarget Implementation ──────────────────────────────────
        public void OnEnterMicroGravity(float dragMultiplier, float dashDistanceMultiplier)
        {
            _isInMicroGravity = true;
        }

        public void OnExitMicroGravity()
        {
            _isInMicroGravity = false;
        }

        /// <summary>
        /// Initiates vacuum drift levitation on death in Sector 04 instead of falling to the floor.
        /// </summary>
        public void TriggerVacuumDriftDeath(System.Action onComplete)
        {
            ChangeState(EnemyStateType.DriftingInVacuum);
            StartCoroutine(VacuumDriftDeathRoutine(onComplete));
        }

        private System.Collections.IEnumerator VacuumDriftDeathRoutine(System.Action onComplete)
        {
            float elapsed = 0f;
            float duration = 1.35f;
            Vector3 driftVelocity = Vector3.up * 1.8f + Random.insideUnitSphere * 0.3f;
            Vector3 spinAxis = Random.onUnitSphere * 45f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                transform.position += driftVelocity * Time.deltaTime;
                transform.Rotate(spinAxis * Time.deltaTime);
                yield return null;
            }

            onComplete?.Invoke();
        }

        // ── Editor Gizmos ─────────────────────────────────────────────────────
#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            // Grab radius — green
            UnityEditor.Handles.color = new Color(0f, 1f, 0f, 0.2f);
            UnityEditor.Handles.DrawSolidDisc(transform.position, Vector3.up, grabRadius);

            // Attack radius — red wire
            UnityEditor.Handles.color = new Color(1f, 0.2f, 0.2f, 0.6f);
            UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, attackRange);

            // Kamikaze radius — yellow wire
            if (archetype == EnemyArchetype.EchoShard)
            {
                UnityEditor.Handles.color = new Color(1f, 0.8f, 0.1f, 0.5f);
                UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, kamikazeCriticalRadius);
            }

            // Escape boundary — red ring at world origin
            UnityEditor.Handles.color = new Color(1f, 0f, 0f, 0.1f);
            UnityEditor.Handles.DrawSolidDisc(Vector3.zero, Vector3.up, escapeBoundary);
        }
#endif
    }
}
