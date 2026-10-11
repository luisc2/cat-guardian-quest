using System;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.UI
{
    public enum ActionButtonAbilityType
    {
        Standard,
        Dash,
        EMP,
        TossCat,
        Shoot,
        Reload
    }

    /// <summary>
    /// TacticalActionButton — Professional sci-fi tactical action button.
    /// Features:
    /// • Tactile scale punch (0.90x on press, spring bounce on release)
    /// • Radial 360° cooldown wipe overlay with digital countdown timer
    /// • Contextual ability state (dimmed/disabled when locked or off-cooldown)
    /// • Mobile haptics & audio click response
    /// • Zero-GC runtime updates
    /// </summary>
    [DisallowMultipleComponent]
    public class TacticalActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [Header("Ability Configuration")]
        [SerializeField] private ActionButtonAbilityType abilityType = ActionButtonAbilityType.Standard;

        [Header("UI Visuals")]
        [SerializeField] private Image buttonBackground;
        [SerializeField] private Image cooldownOverlay;
        [SerializeField] private TextMeshProUGUI cooldownText;
        [SerializeField] private CanvasGroup buttonCanvasGroup;

        [Header("Juice & Game Feel")]
        [SerializeField] private float pressScale = 0.90f;
        [SerializeField] private float springSpeed = 24f;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color pressedGlowColor = new Color(1.3f, 1.3f, 1.3f, 1f);
        [SerializeField] private float disabledAlpha = 0.45f;
        [SerializeField] private float enabledAlpha = 1.0f;

        [Header("Events")]
        public UnityEvent onClick = new UnityEvent();
        public UnityEvent onPointerDown = new UnityEvent();
        public UnityEvent onPointerUp = new UnityEvent();

        private Vector3 _baseScale;
        private Vector3 _targetScale;
        private bool _isPressed;
        private readonly StringBuilder _sb = new StringBuilder(8);

        public bool IsPressed => _isPressed;
        public ActionButtonAbilityType AbilityType => abilityType;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _targetScale = _baseScale;

            if (buttonCanvasGroup == null)
            {
                buttonCanvasGroup = GetComponent<CanvasGroup>();
            }

            if (buttonBackground == null)
            {
                buttonBackground = GetComponent<Image>();
            }

            if (cooldownOverlay != null)
            {
                cooldownOverlay.type = Image.Type.Filled;
                cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
                cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
                cooldownOverlay.fillClockwise = false;
                cooldownOverlay.raycastTarget = false;
            }

            if (cooldownText != null)
            {
                cooldownText.raycastTarget = false;
                cooldownText.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            // Smooth elastic scale lerp
            if (Vector3.SqrMagnitude(transform.localScale - _targetScale) > 0.0001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * springSpeed);
            }

            UpdateAbilityCooldownState();
        }

        private void UpdateAbilityCooldownState()
        {
            float cdFrac = 0f;
            float remainingSeconds = 0f;
            bool canUse = true;

            var qa = CatQuantumAbilities.Instance;

            switch (abilityType)
            {
                case ActionButtonAbilityType.Dash:
                    if (qa != null)
                    {
                        cdFrac = qa.DashCooldownProgress;
                        remainingSeconds = cdFrac * 3.5f;
                        canUse = qa.CanUseDash;
                    }
                    break;

                case ActionButtonAbilityType.EMP:
                    if (qa != null)
                    {
                        cdFrac = qa.EMPCooldownProgress;
                        remainingSeconds = cdFrac * 12.0f;
                        canUse = qa.CanUseEMP;
                    }
                    break;

                case ActionButtonAbilityType.TossCat:
                    var cs = CatSystem.Instance;
                    canUse = (cs != null && cs.State == CatSystem.CatState.Held);
                    break;

                case ActionButtonAbilityType.Shoot:
                case ActionButtonAbilityType.Reload:
                case ActionButtonAbilityType.Standard:
                default:
                    cdFrac = 0f;
                    break;
            }

            // Update radial cooldown overlay
            if (cooldownOverlay != null)
            {
                if (Mathf.Abs(cooldownOverlay.fillAmount - cdFrac) > 0.005f)
                {
                    cooldownOverlay.fillAmount = cdFrac;
                }
                cooldownOverlay.gameObject.SetActive(cdFrac > 0.005f);
            }

            // Update cooldown text
            if (cooldownText != null)
            {
                if (cdFrac > 0.05f && remainingSeconds > 0.1f)
                {
                    if (!cooldownText.gameObject.activeSelf) cooldownText.gameObject.SetActive(true);

                    // Zero-GC text format
                    _sb.Clear();
                    _sb.Append((int)remainingSeconds);
                    _sb.Append('.');
                    _sb.Append((int)((remainingSeconds * 10f) % 10));
                    _sb.Append('s');
                    cooldownText.SetText(_sb);
                }
                else
                {
                    if (cooldownText.gameObject.activeSelf) cooldownText.gameObject.SetActive(false);
                }
            }

            // Update interactive alpha
            if (buttonCanvasGroup != null)
            {
                float targetAlpha = (canUse && cdFrac <= 0.01f) ? enabledAlpha : disabledAlpha;
                if (Mathf.Abs(buttonCanvasGroup.alpha - targetAlpha) > 0.02f)
                {
                    buttonCanvasGroup.alpha = Mathf.Lerp(buttonCanvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 10f);
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            _targetScale = _baseScale * pressScale;

            if (buttonBackground != null)
            {
                buttonBackground.color = normalColor * pressedGlowColor;
            }

            CatKeeper.Core.MobileHaptics.TriggerLightImpact();
            onPointerDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            // Spring bounce on release
            _targetScale = _baseScale * 1.05f;
            transform.localScale = _baseScale * 1.05f;
            _targetScale = _baseScale;

            if (buttonBackground != null)
            {
                buttonBackground.color = normalColor;
            }

            onPointerUp?.Invoke();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            onClick?.Invoke();
        }

        public void Configure(ActionButtonAbilityType type, Image bg, Image overlay, TextMeshProUGUI cdTxt, CanvasGroup cg)
        {
            abilityType = type;
            buttonBackground = bg;
            cooldownOverlay = overlay;
            cooldownText = cdTxt;
            buttonCanvasGroup = cg;
            if (bg != null) normalColor = bg.color;
        }
    }
}
