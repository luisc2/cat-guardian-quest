using UnityEngine;

namespace CatKeeper.UI
{
    /// <summary>
    /// SafeAreaFitter — Adjusts RectTransform anchors to respect hardware screen safe area (notches, hole-punch cameras, home bars).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [Header("Edge Insets")]
        [Tooltip("Respect safe area on left edge (e.g. landscape phone notch).")]
        [SerializeField] private bool _applyLeft = true;

        [Tooltip("Respect safe area on right edge (e.g. landscape phone home bar / notch).")]
        [SerializeField] private bool _applyRight = true;

        [Tooltip("Respect safe area on top edge (e.g. status bar / punch hole).")]
        [SerializeField] private bool _applyTop = true;

        [Tooltip("Respect safe area on bottom edge (e.g. swipe-up home indicator).")]
        [SerializeField] private bool _applyBottom = true;

        [Header("Additional Padding")]
        [Tooltip("Extra margin in pixels applied inside the safe area for bezel comfort.")]
        [SerializeField] private Vector2 _additionalMargin = Vector2.zero;

#if UNITY_EDITOR
        [Header("Editor Simulation")]
        [Tooltip("Simulates hardware notch in Editor Game view for testing responsive layout.")]
        [SerializeField] private bool _simulateInEditor = false;
        [SerializeField] private Rect _simulatedSafeArea = new Rect(80f, 40f, 1760f, 1000f);
#endif

        private RectTransform _rectTransform;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void OnEnable()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            Rect currentSafeArea = GetEffectiveSafeArea();
            if (_lastSafeArea != currentSafeArea || _lastScreenSize.x != Screen.width || _lastScreenSize.y != Screen.height)
            {
                ApplySafeArea();
            }
        }

        [ContextMenu("Apply Safe Area Now")]
        public void Refresh()
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private Rect GetEffectiveSafeArea()
        {
#if UNITY_EDITOR
            if (_simulateInEditor)
            {
                return _simulatedSafeArea;
            }
#endif
            return Screen.safeArea;
        }

        private void ApplySafeArea()
        {
            if (_rectTransform == null) return;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safeArea = GetEffectiveSafeArea();
            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = Vector2.zero;
            Vector2 anchorMax = Vector2.one;

            if (_applyLeft)
            {
                anchorMin.x = safeArea.xMin / Screen.width;
            }
            if (_applyBottom)
            {
                anchorMin.y = safeArea.yMin / Screen.height;
            }
            if (_applyRight)
            {
                anchorMax.x = safeArea.xMax / Screen.width;
            }
            if (_applyTop)
            {
                anchorMax.y = safeArea.yMax / Screen.height;
            }

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = new Vector2(_additionalMargin.x, _additionalMargin.y);
            _rectTransform.offsetMax = new Vector2(-_additionalMargin.x, -_additionalMargin.y);
        }
    }
}
