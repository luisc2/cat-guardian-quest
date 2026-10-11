using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace CatKeeper
{
    /// <summary>
    /// Dynamic world-space billboarding mini health bar for enemies.
    /// Automatically manages a lightweight canvas that faces the camera,
    /// fades in upon taking damage, and smoothly hides after 3 seconds of peace.
    /// Fully zero-GC and polymorphic (attaches to any enemy with EnemyHealth).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyHealthBarBillboard : MonoBehaviour
    {
        [Header("Positioning")]
        [Tooltip("Height offset above root. If <= 0, automatically computed from collider/renderers.")]
        [SerializeField] private float heightOffset = 0f;
        [SerializeField] private float headMargin = 0.25f;
        [SerializeField] private Vector2 barSize = new Vector2(1.0f, 0.12f);

        [Header("Colors")]
        [SerializeField] private Color healthyColor = new Color(0.2f, 1.0f, 0.5f, 1f);
        [SerializeField] private Color criticalColor = new Color(1.0f, 0.2f, 0.3f, 1f);
        [SerializeField] private Color backgroundColor = new Color(0.08f, 0.09f, 0.12f, 0.85f);

        [Header("Timing")]
        [SerializeField] private float displayDuration = 3.0f;
        [SerializeField] private float fadeSpeed = 4.0f;

        private EnemyHealth _health;
        private Transform _camTransform;
        private Canvas _worldCanvas;
        private CanvasGroup _canvasGroup;
        private Image _bgImage;
        private Image _fillImage;
        private RectTransform _rootRect;

        private float _targetFraction = 1f;
        private float _currentFraction = 1f;
        private float _hideTimer = 0f;
        private bool _isInitialized = false;

        private Vector3 _localAnchorOffset = Vector3.zero;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            ResolveAnchorOffset();
            BuildBarHierarchy();
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.OnHealthChanged += HandleHealthChanged;
            }

            ResetBarState();
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnHealthChanged -= HandleHealthChanged;
            }

            ResetBarState();
        }

        private void ResetBarState()
        {
            _targetFraction = 1f;
            _currentFraction = 1f;
            _hideTimer = 0f;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
            }
            if (_fillImage != null)
            {
                _fillImage.fillAmount = 1f;
            }
        }

        private void Start()
        {
            ResolveCamera();
            ResolveAnchorOffset();
        }

        private CatKeeper.Core.IMapAnchors _mapAnchors;

        [Inject]
        public void Construct(CatKeeper.Core.IMapAnchors mapAnchors)
        {
            _mapAnchors = mapAnchors;
        }

        private void ResolveCamera()
        {
            if (_mapAnchors != null && _mapAnchors.ActiveCamera != null)
            {
                _camTransform = _mapAnchors.ActiveCamera.transform;
            }
            else if (Camera.main != null)
            {
                _camTransform = Camera.main.transform;
            }
        }

        private void ResolveAnchorOffset()
        {
            float targetHeight = heightOffset;
            float centerX = 0f;
            float centerZ = 0f;

            var col = GetComponent<CapsuleCollider>();
            if (col != null)
            {
                float colTop = col.center.y + (col.height * 0.5f);
                if (targetHeight <= 0.05f)
                {
                    targetHeight = colTop + headMargin;
                }
                centerX = col.center.x;
                centerZ = col.center.z;
            }
            else
            {
                var rends = GetComponentsInChildren<Renderer>();
                float maxTop = 0f;
                bool foundRend = false;
                foreach (var r in rends)
                {
                    if (r.name == "CarriedCatVisual" || r.name == "HealthBar_Billboard") continue;
                    float topY = r.bounds.max.y - transform.position.y;
                    if (!foundRend || topY > maxTop)
                    {
                        maxTop = topY;
                        centerX = r.bounds.center.x - transform.position.x;
                        centerZ = r.bounds.center.z - transform.position.z;
                        foundRend = true;
                    }
                }

                if (foundRend && targetHeight <= 0.05f)
                {
                    targetHeight = maxTop + headMargin;
                }
            }

            if (targetHeight <= 0.05f)
            {
                targetHeight = 1.8f;
            }

            _localAnchorOffset = new Vector3(centerX, targetHeight, centerZ);

            if (_rootRect != null)
            {
                _rootRect.localPosition = _localAnchorOffset;
            }
        }

        private void LateUpdate()
        {
            if (_camTransform == null)
            {
                ResolveCamera();
                if (_camTransform == null) return;
            }

            // Billboard towards camera
            if (_rootRect != null)
            {
                _rootRect.position = transform.position + Vector3.up * _localAnchorOffset.y;
                _rootRect.rotation = _camTransform.rotation;

                // Compensate parent scale to preserve crisp, uniform bar size on any enemy scale
                Vector3 lossy = transform.lossyScale;
                if (lossy.x > 0.001f && lossy.y > 0.001f && lossy.z > 0.001f)
                {
                    _rootRect.localScale = new Vector3(1f / lossy.x, 1f / lossy.y, 1f / lossy.z);
                }
            }

            // Smooth fill transition
            if (Mathf.Abs(_currentFraction - _targetFraction) > 0.005f)
            {
                _currentFraction = Mathf.MoveTowards(_currentFraction, _targetFraction, Time.deltaTime * 3f);
                if (_fillImage != null)
                {
                    _fillImage.fillAmount = _currentFraction;
                    _fillImage.color = Color.Lerp(criticalColor, healthyColor, _currentFraction);
                }
            }

            // Alpha fade timing
            if (_hideTimer > 0f)
            {
                _hideTimer -= Time.deltaTime;
                if (_canvasGroup != null && _canvasGroup.alpha < 1f)
                {
                    _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, 1f, Time.deltaTime * fadeSpeed);
                }
            }
            else
            {
                if (_canvasGroup != null && _canvasGroup.alpha > 0f)
                {
                    _canvasGroup.alpha = Mathf.MoveTowards(_canvasGroup.alpha, 0f, Time.deltaTime * fadeSpeed * 0.5f);
                }
            }
        }

        private void HandleHealthChanged(float fraction)
        {
            _targetFraction = Mathf.Clamp01(fraction);
            _hideTimer = displayDuration;

            if (_canvasGroup != null && fraction < 0.999f)
            {
                _canvasGroup.alpha = 1f;
            }

            // If dead, fade instantly
            if (fraction <= 0f)
            {
                _hideTimer = 0f;
                if (_canvasGroup != null) _canvasGroup.alpha = 0f;
            }
        }

        private void BuildBarHierarchy()
        {
            if (_isInitialized) return;

            // Container GameObject
            GameObject barGO = new GameObject("HealthBar_Billboard", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            barGO.transform.SetParent(transform, false);
            barGO.transform.localPosition = _localAnchorOffset;

            _worldCanvas = barGO.GetComponent<Canvas>();
            _worldCanvas.renderMode = RenderMode.WorldSpace;

            _canvasGroup = barGO.GetComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            _rootRect = barGO.GetComponent<RectTransform>();
            _rootRect.sizeDelta = barSize;
            _rootRect.localScale = Vector3.one;

            // Background
            GameObject bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(_rootRect, false);
            RectTransform bgRect = bgGO.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;

            _bgImage = bgGO.GetComponent<Image>();
            _bgImage.color = backgroundColor;
            _bgImage.raycastTarget = false;

            // Fill
            GameObject fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(_rootRect, false);
            RectTransform fillRect = fillGO.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0.04f, 0.15f);
            fillRect.anchorMax = new Vector2(0.96f, 0.85f);
            fillRect.sizeDelta = Vector2.zero;

            _fillImage = fillGO.GetComponent<Image>();
            _fillImage.type = Image.Type.Filled;
            _fillImage.fillMethod = Image.FillMethod.Horizontal;
            _fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            _fillImage.color = healthyColor;
            _fillImage.raycastTarget = false;

            _isInitialized = true;
        }
    }
}
