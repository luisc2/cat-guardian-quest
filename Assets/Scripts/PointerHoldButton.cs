using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatKeeper
{
    /// <summary>
    /// PointerHoldButton — Instantly responds to touch/mouse down and up.
    /// Visual feedback on press: scale punch + emission flash on the Image.
    /// Compatible with mobile multi-touch and twin-stick layouts.
    /// </summary>
    [DisallowMultipleComponent]
    public class PointerHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Events")]
        public UnityEvent onPointerDown = new UnityEvent();
        public UnityEvent onPointerUp   = new UnityEvent();

        [Header("Press Feedback")]
        [Tooltip("Scale multiplier applied when the button is pressed.")]
        [SerializeField] private float pressScale    = 0.88f;
        [Tooltip("How fast the scale punch animates in/out.")]
        [SerializeField] private float scaleSpeed    = 18f;
        [Tooltip("Brightness multiplier on the Image color when pressed (simulates glow).")]
        [SerializeField] private float pressedBrightness = 1.45f;

        // ── Private ───────────────────────────────────────────────────────────
        private Image   _image;
        private Color   _normalColor;
        private Vector3 _normalScale;
        private bool    _isPressed;
        private Coroutine _scaleRoutine;

        public bool IsPressed => _isPressed;

        private void Awake()
        {
            _normalScale = transform.localScale;
            _image = GetComponent<Image>();
            if (_image != null)
                _normalColor = _image.color;
        }

        // ── IPointerDownHandler ───────────────────────────────────────────────
        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            onPointerDown?.Invoke();
            StartScaleTween(pressScale);
            if (_image != null)
                _image.color = _normalColor * pressedBrightness;
        }

        // ── IPointerUpHandler ─────────────────────────────────────────────────
        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            onPointerUp?.Invoke();
            StartScaleTween(1f);
            if (_image != null)
                _image.color = _normalColor;
        }

        // ── Scale Punch ───────────────────────────────────────────────────────
        private void StartScaleTween(float targetMultiplier)
        {
            if (_scaleRoutine != null)
                StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(ScaleTo(_normalScale * targetMultiplier));
        }

        private IEnumerator ScaleTo(Vector3 target)
        {
            while (Vector3.SqrMagnitude(transform.localScale - target) > 0.0001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, target, Time.deltaTime * scaleSpeed);
                yield return null;
            }
            transform.localScale = target;
            _scaleRoutine = null;
        }
    }
}
