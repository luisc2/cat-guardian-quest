// ═══════════════════════════════════════════════════════════════════════════
// MobileInputManager.cs
// Attach : GameManager or dedicated Input GameObject in the scene.
// Routes VirtualJoysticks and Action Buttons to PlayerController & PlayerCombat.
// Mobile-optimized, zero GC allocations per frame.
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using CatKeeper;

[DisallowMultipleComponent]
public class MobileInputManager : MonoBehaviour
{
    // ─── Inspector References ─────────────────────────────────────────────────
    [Header("Systems")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerCombat     playerCombat;

    [Header("Virtual Joysticks")]
    [SerializeField] private VirtualJoystick moveJoystick;
    [SerializeField] private VirtualJoystick aimJoystick;

    [Header("Aim & Shoot Ergonomics")]
    [Tooltip("Drag threshold on aim joystick to trigger continuous firing (Aim-to-Shoot).")]
    [SerializeField] private float aimShootThreshold = 0.28f;
    [Tooltip("Maximum tap duration in seconds to trigger Quick-Tap Auto-Aim on aim stick release.")]
    [SerializeField] private float quickTapMaxDuration = 0.28f;

    private bool _isAimShooting = false;
    private float _aimPointerDownTime = 0f;
    private float _aimMaxMagnitude = 0f;

    // ─── Unity Lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
        if (playerCombat     == null) playerCombat     = FindAnyObjectByType<PlayerCombat>();

        if (playerController == null) Debug.LogError("[MobileInputManager] PlayerController not found.");
        if (playerCombat     == null) Debug.LogError("[MobileInputManager] PlayerCombat not found.");
    }

    private void OnEnable()
    {
        if (moveJoystick != null) moveJoystick.OnValueChanged += HandleMoveChanged;
        if (aimJoystick  != null)
        {
            aimJoystick.OnValueChanged     += HandleAimChanged;
            aimJoystick.OnPointerDownEvent += HandleAimPointerDown;
            aimJoystick.OnPointerUpEvent   += HandleAimPointerUp;
        }
        CatKeeper.Controls.CyberpunkTwinStickController.OnAimFired += HandleTwinStickAimFired;
        CatKeeper.Controls.CyberpunkTwinStickController.OnAimReleased += HandleTwinStickAimReleased;
    }

    private void OnDisable()
    {
        if (moveJoystick != null) moveJoystick.OnValueChanged -= HandleMoveChanged;
        if (aimJoystick  != null)
        {
            aimJoystick.OnValueChanged     -= HandleAimChanged;
            aimJoystick.OnPointerDownEvent -= HandleAimPointerDown;
            aimJoystick.OnPointerUpEvent   -= HandleAimPointerUp;
        }
        CatKeeper.Controls.CyberpunkTwinStickController.OnAimFired -= HandleTwinStickAimFired;
        CatKeeper.Controls.CyberpunkTwinStickController.OnAimReleased -= HandleTwinStickAimReleased;

        if (_isAimShooting)
        {
            _isAimShooting = false;
            playerCombat?.OnShootButtonReleased();
        }
    }

    private void HandleTwinStickAimFired(Vector2 aimDirection)
    {
        if (playerController != null && aimDirection.sqrMagnitude > 0.05f)
        {
            playerController.lookDelta = aimDirection;
        }

        if (!_isAimShooting)
        {
            _isAimShooting = true;
            playerCombat?.OnShootButtonPressed();
        }
    }

    private void HandleTwinStickAimReleased()
    {
        if (_isAimShooting)
        {
            _isAimShooting = false;
            playerCombat?.OnShootButtonReleased();
        }
    }

    private void HandleAimPointerDown()
    {
        _aimPointerDownTime = Time.unscaledTime;
        _aimMaxMagnitude = 0f;
    }

    private void HandleAimPointerUp()
    {
        bool wasShooting = _isAimShooting;
        if (_isAimShooting)
        {
            _isAimShooting = false;
            playerCombat?.OnShootButtonReleased();
        }

        // Quick-Tap Auto-Aim: If released quickly with minimal drag, snap to nearest target and shoot!
        float tapDuration = Time.unscaledTime - _aimPointerDownTime;
        if (!wasShooting && tapDuration <= quickTapMaxDuration && _aimMaxMagnitude < aimShootThreshold)
        {
            playerCombat?.PerformQuickTapAutoAim();
        }

        _aimPointerDownTime = 0f;
        _aimMaxMagnitude = 0f;
    }

    private void HandleMoveChanged(Vector2 val)
    {
        if (playerController != null) playerController.moveInput = val;
    }

    private void HandleAimChanged(Vector2 val)
    {
        float mag = val.magnitude;
        if (mag > _aimMaxMagnitude) _aimMaxMagnitude = mag;

        if (playerController != null && mag > 0.05f)
        {
            playerController.lookDelta = val;
        }

        // Aim-to-Shoot: Dragging past threshold automatically fires
        if (mag >= aimShootThreshold)
        {
            if (!_isAimShooting)
            {
                _isAimShooting = true;
                playerCombat?.OnShootButtonPressed();
            }
        }
        else if (mag < aimShootThreshold * 0.7f && _isAimShooting)
        {
            _isAimShooting = false;
            playerCombat?.OnShootButtonReleased();
        }
    }

    private void Update()
    {
        bool hasVirtualMove = false;

        if (moveJoystick != null && moveJoystick.IsHeld)
        {
            if (playerController != null)
            {
                playerController.moveInput = moveJoystick.Value;
            }
            hasVirtualMove = true;
        }

        if (aimJoystick != null && aimJoystick.IsHeld)
        {
            if (playerController != null)
            {
                playerController.lookDelta = aimJoystick.Value;
            }
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        ProcessEditorFallback(hasVirtualMove);
#else
        if (!hasVirtualMove && playerController != null)
        {
            playerController.moveInput = Vector2.zero;
        }
#endif
    }

    private void ProcessEditorFallback(bool hasVirtualMove)
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        if (playerController != null)
        {
            Vector2 kbMove = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"));

            if (kbMove.sqrMagnitude > 0.01f)
            {
                playerController.moveInput = kbMove;
            }
            else if (!hasVirtualMove)
            {
                playerController.moveInput = Vector2.zero;
            }

            // Mouse Aiming: raycast to ground plane at player height
            Camera cam = Camera.main;
            bool isModalOpen = (Time.timeScale <= 0.001f) 
                               || (UpgradeShop.Instance != null && UpgradeShop.Instance.IsShopOpen)
                               || (MapSelectionUI.Instance != null && MapSelectionUI.Instance.IsOpen)
                               || (MatchEndUI.Instance != null && MatchEndUI.Instance.IsOpen);

            if (cam != null && !isModalOpen)
            {
                Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, playerController.transform.position.y, 0f));
                if (groundPlane.Raycast(ray, out float enter))
                {
                    Vector3 worldAimPoint = ray.GetPoint(enter);
                    Vector3 lookDir = worldAimPoint - playerController.transform.position;
                    lookDir.y = 0f;
                    if (lookDir.sqrMagnitude > 0.04f)
                    {
                        lookDir.Normalize();
                        playerController.lookDelta = new Vector2(lookDir.x, lookDir.z);
                    }
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.G)) OnDropCatButtonPressed();
        if (Input.GetKeyDown(KeyCode.R)) OnReloadButtonPressed();
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Q)) OnEMPButtonPressed();
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetMouseButtonDown(1)) OnDashButtonPressed();
#endif
    }

    // ─── Button Callbacks (wired via UI Buttons & PointerHoldButton) ──────────

    /// <summary>
    /// Shoot button — triggers fire on PlayerCombat (with Quick-Tap Auto-Aim if not manually aiming).
    /// </summary>
    public void OnShootButtonPressed()
    {
        if (playerController != null && playerController.lookDelta.sqrMagnitude < 0.01f)
        {
            if (playerCombat != null && playerCombat.PerformQuickTapAutoAim())
            {
                return;
            }
        }
        playerCombat?.OnShootButtonPressed();
    }

    public void OnShootButtonReleased()
    {
        playerCombat?.OnShootButtonReleased();
    }

    /// <summary>
    /// Drop / Toss Cat button — routes through PlayerController (Smart Toss if held, with fallback).
    /// </summary>
    public void OnDropCatButtonPressed()
    {
        if (playerController == null) return;
        playerController.OnTossButtonPressed();
    }

    /// <summary>
    /// Reload button — requests manual reload on PlayerCombat.
    /// </summary>
    public void OnReloadButtonPressed()
    {
        playerCombat?.OnReloadButtonPressed();
    }

    /// <summary>
    /// EMP Shockwave button — detonates quantum stun blast while carrying cat.
    /// </summary>
    public void OnEMPButtonPressed()
    {
        CatQuantumAbilities.Instance?.TryTriggerEMP();
    }

    /// <summary>
    /// Dash Phasing button — performs tactical quantum dash when holding cat at >= 70% stability.
    /// </summary>
    public void OnDashButtonPressed()
    {
        CatQuantumAbilities.Instance?.TryTriggerDash();
    }
}
