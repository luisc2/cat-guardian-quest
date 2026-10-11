using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatKeeper.UI
{
    public enum JoystickType
    {
        Movement,
        AimAndShoot
    }

    [RequireComponent(typeof(RectTransform))]
    public class CyberpunkJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Joystick Configuration")]
        [SerializeField] private JoystickType _joystickType = JoystickType.Movement;
        [SerializeField] private float _handleRange = 85f;
        [SerializeField] private bool _isFloating = true;

        [Header("UI Transforms")]
        [SerializeField] private RectTransform _backgroundRing;
        [SerializeField] private RectTransform _handleKnob;
        [SerializeField] private CanvasGroup _joystickCanvasGroup;

        [Header("Visual Feedback Elements")]
        [SerializeField] private Image _ringImage;
        [SerializeField] private Image _knobImage;
        [SerializeField] private Image _lockOverlayIcon; // Ícone holográfico de bloqueio

        [Header("Visual Styling")]
        [SerializeField] private Color _activeNeonColor = new Color(0.2f, 0.85f, 1f, 0.9f); // Ciano
        [SerializeField] private Color _lockedColor = new Color(1f, 0.2f, 0.2f, 0.4f);     // Vermelho
        [SerializeField] private float _idleAlpha = 0.25f;
        [SerializeField] private float _pressedAlpha = 0.85f;
        [SerializeField] private float _springBackSpeed = 25f; // Velocidade de retorno do Knob

        private Vector2 _inputVector = Vector2.zero;
        private Vector2 _defaultBackgroundPosition;
        private Canvas _parentCanvas;
        private Camera _uiCamera;
        private bool _isLocked = false;
        private bool _isDragging = false;

        public Vector2 InputDirection => _inputVector;
        public float Horizontal => _inputVector.x;
        public float Vertical => _inputVector.y;

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>();
            _uiCamera = _parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _parentCanvas.worldCamera;

            if (_backgroundRing != null)
            {
                _defaultBackgroundPosition = _backgroundRing.anchoredPosition;
            }

            SetVisualAlpha(_idleAlpha);
            UpdateLockState(false);
        }

        private void OnEnable()
        {
            if (_joystickType == JoystickType.AimAndShoot)
            {
                // Correção: Inscrito no evento real da nossa arquitetura
                CatSystem.OnCatStateChanged += HandleCatStateChanged;
            }
        }

        private void OnDisable()
        {
            if (_joystickType == JoystickType.AimAndShoot)
            {
                CatSystem.OnCatStateChanged -= HandleCatStateChanged;
            }
        }

        private void Update()
        {
            // Melhoria (Game Feel): Retorno elástico suave do Knob (Mola) ao invés de snap duro
            if (!_isDragging && _handleKnob != null && _handleKnob.anchoredPosition.sqrMagnitude > 0.1f)
            {
                _handleKnob.anchoredPosition = Vector2.Lerp(_handleKnob.anchoredPosition, Vector2.zero, Time.deltaTime * _springBackSpeed);
            }
        }

        [Header("Quantum Synergy Styling")]
        [SerializeField] private Color _synergyNeonColor = new Color(1f, 0.65f, 0.15f, 0.95f); // Amber / Quantum Synergy

        private void HandleCatStateChanged(CatSystem.CatState state)
        {
            // One-Handed Firing Edition: Shooting is ENABLED while holding the cat (with quantum synergy)
            bool isHeld = (state == CatSystem.CatState.Held);
            UpdateSynergyState(isHeld);
        }

        private void UpdateSynergyState(bool isSynergy)
        {
            _isLocked = false;
            Color targetColor = isSynergy ? _synergyNeonColor : _activeNeonColor;
            if (_ringImage != null) _ringImage.color = targetColor;
            if (_knobImage != null) _knobImage.color = targetColor;
            if (_lockOverlayIcon != null) _lockOverlayIcon.gameObject.SetActive(false);
        }

        private void UpdateLockState(bool locked)
        {
            _isLocked = locked;
            if (_ringImage != null) _ringImage.color = locked ? _lockedColor : _activeNeonColor;
            if (_knobImage != null) _knobImage.color = locked ? _lockedColor : _activeNeonColor;
            if (_lockOverlayIcon != null) _lockOverlayIcon.gameObject.SetActive(locked);

            if (locked)
            {
                _inputVector = Vector2.zero;
                _isDragging = false;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isLocked)
            {
                // Melhoria (Game Feel): Haptic Feedback negativo se tentar atirar com o gato no colo
                CatKeeper.Core.MobileHaptics.TriggerLightImpact(); 
                return;
            }

            _isDragging = true;
            SetVisualAlpha(_pressedAlpha);

            if (_isFloating && _backgroundRing != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)_parentCanvas.transform, 
                    eventData.position, 
                    _uiCamera, 
                    out Vector2 localPoint
                );
                _backgroundRing.anchoredPosition = localPoint;
            }

            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_isLocked || _backgroundRing == null || _handleKnob == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _backgroundRing, 
                eventData.position, 
                _uiCamera, 
                out Vector2 position))
            {
                Vector2 rawDir = position;
                float distance = rawDir.magnitude;
                _inputVector = distance > _handleRange ? rawDir.normalized : rawDir / _handleRange;

                _handleKnob.anchoredPosition = _inputVector * _handleRange;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isDragging = false;
            _inputVector = Vector2.zero;

            if (_isFloating && _backgroundRing != null)
            {
                _backgroundRing.anchoredPosition = _defaultBackgroundPosition;
            }

            SetVisualAlpha(_idleAlpha);
        }

        private void SetVisualAlpha(float alpha)
        {
            if (_joystickCanvasGroup != null)
            {
                _joystickCanvasGroup.alpha = alpha;
            }
        }
    }
}
