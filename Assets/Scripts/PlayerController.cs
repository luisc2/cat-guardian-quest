// ═══════════════════════════════════════════════════════════════════════════
// PlayerController.cs
// Attach : Player root GameObject (requires CharacterController).
//
// FEATURES:
//   • Top-Down Twin-Stick mobile movement & aim assist.
//   • Tactical Dash with I-Frames (IsInvulnerable) & Ghost Phasing (stun + knockback through enemies).
//   • Cat holding agility and Microgravity vacuum support.
// ═══════════════════════════════════════════════════════════════════════════

using System.Collections.Generic;
using UnityEngine;
using CatKeeper;
using CatKeeper.Core;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour, IMicroGravityTarget, IDamageable
{
    private MobileInputEnhancer _inputEnhancer;
    private CatKeeper.Animation.CharacterAnimationBridge _animBridge;

    // ── Inspector: Movement ───────────────────────────────────────────────────
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float gravity = -15f;

    // ── Inspector: Look (Twin-Stick) ──────────────────────────────────────────
    [Header("Look (Twin-Stick)")]
    [Tooltip("How fast the character rotates to face the aim joystick direction.")]
    [SerializeField] private float turnSpeed = 20f;

    // ── Inspector: Fury Mode ──────────────────────────────────────────────────
    [Header("Fury Mode")]
    [Tooltip("Movement speed multiplier while Fury Mode is active.")]
    [SerializeField] private float furyMoveMultiplier = 1.6f;
    [Tooltip("Rotation speed multiplier while Fury Mode is active.")]
    [SerializeField] private float furyLookMultiplier = 1.2f;

    // ── Inspector: Cat Holding ────────────────────────────────────────────────
    [Header("Cat Holding & Quantum Toss")]
    [Tooltip("Child GameObject shown when the player is holding the cat.")]
    [SerializeField] private GameObject catInHandVisual;
    [Tooltip("Controller for top-down smart parabolic toss.")]
    [SerializeField] private CatTossController tossController;

    [Tooltip("Tag on the world cat object used for trigger detection.")]
    [SerializeField] private string catTag = "Cat";
    [Tooltip("Movement speed multiplier when carrying the cat. Can be upgraded in the shop.")]
    [SerializeField] private float carrierSpeedMultiplier = 1.0f;

    // ── Inspector: Animation ──────────────────────────────────────────────────
    [Header("Animation")]
    [SerializeField] private Animator animator;

    // ── Inspector: Dash Phasing ───────────────────────────────────────────────
    [Header("Dash Phasing")]
    [SerializeField] private TrailRenderer dashTrail;
    [SerializeField] private ParticleSystem dashParticles;

    public bool IsDashing { get; private set; }
    public bool IsInvulnerable { get; private set; }

    // ── Inspector: Microgravity (Sector 04 Vacuum) ────────────────────────────
    [Header("Microgravity (Sector 04 Vacuum)")]
    [SerializeField] private ParticleSystem spaceDustParticles;
    
    [Header("Edge Magnetism (Sector 04)")]
    [SerializeField] private float _edgeCheckDistance = 1.2f;
    [SerializeField] private LayerMask _groundLayer = 1;

    private bool _inMicroGravity;
    private float _microGravityDrag = 1f;
    private float _microGravityDashMult = 1f;
    private Vector3 _microGravityInertiaVelocity;
    private readonly Collider[] _vacuumShockwaveBuffer = new Collider[16];
    private readonly Collider[] _dashPhaseBuffer = new Collider[16];
    private readonly HashSet<EnemyAI> _phasedEnemiesThisDash = new HashSet<EnemyAI>();

    public bool InMicroGravity => _inMicroGravity;

    // ── Inspector: Safety Bounds (Anti-Limbo) ─────────────────────────────────
    [Header("Safety Bounds (Anti-Limbo)")]
    [Tooltip("If true, applies a hard bounding box clamp. For multi-map arenas, leave false and rely on scene colliders and ArenaLimboRescue.")]
    [SerializeField] private bool useArenaBoundsClamp = false;
    [Tooltip("Minimum allowable Y height before emergency floor snap. (Floor is at 0, standing is at 1.0)")]
    [SerializeField] private float minSafeY = -1.5f;
    [Tooltip("Target floor Y height for emergency snap.")]
    [SerializeField] private float floorTargetY = 1.0f;
    [Tooltip("Maximum distance from center on X/Z axis before boundary clamp (if useArenaBoundsClamp is true).")]
    [SerializeField] private float arenaBoundLimit = 14.2f;

    // ── Private: Movement State ───────────────────────────────────────────────
    private CharacterController _cc;
    private Vector3 _velocity;

    private float _baseMoveSpeed;
    private float _baseTurnSpeed;
    private bool _furyActive;

    private static readonly int _speedHash = Animator.StringToHash("Speed");
    private static readonly int _velocityXHash = Animator.StringToHash("VelocityX");
    private static readonly int _velocityZHash = Animator.StringToHash("VelocityZ");
    private static readonly int _isMovingHash = Animator.StringToHash("IsMoving");

    // ── Public: Input (set by MobileInputManager each frame) ───────────────────
    [HideInInspector] public Vector2 moveInput;
    [HideInInspector] public Vector2 lookDelta;

    // ── Cached ref ────────────────────────────────────────────────────────────
    private CatSystem _catSystem;
    private float _dropCooldownTimer = 0f;
    private const float DropCooldownDuration = 0.8f;

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        _cc = GetComponent<CharacterController>();

        _baseMoveSpeed = moveSpeed;
        _baseTurnSpeed = turnSpeed;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        _animBridge = GetComponent<CatKeeper.Animation.CharacterAnimationBridge>();
        if (_animBridge == null) _animBridge = GetComponentInChildren<CatKeeper.Animation.CharacterAnimationBridge>();

        _inputEnhancer = GetComponent<MobileInputEnhancer>();
        if (_inputEnhancer == null) _inputEnhancer = gameObject.AddComponent<MobileInputEnhancer>();

        _catSystem = FindAnyObjectByType<CatSystem>();
        if (_catSystem == null)
            Debug.LogError("[PlayerController] CatSystem not found in scene.");

        if (tossController == null)
            tossController = GetComponent<CatTossController>() ?? GetComponentInChildren<CatTossController>() ?? gameObject.AddComponent<CatTossController>();

        if (GetComponent<CatKeeper.Player.PlayerHealthAndDropController>() == null)
            gameObject.AddComponent<CatKeeper.Player.PlayerHealthAndDropController>();
    }

    private void OnEnable()
    {
        CatSystem.OnCatStateChanged += HandleCatStateChanged;
    }

    private void OnDisable()
    {
        CatSystem.OnCatStateChanged -= HandleCatStateChanged;
    }

    private void Start()
    {
        if (catInHandVisual != null)
        {
            bool isHeld = _catSystem != null && _catSystem.State == CatSystem.CatState.Held;
            catInHandVisual.SetActive(isHeld);
        }
    }

    private void Update()
    {
        HandleMovement();
        HandleLook();

        if (_dropCooldownTimer > 0f)
            _dropCooldownTimer -= Time.deltaTime;

#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.G))
        {
            OnTossButtonPressed();
        }
#endif
    }

    private void LateUpdate()
    {
        EnforceArenaBounds();
    }

    // ── Movement ──────────────────────────────────────────────────────────────
    private void HandleMovement()
    {
        if (IsDashing)
        {
            if (!_cc.isGrounded)
            {
                _velocity.y += gravity * Time.deltaTime;
                _velocity.y = Mathf.Max(_velocity.y, -12f);
                _cc.Move(Vector3.up * (_velocity.y * Time.deltaTime));
            }
            return;
        }

                Vector2 input = moveInput;
        if (input.sqrMagnitude < 0.01f)
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            input = new Vector2(h, v);
        }

        Vector3 move = new Vector3(input.x, 0f, input.y);

        if (move.sqrMagnitude > 1f)
        {
            move.Normalize();
        }

        float effectiveMoveSpeed = moveSpeed * (1f + QuantumSurgeManager.MoveSpeedBonusPercent + HangarManager.PermanentMoveSpeedBonus);
        if (_catSystem != null && _catSystem.State == CatSystem.CatState.Held)
        {
            effectiveMoveSpeed *= carrierSpeedMultiplier;
        }

        float currentHorizontalSpeed = move.magnitude * effectiveMoveSpeed;
        move *= effectiveMoveSpeed;

        if (_inMicroGravity)
        {
            _microGravityInertiaVelocity = Vector3.Lerp(_microGravityInertiaVelocity, move, Time.deltaTime * (5.5f * _microGravityDrag));
            move = ApplyEdgeMagnetism(_microGravityInertiaVelocity);
            currentHorizontalSpeed = move.magnitude;
        }
        else
        {
            _microGravityInertiaVelocity = move;
        }

        if (_cc.isGrounded && _velocity.y < 0f)
        {
            _velocity.y = -0.5f;
        }
        else
        {
            _velocity.y += gravity * Time.deltaTime;
            _velocity.y = Mathf.Max(_velocity.y, -12f);
        }

        move.y = _velocity.y;
        _cc.Move(move * Time.deltaTime);

        Vector3 horizontalMove = new Vector3(move.x, 0f, move.z);
        Vector3 localVel = transform.InverseTransformDirection(horizontalMove);

        if (_animBridge != null)
        {
            _animBridge.SetMovementSpeed(currentHorizontalSpeed);
        }

        if (animator != null)
        {
            animator.SetFloat(_speedHash, currentHorizontalSpeed);
            animator.SetBool(_isMovingHash, currentHorizontalSpeed > 0.1f);
            animator.SetFloat(_velocityXHash, localVel.x);
            animator.SetFloat(_velocityZHash, localVel.z);
        }
    }

    private Vector3 ApplyEdgeMagnetism(Vector3 moveVector)
    {
        if (moveVector.sqrMagnitude < 0.01f) 
            return moveVector;

        Vector3 probeOrigin = transform.position + (moveVector.normalized * _edgeCheckDistance) + Vector3.up * 0.2f;
        bool hasGroundAhead = Physics.Raycast(probeOrigin, Vector3.down, 1.5f, _groundLayer);

        if (!hasGroundAhead && !IsDashing)
        {
            return Vector3.zero;
        }

        return moveVector;
    }

    private void EnforceArenaBounds()
    {
        Vector3 pos = transform.position;
        bool outOfBounds = false;

        if (pos.y < minSafeY)
        {
            pos.y = floorTargetY;
            _velocity.y = 0f;
            outOfBounds = true;
        }

        if (useArenaBoundsClamp)
        {
            if (pos.x < -arenaBoundLimit)
            {
                pos.x = -arenaBoundLimit;
                outOfBounds = true;
            }
            else if (pos.x > arenaBoundLimit)
            {
                pos.x = arenaBoundLimit;
                outOfBounds = true;
            }

            if (pos.z < -arenaBoundLimit)
            {
                pos.z = -arenaBoundLimit;
                outOfBounds = true;
            }
            else if (pos.z > arenaBoundLimit)
            {
                pos.z = arenaBoundLimit;
                outOfBounds = true;
            }
        }

        if (outOfBounds)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
        }
    }

    // ── Look ──────────────────────────────────────────────────────────────────
    private void HandleLook()
    {
        if (lookDelta.sqrMagnitude > 0.01f)
        {
            Vector3 aimDirection = new Vector3(lookDelta.x, 0f, lookDelta.y).normalized;

            if (_inputEnhancer != null)
            {
                aimDirection = _inputEnhancer.ApplyAimAssist(transform.position, aimDirection);
            }

            Quaternion targetRotation = Quaternion.LookRotation(aimDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * turnSpeed);
        }
#if UNITY_EDITOR || UNITY_STANDALONE
        else if (Camera.main != null && (Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.mousePresent))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            if (groundPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 lookDir = (hitPoint - transform.position);
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.04f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(lookDir.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * turnSpeed);
                }
            }
        }
#endif
        else if (moveInput.sqrMagnitude > 0.01f || (Input.GetAxisRaw("Horizontal") != 0f || Input.GetAxisRaw("Vertical") != 0f))
        {
            float h = moveInput.sqrMagnitude > 0.01f ? moveInput.x : Input.GetAxisRaw("Horizontal");
            float v = moveInput.sqrMagnitude > 0.01f ? moveInput.y : Input.GetAxisRaw("Vertical");
            Vector3 moveDirection = new Vector3(h, 0f, v).normalized;
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * turnSpeed);
        }
    }

    // ── Cat Pickup: Trigger ───────────────────────────────────────────────────
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(catTag)) return;
        if (_dropCooldownTimer > 0f) return;
        if (_catSystem == null) _catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindAnyObjectByType<CatSystem>();
        if (_catSystem == null) return;
        if (_catSystem.State != CatSystem.CatState.Dropped) return;

        _catSystem.PickUpCat();
        MobileHaptics.TriggerMediumImpact();
    }

    // ── Cat Drop & Quantum Toss: Public API ──────────────────────────────────
    public void DropCat()
    {
        if (_catSystem == null) _catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindAnyObjectByType<CatSystem>();
        if (_catSystem == null) return;
        if (_catSystem.State != CatSystem.CatState.Held) return;

        _catSystem.DropCat(transform.position, transform.forward);
        _dropCooldownTimer = DropCooldownDuration;
        MobileHaptics.TriggerMediumImpact();
    }

    /// <summary>
    /// Executes smart top-down quantum toss towards targeted pedestal or forward ground,
    /// falling back to standard drop if toss is on cooldown or unavailable.
    /// </summary>
    public void OnTossButtonPressed()
    {
        if (_catSystem == null) _catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindAnyObjectByType<CatSystem>();
        if (_catSystem == null || _catSystem.State != CatSystem.CatState.Held) return;

        if (tossController != null && tossController.CanToss)
        {
            if (tossController.TryTossCat(transform, _catSystem))
            {
                _dropCooldownTimer = DropCooldownDuration;
                MobileHaptics.TriggerHeavyImpact();
                return;
            }
        }

        // Fallback to standard drop if toss is on cooldown or not ready
        DropCat();
    }

    // ── Cat State Event Handler ───────────────────────────────────────────────
    private void HandleCatStateChanged(CatSystem.CatState newState)
    {
        bool playerIsHolding = (newState == CatSystem.CatState.Held);
        if (catInHandVisual != null)
        {
            catInHandVisual.SetActive(playerIsHolding);
        }

        if (_animBridge != null)
        {
            _animBridge.SetCarryingCat(playerIsHolding);
        }
    }

    // ── Fury Mode API ─────────────────────────────────────────────────────────
    public void SetSpeedBoost(bool active)
    {
        if (_furyActive == active) return;
        _furyActive = active;

        moveSpeed = active ? _baseMoveSpeed * furyMoveMultiplier : _baseMoveSpeed;
        turnSpeed = active ? _baseTurnSpeed * furyLookMultiplier : _baseTurnSpeed;

        Debug.Log($"[PlayerController] Fury Mode: {active}");
    }

    public bool IsFuryActive => _furyActive;
    public float CarrierSpeedMultiplier => carrierSpeedMultiplier;

    public void UpgradeCarrierAgility(float bonusMultiplier = 0.25f)
    {
        carrierSpeedMultiplier += bonusMultiplier;
        Debug.Log($"<color=cyan>[PlayerController]</color> Carrier Agility upgraded! Now: {carrierSpeedMultiplier:F2}x");
    }

    // ── Dash Phasing API ──────────────────────────────────────────────────────
    public void PerformDash(Vector3 direction, float distance = 5.2f, float duration = 0.20f)
    {
        if (IsDashing) return;

        if (direction.sqrMagnitude < 0.01f)
        {
            direction = moveInput.sqrMagnitude > 0.01f
                ? new Vector3(moveInput.x, 0f, moveInput.y).normalized
                : transform.forward;
        }
        else
        {
            direction.y = 0f;
            direction.Normalize();
        }

        float actualDistance = distance * _microGravityDashMult;

        if (_inMicroGravity && _catSystem != null && _catSystem.State == CatSystem.CatState.Held)
        {
            TriggerVacuumShockwave(transform.position, 4.5f);
        }

        StartCoroutine(DashCoroutine(direction, actualDistance, duration));
    }

    private void TriggerVacuumShockwave(Vector3 center, float radius)
    {
        int hits = Physics.OverlapSphereNonAlloc(center, radius, _vacuumShockwaveBuffer);
        for (int i = 0; i < hits; i++)
        {
            if (_vacuumShockwaveBuffer[i].CompareTag("Enemy"))
            {
                var enemyAI = _vacuumShockwaveBuffer[i].GetComponent<EnemyAI>();
                if (enemyAI != null)
                {
                    Vector3 pushDir = (_vacuumShockwaveBuffer[i].transform.position - center).normalized;
                    enemyAI.ApplyKnockback(pushDir, 8f);
                }
            }
        }
    }

    private System.Collections.IEnumerator DashCoroutine(Vector3 direction, float distance, float duration)
    {
        IsDashing = true;
        IsInvulnerable = true;
        _phasedEnemiesThisDash.Clear();

        if (dashTrail != null) dashTrail.emitting = true;
        if (dashParticles != null) dashParticles.Play();

        float elapsed = 0f;
        float speed = distance / Mathf.Max(0.05f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _cc.Move(direction * (speed * Time.deltaTime));

            // Ghost Phasing through enemies: mini-stun and knockback!
            float phaseRadius = QuantumSurgeManager.HasKineticResonance ? 3.2f : 1.35f;
            int count = Physics.OverlapSphereNonAlloc(transform.position, phaseRadius, _dashPhaseBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider col = _dashPhaseBuffer[i];
                if (col == null || col.transform.IsChildOf(transform)) continue;

                var enemyAI = col.GetComponentInParent<EnemyAI>();
                if (enemyAI != null && !_phasedEnemiesThisDash.Contains(enemyAI))
                {
                    _phasedEnemiesThisDash.Add(enemyAI);
                    float stunDuration = QuantumSurgeManager.HasKineticResonance ? 0.90f : 0.60f;
                    float knockForce = QuantumSurgeManager.HasKineticResonance ? 14f : 6.5f;
                    Vector3 knockDir = QuantumSurgeManager.HasKineticResonance
                        ? (enemyAI.transform.position - transform.position).normalized
                        : direction;
                    knockDir.y = 0f;
                    if (knockDir.sqrMagnitude < 0.01f) knockDir = direction;

                    enemyAI.ApplyStun(stunDuration);
                    enemyAI.ApplyKnockback(knockDir, knockForce);
                    CatKeeper.Core.MobileHaptics.TriggerLightImpact();
                }
            }

            yield return null;
        }

        if (dashTrail != null) dashTrail.emitting = false;
        IsDashing = false;
        IsInvulnerable = false;
        _phasedEnemiesThisDash.Clear();
    }

    // ── IMicroGravityTarget Implementation ──────────────────────────────────
    public void OnEnterMicroGravity(float dragMultiplier, float dashDistanceMultiplier)
    {
        _inMicroGravity = true;
        _microGravityDrag = Mathf.Clamp(dragMultiplier, 0.05f, 1f);
        _microGravityDashMult = Mathf.Max(1f, dashDistanceMultiplier);

        if (spaceDustParticles != null && !spaceDustParticles.isPlaying)
        {
            spaceDustParticles.Play();
        }

        Debug.Log($"<color=cyan>[PlayerController]</color> Entered Vacuum Microgravity! Dash: {_microGravityDashMult:F1}x, Drag: {_microGravityDrag:F2}x");
    }

    public void OnExitMicroGravity()
    {
        _inMicroGravity = false;
        _microGravityDrag = 1f;
        _microGravityDashMult = 1f;
        _microGravityInertiaVelocity = Vector3.zero;

        if (spaceDustParticles != null && spaceDustParticles.isPlaying)
        {
            spaceDustParticles.Stop();
        }

        Debug.Log("<color=cyan>[PlayerController]</color> Exited Vacuum, restored standard gravity.");
    }

    // ── IDamageable Implementation ──────────────────────────────────────────
    public float CurrentHealth => _catSystem != null ? _catSystem.CurrentStability : 100f; // Player health is basically Cat stability in this game
    public float MaxHealth => 100f;
    public float HealthPercent => CurrentHealth / MaxHealth;
    public bool IsAlive => CurrentHealth > 0f;
    public bool CanBeDamaged => !IsInvulnerable;

    public DamageResult TakeDamage(DamageInfo info)
    {
        float amount = info.GetFinalDamage();
        var result = new DamageResult
        {
            DamageType = info.Type,
            WasCritical = info.IsCritical,
            DamageDealt = 0f
        };

        if (IsInvulnerable || amount == 0f) return result;

        if (amount < 0f)
        {
            if (_catSystem != null) _catSystem.RestoreStability(-amount);
            result.DamageDealt = amount;
            return result;
        }

        if (_catSystem != null && _catSystem.State == CatSystem.CatState.Held)
        {
            _catSystem.NotifyPlayerDamaged(ref amount);
        }

        if (amount > 0f && _catSystem != null)
        {
            _catSystem.TakeStabilityDamage(amount);
            result.DamageDealt = amount;

            var healthDrop = GetComponent<CatKeeper.Player.PlayerHealthAndDropController>();
            if (healthDrop != null)
            {
                Vector3 hitDir = -info.HitNormal;
                if (hitDir.sqrMagnitude < 0.01f) hitDir = -transform.forward;
                healthDrop.TakeDamage(new CatKeeper.Combat.DamageData(amount, hitDir, 5f, true));
            }
        }
        return result;
    }

    public void Kill()
    {
        // Player death is handled by CatSystem stability dropping to 0
        if (_catSystem != null)
        {
            _catSystem.TakeStabilityDamage(9999f);
        }
    }
}
