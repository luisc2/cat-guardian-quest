using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatKeeper.Controls
{
    /// <summary>
    /// Joystick virtual dinâmico para mira e disparo contínuo estilo twin-stick mobile.
    /// Ao arrastar o analógico direito, aponta o jogador e dispara automaticamente.
    /// </summary>
    public sealed class CyberpunkTwinStickController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Hierarchy References")]
        [SerializeField] private RectTransform _joystickBase;
        [SerializeField] private RectTransform _joystickHandle;
        [SerializeField] private CanvasGroup _canvasGroup;

        [Header("Aim & Shoot Settings")]
        [SerializeField] private float _handleRange = 65f;
        [SerializeField] private float _deadZone = 0.15f;
        [SerializeField] private bool _autoShootWhileAiming = true;

        [Header("Output Vectors")]
        public Vector2 InputDirection { get; private set; }
        public bool IsAiming { get; private set; }

        private Vector2 _startPosition;
        private Camera _uiCamera;

        public delegate void FireEvent(Vector2 aimDirection);
        public static event FireEvent OnAimFired;
        public static event System.Action OnAimReleased;

        private void Awake()
        {
            if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
            Canvas canvas = GetComponentInParent<Canvas>();
            _uiCamera = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;

            if (_joystickBase != null)
                _startPosition = _joystickBase.anchoredPosition;

            // Mantém sutilmente transparente até o toque
            SetAlpha(0.45f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            IsAiming = true;
            SetAlpha(0.95f);

            // Posiciona a base exatamente onde o polegar encostou na tela
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform,
                eventData.position,
                _uiCamera,
                out Vector2 localPoint
            );

            if (_joystickBase != null)
                _joystickBase.anchoredPosition = localPoint;

            UpdateHandle(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateHandle(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsAiming = false;
            InputDirection = Vector2.zero;

            if (_joystickHandle != null)
                _joystickHandle.anchoredPosition = Vector2.zero;

            if (_joystickBase != null)
                _joystickBase.anchoredPosition = _startPosition;

            SetAlpha(0.45f);
            OnAimReleased?.Invoke();
        }

        private void UpdateHandle(PointerEventData eventData)
        {
            if (_joystickBase == null || _joystickHandle == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _joystickBase, 
                eventData.position, 
                _uiCamera, 
                out Vector2 localPoint))
            {
                Vector2 direction = localPoint / _handleRange;
                if (direction.sqrMagnitude > 1f)
                    direction.Normalize();

                _joystickHandle.anchoredPosition = direction * _handleRange;

                if (direction.magnitude > _deadZone)
                {
                    InputDirection = direction;
                    if (_autoShootWhileAiming)
                    {
                        OnAimFired?.Invoke(InputDirection);
                    }
                }
                else
                {
                    InputDirection = Vector2.zero;
                }
            }
        }

        private void SetAlpha(float alpha)
        {
            if (_canvasGroup != null)
                _canvasGroup.alpha = alpha;
        }
    }
}
