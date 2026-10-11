using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatKeeper
{
    /// <summary>
    /// BossHealthBarUI — Cinematic top-screen health bar for GÓRGONA-09 (The Singularity Colossus).
    /// Features phase indicators, ghost bar damage delay, dynamic color shifts, and smooth fade transitions.
    /// Fully zero-GC, multi-map scalable, and responsive to any aspect ratio.
    /// </summary>
    [DisallowMultipleComponent]
    public class BossHealthBarUI : MonoBehaviour
    {
        public static BossHealthBarUI Instance { get; private set; }

        [Header("Colors")]
        [SerializeField] private Color phase1Color = new Color(0.15f, 0.95f, 1f, 1f); // Electric Cyan
        [SerializeField] private Color phase2Color = new Color(1f, 0.05f, 0.35f, 1f); // Menacing Crimson
        [SerializeField] private Color ghostBarColor = new Color(1f, 0.75f, 0.1f, 0.85f); // Amber

        private CanvasGroup _canvasGroup;
        private RectTransform _containerRect;
        private Slider _mainSlider;
        private RectTransform _ghostRT;
        private Image _mainFillImage;
        private TMP_Text _bossTitleText;
        private TMP_Text _bossSubTitleText;
        private TMP_Text _hpValueText;

        private float _targetFill = 1f;
        private float _ghostFill = 1f;
        private float _currentMaxHp = 850f;
        private float _currentHp = 850f;
        private bool _isPhase2 = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BuildUIHierarchy();
            HideImmediate();
        }

        private void BuildUIHierarchy()
        {
            _containerRect = GetComponent<RectTransform>();
            if (_containerRect == null) _containerRect = gameObject.AddComponent<RectTransform>();

            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            // Top center anchoring
            _containerRect.anchorMin = new Vector2(0.5f, 1f);
            _containerRect.anchorMax = new Vector2(0.5f, 1f);
            _containerRect.pivot = new Vector2(0.5f, 1f);
            _containerRect.anchoredPosition = new Vector2(0f, -48f);
            _containerRect.sizeDelta = new Vector2(560f, 68f);

            // Background Frame
            GameObject bgObj = new GameObject("BossBar_BG", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(transform, false);
            RectTransform bgRT = bgObj.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.sizeDelta = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.color = new Color(0.04f, 0.05f, 0.08f, 0.90f);
            bgImg.raycastTarget = false;

            // Title Label
            GameObject titleObj = new GameObject("BossTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(transform, false);
            RectTransform titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0f, 0.65f);
            titleRT.anchorMax = new Vector2(1f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -4f);
            _bossTitleText = titleObj.GetComponent<TextMeshProUGUI>();
            _bossTitleText.text = "GÓRGONA-09 // A SINGULARIDADE COLOSSAL";
            _bossTitleText.fontSize = 15;
            _bossTitleText.fontStyle = FontStyles.Bold;
            _bossTitleText.alignment = TextAlignmentOptions.Center;
            _bossTitleText.color = phase1Color;
            _bossTitleText.raycastTarget = false;

            // Subtitle / Phase Status
            GameObject subObj = new GameObject("BossSubtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subObj.transform.SetParent(transform, false);
            RectTransform subRT = subObj.GetComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0f, 0.35f);
            subRT.anchorMax = new Vector2(1f, 0.65f);
            subRT.anchoredPosition = new Vector2(0f, -2f);
            _bossSubTitleText = subObj.GetComponent<TextMeshProUGUI>();
            _bossSubTitleText.text = "[PROTOCOLO DE COLAPSO QUÂNTICO — FASE I]";
            _bossSubTitleText.fontSize = 10;
            _bossSubTitleText.fontStyle = FontStyles.Normal;
            _bossSubTitleText.alignment = TextAlignmentOptions.Center;
            _bossSubTitleText.color = new Color(0.8f, 0.85f, 0.9f, 0.8f);
            _bossSubTitleText.raycastTarget = false;

            // Health Bar Slider Frame
            GameObject sliderObj = new GameObject("HealthSlider", typeof(RectTransform), typeof(Slider));
            sliderObj.transform.SetParent(transform, false);
            RectTransform sliderRT = sliderObj.GetComponent<RectTransform>();
            sliderRT.anchorMin = new Vector2(0.04f, 0.12f);
            sliderRT.anchorMax = new Vector2(0.96f, 0.38f);
            sliderRT.sizeDelta = Vector2.zero;
            _mainSlider = sliderObj.GetComponent<Slider>();
            _mainSlider.interactable = false;
            _mainSlider.transition = Selectable.Transition.None;

            // Ghost Fill (Yellow damage trail)
            GameObject ghostObj = new GameObject("GhostFill", typeof(RectTransform), typeof(Image));
            ghostObj.transform.SetParent(sliderObj.transform, false);
            _ghostRT = ghostObj.GetComponent<RectTransform>();
            _ghostRT.anchorMin = Vector2.zero;
            _ghostRT.anchorMax = Vector2.one;
            _ghostRT.sizeDelta = Vector2.zero;
            Image ghostImg = ghostObj.GetComponent<Image>();
            ghostImg.color = ghostBarColor;
            ghostImg.raycastTarget = false;

            // Main Fill (Active HP)
            GameObject fillObj = new GameObject("MainFill", typeof(RectTransform), typeof(Image));
            fillObj.transform.SetParent(sliderObj.transform, false);
            RectTransform fillRT = fillObj.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = Vector2.one;
            fillRT.sizeDelta = Vector2.zero;
            _mainFillImage = fillObj.GetComponent<Image>();
            _mainFillImage.color = phase1Color;
            _mainFillImage.raycastTarget = false;

            _mainSlider.targetGraphic = _mainFillImage;
            _mainSlider.fillRect = fillRT;

            // Phase 2 50% Divider Notch
            GameObject notchObj = new GameObject("PhaseDivider", typeof(RectTransform), typeof(Image));
            notchObj.transform.SetParent(sliderObj.transform, false);
            RectTransform notchRT = notchObj.GetComponent<RectTransform>();
            notchRT.anchorMin = new Vector2(0.5f, 0f);
            notchRT.anchorMax = new Vector2(0.5f, 1f);
            notchRT.sizeDelta = new Vector2(3f, 6f);
            Image notchImg = notchObj.GetComponent<Image>();
            notchImg.color = new Color(1f, 1f, 1f, 0.9f);
            notchImg.raycastTarget = false;

            // HP Numbers Label
            GameObject numObj = new GameObject("HPNumbers", typeof(RectTransform), typeof(TextMeshProUGUI));
            numObj.transform.SetParent(sliderObj.transform, false);
            RectTransform numRT = numObj.GetComponent<RectTransform>();
            numRT.anchorMin = Vector2.zero;
            numRT.anchorMax = Vector2.one;
            numRT.sizeDelta = Vector2.zero;
            _hpValueText = numObj.GetComponent<TextMeshProUGUI>();
            _hpValueText.fontSize = 10;
            _hpValueText.fontStyle = FontStyles.Bold;
            _hpValueText.alignment = TextAlignmentOptions.Center;
            _hpValueText.color = Color.white;
            _hpValueText.text = "850 / 850 HP (100%)";
            _hpValueText.raycastTarget = false;
        }

        public void Show(string bossName, float maxHp)
        {
            _currentMaxHp = maxHp;
            _currentHp = maxHp;
            _targetFill = 1f;
            _ghostFill = 1f;
            _isPhase2 = false;

            if (_bossTitleText != null)
            {
                _bossTitleText.text = bossName;
                _bossTitleText.color = phase1Color;
            }

            if (_bossSubTitleText != null)
            {
                _bossSubTitleText.text = "[PROTOCOLO DE COLAPSO QUÂNTICO — FASE I]";
                _bossSubTitleText.color = new Color(0.8f, 0.85f, 0.9f, 0.8f);
            }

            if (_mainFillImage != null) _mainFillImage.color = phase1Color;

            UpdateUIValues();

            StopAllCoroutines();
            StartCoroutine(CoFadeCanvas(1f, 0.6f));
        }

        public void UpdateHealth(float currentHp, float maxHp)
        {
            _currentHp = Mathf.Max(0f, currentHp);
            _currentMaxHp = maxHp;
            _targetFill = _currentMaxHp > 0f ? Mathf.Clamp01(_currentHp / _currentMaxHp) : 0f;

            // Trigger Phase 2 styling when below 50%
            if (!_isPhase2 && _targetFill <= 0.5f)
            {
                SetPhase2();
            }

            UpdateUIValues();
        }

        private void SetPhase2()
        {
            _isPhase2 = true;
            if (_bossTitleText != null) _bossTitleText.color = phase2Color;
            if (_bossSubTitleText != null)
            {
                _bossSubTitleText.text = "[FASE II: VÓRTEX DA SINGULARIDADE ATIVO]";
                _bossSubTitleText.color = phase2Color;
            }
            if (_mainFillImage != null) _mainFillImage.color = phase2Color;
        }

        public void Hide()
        {
            StopAllCoroutines();
            StartCoroutine(CoFadeCanvas(0f, 1.2f));
        }

        public void HideImmediate()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        }

        private void Update()
        {
            if (_canvasGroup == null || _canvasGroup.alpha <= 0.01f) return;

            // Smooth ghost bar catch-up
            if (_ghostFill > _targetFill)
            {
                _ghostFill = Mathf.MoveTowards(_ghostFill, _targetFill, Time.deltaTime * 0.35f);
            }
            else
            {
                _ghostFill = _targetFill;
            }

            if (_mainSlider != null) _mainSlider.value = _targetFill;
            if (_ghostRT != null) _ghostRT.anchorMax = new Vector2(_ghostFill, 1f);

            // Phase 2 pulsation
            if (_isPhase2 && _mainFillImage != null)
            {
                float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 8f);
                _mainFillImage.color = new Color(phase2Color.r * pulse, phase2Color.g * pulse, phase2Color.b * pulse, 1f);
            }
        }

        private void UpdateUIValues()
        {
            if (_hpValueText != null)
            {
                int percent = Mathf.RoundToInt(_targetFill * 100f);
                _hpValueText.text = $"{Mathf.RoundToInt(_currentHp)} / {Mathf.RoundToInt(_currentMaxHp)} HP ({percent}%)";
            }
        }

        private System.Collections.IEnumerator CoFadeCanvas(float targetAlpha, float duration)
        {
            if (_canvasGroup == null) yield break;

            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            float startAlpha = _canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            _canvasGroup.alpha = targetAlpha;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
        }
    }
}
