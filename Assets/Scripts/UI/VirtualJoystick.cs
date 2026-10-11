using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatKeeper
{
    /// <summary>
    /// VirtualJoystick — Cyberpunk floating virtual joystick with procedural neon visuals.
    /// • Floating origin: captures touch anywhere in its capture zone and spawns at the touch position.
    /// • Neon rings & knobs generated procedurally via antialiased smoothstep circular textures (zero external assets).
    /// • Visual feedback states: Idle (hidden/faded), Pressed (75% alpha + glow), Dragged (clamped vector), Release (smooth 0.15s fade).
    /// • Vulnerability pulse: rings pulse subtly when the Quantum Cat is being held.
    /// • Sensory haptics: 10ms light impact on touch down.
    /// • Pure event-driven zero-GC design.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public enum JoystickVisualTheme
        {
            MovementCyan,
            CombatMagenta
        }

        [Header("Ergonomics & Mechanics")]
        [SerializeField] private JoystickVisualTheme visualTheme = JoystickVisualTheme.MovementCyan;
        [SerializeField] private float radius = 140f;
        [SerializeField] private float deadZoneNormalized = 0.08f;
        [SerializeField] private float springSpeed = 24f;
        [SerializeField] private float fadeDuration = 0.15f;

        [Header("Hierarchy References")]
        [SerializeField] private RectTransform containerRect;
        [SerializeField] private RectTransform ringRect;
        [SerializeField] private RectTransform knobRect;
        [SerializeField] private CanvasGroup joystickCanvasGroup;
        [SerializeField] private Image ringImage;
        [SerializeField] private Image knobImage;

        // ── Public API ────────────────────────────────────────────────────────
        public Vector2 Output { get; private set; } = Vector2.zero;
        public Vector2 Value => Output; // Compatibility with legacy calls
        public bool IsHeld { get; private set; } = false;

        public event Action<Vector2> OnOutputChanged;
        public event Action<Vector2> OnValueChanged; // Compatibility
        public event Action OnPointerDownEvent;
        public event Action OnPointerUpEvent;

        // ── Procedural Sprite Cache (Static, zero GC allocation per instance) ───
        private static readonly Dictionary<Color32, Sprite> _ringSpriteCache = new Dictionary<Color32, Sprite>();
        private static readonly Dictionary<Color32, Sprite> _knobSpriteCache = new Dictionary<Color32, Sprite>();

        // Cyberpunk Neon Color Palette
        public static readonly Color CyanNeon = new Color(0.133f, 0.827f, 0.933f, 1f);     // #22D3EE
        public static readonly Color MagentaNeon = new Color(0.941f, 0.208f, 0.620f, 1f);  // #F0359E
        public static readonly Color AmberSynergy = new Color(1.0f, 0.65f, 0.15f, 1f);     // Vulnerability pulse

        private Canvas _parentCanvas;
        private Camera _uiCamera;
        private Coroutine _fadeCoroutine;
        private bool _isCatHeld = false;
        private Vector3 _originalRingScale = Vector3.one;

        private void Awake()
        {
            if (containerRect == null)
            {
                containerRect = GetComponent<RectTransform>();
            }

            _parentCanvas = GetComponentInParent<Canvas>();
            _uiCamera = (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _parentCanvas.worldCamera
                : null;

            EnsureVisualComponents();
            ApplyProceduralTheme();
            EnsureResponsiveTouchZone();

            if (joystickCanvasGroup != null)
            {
                joystickCanvasGroup.alpha = 0f; // Hidden until touched (Floating origin)
            }
        }

        private void EnsureResponsiveTouchZone()
        {
            if (containerRect == null) return;

            // Expand tiny touch zones (e.g. legacy 185x185 squares) to full responsive half-screen zones
            // eliminating any height ceiling or boundaries when dragging
            if (containerRect.sizeDelta.x > 0 && containerRect.sizeDelta.x < 400f)
            {
                bool isRight = gameObject.name.ToLower().Contains("aim") || visualTheme == JoystickVisualTheme.CombatMagenta;
                containerRect.anchorMin = isRight ? new Vector2(0.5f, 0f) : new Vector2(0f, 0f);
                containerRect.anchorMax = isRight ? new Vector2(1f, 1f) : new Vector2(0.5f, 1f);
                containerRect.offsetMin = Vector2.zero;
                containerRect.offsetMax = Vector2.zero;
                containerRect.pivot = new Vector2(0.5f, 0.5f);

                // Send beneath action buttons so buttons remain clickable on top
                transform.SetAsFirstSibling();
            }
        }

        private void OnEnable()
        {
            CatSystem.OnCatStateChanged += HandleCatStateChanged;
            if (CatSystem.Instance != null)
            {
                _isCatHeld = (CatSystem.Instance.State == CatSystem.CatState.Held);
            }
        }

        private void OnDisable()
        {
            CatSystem.OnCatStateChanged -= HandleCatStateChanged;
            if (IsHeld)
            {
                OnPointerUp(null);
            }
        }

        private void Update()
        {
            // Spring-back knob when released
            if (!IsHeld && knobRect != null && knobRect.anchoredPosition.sqrMagnitude > 0.05f)
            {
                knobRect.anchoredPosition = Vector2.Lerp(knobRect.anchoredPosition, Vector2.zero, Time.unscaledDeltaTime * springSpeed);
            }

            // Subtle vulnerability pulse when holding the cat
            if (_isCatHeld && ringRect != null && visualTheme == JoystickVisualTheme.MovementCyan)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.06f;
                ringRect.localScale = _originalRingScale * pulse;
            }
            else if (ringRect != null && ringRect.localScale != _originalRingScale)
            {
                ringRect.localScale = Vector3.Lerp(ringRect.localScale, _originalRingScale, Time.unscaledDeltaTime * 10f);
            }
        }

        private void HandleCatStateChanged(CatSystem.CatState state)
        {
            _isCatHeld = (state == CatSystem.CatState.Held);
            if (ringImage != null && visualTheme == JoystickVisualTheme.MovementCyan)
            {
                Color targetCol = _isCatHeld ? AmberSynergy : CyanNeon;
                ringImage.sprite = GetOrCreateRingSprite(targetCol);
                ringImage.color = Color.white;
            }
        }

        // ── Touch Event Handlers ──────────────────────────────────────────────
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null) return;

            IsHeld = true;
            OnPointerDownEvent?.Invoke();

            // Sensory Haptics (10ms light impact)
            CatKeeper.Core.MobileHaptics.TriggerLightImpact();

            // Reposition the floating ring to touch location
            if (ringRect != null && _parentCanvas != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    containerRect,
                    eventData.position,
                    _uiCamera,
                    out Vector2 localPoint);

                ringRect.anchoredPosition = localPoint;
            }

            if (knobRect != null)
            {
                knobRect.anchoredPosition = Vector2.zero;
            }

            // Fade in smoothly to 0.75f alpha
            FadeTo(0.75f, fadeDuration);

            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData == null || !IsHeld || ringRect == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                ringRect,
                eventData.position,
                _uiCamera,
                out Vector2 localPoint))
            {
                float dist = localPoint.magnitude;
                float clampedDist = Mathf.Min(dist, radius);
                Vector2 dir = dist > 0.001f ? (localPoint / dist) : Vector2.zero;

                if (knobRect != null)
                {
                    knobRect.anchoredPosition = dir * clampedDist;
                }

                // Calculate normalized output respecting dead zone
                float normalizedDist = dist / radius;
                Vector2 newOutput = Vector2.zero;

                if (normalizedDist > deadZoneNormalized)
                {
                    float scaled = Mathf.Clamp01((normalizedDist - deadZoneNormalized) / (1f - deadZoneNormalized));
                    newOutput = dir * scaled;
                }

                if ((newOutput - Output).sqrMagnitude > 0.0001f)
                {
                    Output = newOutput;
                    OnOutputChanged?.Invoke(Output);
                    OnValueChanged?.Invoke(Output);
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsHeld = false;

            if (Output != Vector2.zero)
            {
                Output = Vector2.zero;
                OnOutputChanged?.Invoke(Vector2.zero);
                OnValueChanged?.Invoke(Vector2.zero);
            }

            OnPointerUpEvent?.Invoke();

            // Fade out smoothly
            FadeTo(0f, fadeDuration);
        }

        private void FadeTo(float targetAlpha, float duration)
        {
            if (joystickCanvasGroup == null) return;
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(CoFade(targetAlpha, duration));
        }

        private IEnumerator CoFade(float targetAlpha, float duration)
        {
            float start = joystickCanvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                joystickCanvasGroup.alpha = Mathf.Lerp(start, targetAlpha, elapsed / duration);
                yield return null;
            }

            joystickCanvasGroup.alpha = targetAlpha;
            _fadeCoroutine = null;
        }

        // ── Procedural Texture & Visual Generation ─────────────────────────────
        private void EnsureVisualComponents()
        {
            // Transparent image on this capture zone to receive raycasts
            Image captureImg = GetComponent<Image>();
            if (captureImg == null)
            {
                captureImg = gameObject.AddComponent<Image>();
            }
            captureImg.color = Color.clear;
            captureImg.raycastTarget = true;

            if (ringRect == null)
            {
                Transform foundRing = transform.Find("Ring");
                if (foundRing != null) ringRect = foundRing.GetComponent<RectTransform>();
            }

            if (ringRect == null)
            {
                GameObject ringGo = new GameObject("Ring", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
                ringGo.transform.SetParent(transform, false);
                ringRect = ringGo.GetComponent<RectTransform>();
                ringRect.sizeDelta = new Vector2(radius * 2f, radius * 2f);
                ringRect.pivot = new Vector2(0.5f, 0.5f);
                ringRect.anchorMin = new Vector2(0.5f, 0.5f);
                ringRect.anchorMax = new Vector2(0.5f, 0.5f);
                ringRect.anchoredPosition = Vector2.zero;
            }

            _originalRingScale = ringRect.localScale;

            if (joystickCanvasGroup == null)
            {
                joystickCanvasGroup = ringRect.GetComponent<CanvasGroup>();
                if (joystickCanvasGroup == null) joystickCanvasGroup = ringRect.gameObject.AddComponent<CanvasGroup>();
            }
            joystickCanvasGroup.blocksRaycasts = false;
            joystickCanvasGroup.interactable = false;

            if (ringImage == null)
            {
                ringImage = ringRect.GetComponent<Image>();
                ringImage.raycastTarget = false;
            }

            if (knobRect == null)
            {
                Transform foundKnob = ringRect.transform.Find("Knob");
                if (foundKnob != null) knobRect = foundKnob.GetComponent<RectTransform>();
            }

            if (knobRect == null)
            {
                GameObject knobGo = new GameObject("Knob", typeof(RectTransform), typeof(Image));
                knobGo.transform.SetParent(ringRect.transform, false);
                knobRect = knobGo.GetComponent<RectTransform>();
                float knobSize = radius * 0.70f;
                knobRect.sizeDelta = new Vector2(knobSize, knobSize);
                knobRect.pivot = new Vector2(0.5f, 0.5f);
                knobRect.anchorMin = new Vector2(0.5f, 0.5f);
                knobRect.anchorMax = new Vector2(0.5f, 0.5f);
                knobRect.anchoredPosition = Vector2.zero;
            }

            if (knobImage == null)
            {
                knobImage = knobRect.GetComponent<Image>();
                knobImage.raycastTarget = false;
            }
        }

        private void ApplyProceduralTheme()
        {
            Color neonColor = (visualTheme == JoystickVisualTheme.MovementCyan) ? CyanNeon : MagentaNeon;

            if (ringImage != null)
            {
                ringImage.sprite = GetOrCreateRingSprite(neonColor);
                ringImage.color = Color.white;
            }

            if (knobImage != null)
            {
                knobImage.sprite = GetOrCreateKnobSprite(neonColor);
                knobImage.color = Color.white;
            }
        }

        /// <summary>
        /// Generates a procedural antialiased ring sprite (dark translucent fill + bright glowing border).
        /// </summary>
        public static Sprite GetOrCreateRingSprite(Color neonColor)
        {
            Color32 key = neonColor;
            if (_ringSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Procedural_Neon_Ring",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float center = size * 0.5f;
            float maxR = center - 2f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float normD = d / maxR;

                    if (normD > 1.02f)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else
                    {
                        // Outer antialiased falloff
                        float outerAlpha = Mathf.Clamp01((1.0f - normD) / 0.04f);

                        if (normD >= 0.88f)
                        {
                            // Outer neon border ring (high emission)
                            float borderNorm = (normD - 0.88f) / 0.12f;
                            float borderGlow = Mathf.Sin(borderNorm * Mathf.PI);
                            Color c = Color.Lerp(neonColor, Color.white, borderGlow * 0.6f);
                            c.a = outerAlpha * 0.90f;
                            pixels[y * size + x] = c;
                        }
                        else
                        {
                            // Inner subtle cybernetic fill (dark with ~35% alpha)
                            Color darkFill = new Color(0.02f, 0.05f, 0.08f, 0.35f);
                            pixels[y * size + x] = darkFill * outerAlpha;
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _ringSpriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// Generates a procedural antialiased solid circular knob sprite with bright center gradient.
        /// </summary>
        public static Sprite GetOrCreateKnobSprite(Color neonColor)
        {
            Color32 key = neonColor;
            if (_knobSpriteCache.TryGetValue(key, out Sprite cached) && cached != null)
            {
                return cached;
            }

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Procedural_Neon_Knob",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float center = size * 0.5f;
            float maxR = center - 2f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center;
                    float dy = y + 0.5f - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float normD = d / maxR;

                    if (normD > 1.02f)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else
                    {
                        float alpha = Mathf.Clamp01((1.0f - normD) / 0.05f);
                        // Subtle center highlight
                        float centerCore = Mathf.Clamp01(1.0f - (normD * 1.3f));
                        Color c = Color.Lerp(neonColor, Color.white, centerCore * 0.75f);
                        c.a = alpha * 0.95f;
                        pixels[y * size + x] = c;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _knobSpriteCache[key] = sprite;
            return sprite;
        }
    }
}
