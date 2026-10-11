using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using CatKeeper.Abilities;

namespace CatKeeper
{
    /// <summary>
    /// CatAbilityUI — Reactive HUD controller for the Cat's Quantum Abilities.
    /// Fully decoupled and event-driven: responds to GameEvents and CatSystem state changes.
    /// Features radial fill progression and ready pulse visual feedback.
    /// Zero per-frame polling in Update() for maximum mobile performance and Zero-GC runtime.
    /// </summary>
    [DisallowMultipleComponent]
    public class CatAbilityUI : MonoBehaviour
    {
        [Header("EMP Button (Pulso Quântico)")]
        [SerializeField] private Button _empButton;
        [SerializeField] private Image _empCooldownOverlay;
        [SerializeField] private CanvasGroup _empCanvasGroup;

        [Header("Dash / Stasis Button (Habilidade Secundária)")]
        [SerializeField] private Button _dashButton;
        [SerializeField] private Image _dashCooldownOverlay;
        [SerializeField] private CanvasGroup _dashCanvasGroup;

        private float _empCooldownNormalized = 0f;
        private float _dashCooldownNormalized = 0f;
        private bool _isCatHeld = false;
        private float _currentStability = 100f;

        private Coroutine _empPulseRoutine;
        private Coroutine _dashPulseRoutine;

        private void Awake()
        {
            if (_empButton != null)
                _empButton.onClick.AddListener(HandleEMPClicked);

            if (_dashButton != null)
                _dashButton.onClick.AddListener(HandleDashClicked);
        }

        private void OnEnable()
        {
            GameEvents.OnAbilityCooldownUpdated += HandleAbilityCooldownUpdated;
            GameEvents.OnAbilityReady           += HandleAbilityReady;
            GameEvents.OnStabilityChanged       += HandleStabilityChanged;
            CatSystem.OnCatStateChanged         += HandleCatStateChanged;

            CatAbilityHandler.OnAbilityCooldownProgress += HandleAbilityCooldownUpdated;
            CatAbilityHandler.OnAbilityReady           += HandleAbilityReady;

            // Initial refresh
            RefreshState();
        }

        private void OnDisable()
        {
            GameEvents.OnAbilityCooldownUpdated -= HandleAbilityCooldownUpdated;
            GameEvents.OnAbilityReady           -= HandleAbilityReady;
            GameEvents.OnStabilityChanged       -= HandleStabilityChanged;
            CatSystem.OnCatStateChanged         -= HandleCatStateChanged;

            CatAbilityHandler.OnAbilityCooldownProgress -= HandleAbilityCooldownUpdated;
            CatAbilityHandler.OnAbilityReady           -= HandleAbilityReady;
        }

        private void Start()
        {
            RefreshState();
        }

        private void HandleAbilityCooldownUpdated(string abilityId, float remainingNormalized)
        {
            if (string.IsNullOrEmpty(abilityId)) return;

            if (abilityId.IndexOf("emp", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _empCooldownNormalized = remainingNormalized;
                if (_empCooldownOverlay != null)
                    _empCooldownOverlay.fillAmount = remainingNormalized;

                UpdateEmpInteractivity();
            }
            else if (abilityId.IndexOf("stasis", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     abilityId.IndexOf("dash", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _dashCooldownNormalized = remainingNormalized;
                if (_dashCooldownOverlay != null)
                    _dashCooldownOverlay.fillAmount = remainingNormalized;

                UpdateDashInteractivity();
            }
        }

        private void HandleAbilityReady(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId)) return;

            if (abilityId.IndexOf("emp", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _empCooldownNormalized = 0f;
                if (_empCooldownOverlay != null)
                    _empCooldownOverlay.fillAmount = 0f;

                UpdateEmpInteractivity();

                if (_empButton != null)
                {
                    if (_empPulseRoutine != null) StopCoroutine(_empPulseRoutine);
                    _empPulseRoutine = StartCoroutine(PulseButtonCoroutine(_empButton.transform));
                }
            }
            else if (abilityId.IndexOf("stasis", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     abilityId.IndexOf("dash", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _dashCooldownNormalized = 0f;
                if (_dashCooldownOverlay != null)
                    _dashCooldownOverlay.fillAmount = 0f;

                UpdateDashInteractivity();

                if (_dashButton != null)
                {
                    if (_dashPulseRoutine != null) StopCoroutine(_dashPulseRoutine);
                    _dashPulseRoutine = StartCoroutine(PulseButtonCoroutine(_dashButton.transform));
                }
            }
        }

        private IEnumerator PulseButtonCoroutine(Transform target)
        {
            Vector3 baseScale = Vector3.one;
            float pulseTime = 0.28f;
            float elapsed = 0f;

            while (elapsed < pulseTime)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / pulseTime;
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.22f;
                target.localScale = baseScale * scale;
                yield return null;
            }

            target.localScale = baseScale;
        }

        private void HandleStabilityChanged(float current, float max)
        {
            _currentStability = current;
            UpdateEmpInteractivity();
            UpdateDashInteractivity();
        }

        private void HandleCatStateChanged(CatSystem.CatState newState)
        {
            _isCatHeld = (newState == CatSystem.CatState.Held);
            UpdateEmpInteractivity();
            UpdateDashInteractivity();
        }

        private void RefreshState()
        {
            var cat = CatSystem.Instance;
            if (cat != null)
            {
                _isCatHeld = cat.IsHeld;
                _currentStability = cat.CurrentStability;
            }

            UpdateEmpInteractivity();
            UpdateDashInteractivity();
        }

        private void UpdateEmpInteractivity()
        {
            bool ready = _empCooldownNormalized <= 0.001f;
            bool hasStability = _currentStability >= 15f;
            bool canUse = _isCatHeld && ready && hasStability;

            if (_empCanvasGroup != null)
            {
                _empCanvasGroup.alpha = _isCatHeld ? (canUse ? 1f : 0.65f) : 0.35f;
                _empCanvasGroup.interactable = canUse;
            }
        }

        private void UpdateDashInteractivity()
        {
            bool ready = _dashCooldownNormalized <= 0.001f;
            bool hasStability = _currentStability >= 10f;
            bool canUse = _isCatHeld && ready && hasStability;

            if (_dashCanvasGroup != null)
            {
                _dashCanvasGroup.alpha = _isCatHeld ? (canUse ? 1f : 0.65f) : 0.35f;
                _dashCanvasGroup.interactable = canUse;
            }
        }

        private void HandleEMPClicked()
        {
            CatKeeper.Core.MobileHaptics.TriggerMediumImpact();

            // Primary path: Modular CatAbilityHandler
            if (CatAbilityHandler.Instance != null)
            {
                if (CatAbilityHandler.Instance.TryExecuteAbility("emp_pulse") ||
                    CatAbilityHandler.Instance.TryExecuteSlot(0))
                {
                    return;
                }
            }

            // Fallback path: CatQuantumAbilities
            if (CatQuantumAbilities.Instance != null)
            {
                CatQuantumAbilities.Instance.TryTriggerEMP();
            }
        }

        private void HandleDashClicked()
        {
            CatKeeper.Core.MobileHaptics.TriggerMediumImpact();

            // Primary path: Modular CatAbilityHandler (Temporal Stasis or secondary slot)
            if (CatAbilityHandler.Instance != null)
            {
                if (CatAbilityHandler.Instance.TryExecuteAbility("temporal_stasis") ||
                    CatAbilityHandler.Instance.TryExecuteSlot(1))
                {
                    return;
                }
            }

            // Fallback path: CatQuantumAbilities
            if (CatQuantumAbilities.Instance != null)
            {
                CatQuantumAbilities.Instance.TryTriggerDash();
            }
        }
    }
}
