// ═══════════════════════════════════════════════════════════════════════════
// PauseMenuUI.cs — Cyberpunk Tactical Pause & Settings Controller
// Features:
// • Sleek top-bar pause trigger button
// • Deep sci-fi overlay modal with smooth unscaled fade
// • Fast volume adjustment for SFX and Music via AudioManager
// • Mobile Haptic Feedback toggle integrated with MobileHaptics
// • Restart sector & Main Menu navigation
// • Zero-GC runtime updates and self-healing procedural fallback
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CatKeeper.Core;

namespace CatKeeper.UI
{
    [DisallowMultipleComponent]
    public class PauseMenuUI : MonoBehaviour
    {
        public static PauseMenuUI Instance { get; private set; }

        [Header("Canvas & Root")]
        [SerializeField] private Canvas _targetCanvas;
        [SerializeField] private GameObject _pauseButtonRoot;
        [SerializeField] private GameObject _pauseModalRoot;
        [SerializeField] private CanvasGroup _modalCanvasGroup;

        [Header("Audio & Settings Sliders")]
        [SerializeField] private Slider _masterSlider;
        [SerializeField] private TextMeshProUGUI _masterValueText;
        [SerializeField] private Slider _sfxSlider;
        [SerializeField] private TextMeshProUGUI _sfxValueText;
        [SerializeField] private Slider _musicSlider;
        [SerializeField] private TextMeshProUGUI _musicValueText;

        [Header("Haptics / Vibration Toggle")]
        [SerializeField] private Button _hapticsToggleButton;
        [SerializeField] private TextMeshProUGUI _hapticsStatusText;
        [SerializeField] private Image _hapticsIndicatorGlow;

        [Header("Action Buttons")]
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _quitButton;

        [Header("Animation Settings")]
        [SerializeField] private float _fadeSpeed = 8f;

        // ── State ─────────────────────────────────────────────────────────────
        public bool IsPaused { get; private set; }
        private bool _isTransitioning;
        private float _targetAlpha;
        private readonly StringBuilder _sb = new StringBuilder(16);

        private const string PREF_MASTER_VOL = "CK_MasterVolume";
        private const string PREF_SFX_VOL = "CK_SFXVolume";
        private const string PREF_MUSIC_VOL = "CK_MusicVolume";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsurePauseHUD();
            LoadSavedSettings();
            SetPauseState(false, immediate: true);
        }

        private void Start()
        {
            WireEvents();
        }

        private void Update()
        {
            // Listen to Escape key or Android Back key
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }

            // Smooth unscaled alpha transition
            if (_modalCanvasGroup != null && _isTransitioning)
            {
                _modalCanvasGroup.alpha = Mathf.MoveTowards(
                    _modalCanvasGroup.alpha,
                    _targetAlpha,
                    Time.unscaledDeltaTime * _fadeSpeed
                );

                if (Mathf.Abs(_modalCanvasGroup.alpha - _targetAlpha) < 0.01f)
                {
                    _modalCanvasGroup.alpha = _targetAlpha;
                    _isTransitioning = false;
                    if (!IsPaused && _pauseModalRoot != null)
                    {
                        _pauseModalRoot.SetActive(false);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (IsPaused)
            {
                Time.timeScale = 1f;
            }
        }

        // ── Pause Toggling ────────────────────────────────────────────────────
        public void TogglePause()
        {
            SetPauseState(!IsPaused, immediate: false);
        }

        public void ResumeGame()
        {
            SetPauseState(false, immediate: false);
        }

        public void SetPauseState(bool paused, bool immediate = false)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;

            if (_pauseModalRoot != null)
            {
                if (paused) _pauseModalRoot.SetActive(true);
            }

            _targetAlpha = paused ? 1f : 0f;

            if (_modalCanvasGroup != null)
            {
                _modalCanvasGroup.blocksRaycasts = paused;
                _modalCanvasGroup.interactable = paused;

                if (immediate)
                {
                    _modalCanvasGroup.alpha = _targetAlpha;
                    _isTransitioning = false;
                    if (!paused && _pauseModalRoot != null)
                    {
                        _pauseModalRoot.SetActive(false);
                    }
                }
                else
                {
                    _isTransitioning = true;
                }
            }

            if (paused)
            {
                MobileHaptics.TriggerLightImpact();
                RefreshHapticsUI();
            }
        }

        // ── Settings Handlers ─────────────────────────────────────────────────
        private void LoadSavedSettings()
        {
            float master = PlayerPrefs.GetFloat(PREF_MASTER_VOL, 1.0f);
            float sfx = PlayerPrefs.GetFloat(PREF_SFX_VOL, 0.9f);
            float music = PlayerPrefs.GetFloat(PREF_MUSIC_VOL, 0.7f);

            if (_masterSlider != null) _masterSlider.value = master;
            if (_sfxSlider != null) _sfxSlider.value = sfx;
            if (_musicSlider != null) _musicSlider.value = music;

            ApplyMasterVolume(master);
            ApplySFXVolume(sfx);
            ApplyMusicVolume(music);
            RefreshHapticsUI();
        }

        public void OnMasterSliderChanged(float val)
        {
            ApplyMasterVolume(val);
            PlayerPrefs.SetFloat(PREF_MASTER_VOL, val);
        }

        public void OnSFXSliderChanged(float val)
        {
            ApplySFXVolume(val);
            PlayerPrefs.SetFloat(PREF_SFX_VOL, val);
        }

        public void OnMusicSliderChanged(float val)
        {
            ApplyMusicVolume(val);
            PlayerPrefs.SetFloat(PREF_MUSIC_VOL, val);
        }

        private void ApplyMasterVolume(float val)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMasterVolume(val);
            }

            if (_masterValueText != null)
            {
                _sb.Clear();
                _sb.Append(Mathf.RoundToInt(val * 100f));
                _sb.Append('%');
                _masterValueText.SetText(_sb);
            }
        }

        private void ApplySFXVolume(float val)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetSFXVolume(val);
            }

            if (_sfxValueText != null)
            {
                _sb.Clear();
                _sb.Append(Mathf.RoundToInt(val * 100f));
                _sb.Append('%');
                _sfxValueText.SetText(_sb);
            }
        }

        private void ApplyMusicVolume(float val)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicVolume(val);
            }

            if (_musicValueText != null)
            {
                _sb.Clear();
                _sb.Append(Mathf.RoundToInt(val * 100f));
                _sb.Append('%');
                _musicValueText.SetText(_sb);
            }
        }

        public void OnHapticsToggled()
        {
            bool nextState = !MobileHaptics.IsEnabled;
            MobileHaptics.IsEnabled = nextState;
            RefreshHapticsUI();

            if (nextState)
            {
                MobileHaptics.TriggerMediumImpact();
            }
        }

        private void RefreshHapticsUI()
        {
            bool enabled = MobileHaptics.IsEnabled;
            if (_hapticsStatusText != null)
            {
                _hapticsStatusText.SetText(enabled ? "[ATIVADO]" : "[DESATIVADO]");
                _hapticsStatusText.color = enabled ? new Color(0f, 1f, 0.85f, 1f) : new Color(0.6f, 0.6f, 0.6f, 0.8f);
            }

            if (_hapticsIndicatorGlow != null)
            {
                _hapticsIndicatorGlow.color = enabled ? new Color(0f, 1f, 0.85f, 0.9f) : new Color(0.3f, 0.3f, 0.3f, 0.4f);
            }
        }

        // ── Action Handlers ───────────────────────────────────────────────────
        public void RestartSector()
        {
            Time.timeScale = 1f;
            MobileHaptics.TriggerMediumImpact();
            Scene current = SceneManager.GetActiveScene();
            SceneManager.LoadScene(current.buildIndex);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            MobileHaptics.TriggerLightImpact();
            
            // If Sector/Menu scene exists (build index 0 or MapSelectionScene)
            if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(0);
            }
            else
            {
                // Fallback: reset session
                RestartSector();
            }
        }

        private void WireEvents()
        {
            if (_resumeButton != null) _resumeButton.onClick.AddListener(ResumeGame);
            if (_restartButton != null) _restartButton.onClick.AddListener(RestartSector);
            if (_quitButton != null) _quitButton.onClick.AddListener(ReturnToMenu);

            if (_masterSlider != null) _masterSlider.onValueChanged.AddListener(OnMasterSliderChanged);
            if (_sfxSlider != null) _sfxSlider.onValueChanged.AddListener(OnSFXSliderChanged);
            if (_musicSlider != null) _musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
            if (_hapticsToggleButton != null) _hapticsToggleButton.onClick.AddListener(OnHapticsToggled);
        }

        // ── Procedural Fallback Setup ─────────────────────────────────────────
        private void EnsurePauseHUD()
        {
            if (_pauseButtonRoot != null && _pauseModalRoot != null) return;

            if (_targetCanvas == null)
            {
                _targetCanvas = GetComponentInParent<Canvas>();
                if (_targetCanvas == null)
                {
                    _targetCanvas = FindFirstObjectByType<Canvas>();
                }
            }

            if (_targetCanvas == null) return;

            // 1. Create Top-Right Pause Button if missing
            if (_pauseButtonRoot == null)
            {
                Transform parentToUse = _targetCanvas.transform;
                Transform safeParent = _targetCanvas.transform.Find("HUDPanel") ?? _targetCanvas.transform.Find("SafeAreaContainer");
                if (safeParent != null) parentToUse = safeParent;

                Transform existingBtn = parentToUse.Find("BtnTopPause") ?? _targetCanvas.transform.Find("BtnTopPause");
                if (existingBtn != null)
                {
                    _pauseButtonRoot = existingBtn.gameObject;
                }
                else
                {
                    _pauseButtonRoot = CreateTopPauseButton(parentToUse);
                }
            }

            // 2. Create Modal Overlay if missing
            if (_pauseModalRoot == null)
            {
                Transform existingModal = _targetCanvas.transform.Find("CyberPauseModal");
                if (existingModal != null)
                {
                    _pauseModalRoot = existingModal.gameObject;
                    _modalCanvasGroup = _pauseModalRoot.GetComponent<CanvasGroup>();
                }
                else
                {
                    _pauseModalRoot = CreateProceduralPauseModal(_targetCanvas.transform);
                    _modalCanvasGroup = _pauseModalRoot.GetComponent<CanvasGroup>();
                }
            }
        }

        private GameObject CreateTopPauseButton(Transform parent)
        {
            GameObject btnGo = new GameObject("BtnTopPause", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);

            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(72f, 72f);

            Image img = btnGo.GetComponent<Image>();
            img.color = new Color(0.02f, 0.12f, 0.22f, 0.75f);
            img.raycastTarget = true;

            // Pause icon text ( [ || ] )
            GameObject textGo = new GameObject("Icon", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(btnGo.transform, false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.text = "<b>| |</b>";
            tmp.fontSize = 24;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0f, 0.95f, 1f, 0.9f);
            tmp.raycastTarget = false;

            Button btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(TogglePause);

            return btnGo;
        }

        private GameObject CreateProceduralPauseModal(Transform parent)
        {
            // Dark Backdrop
            GameObject modal = new GameObject("CyberPauseModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            modal.transform.SetParent(parent, false);
            modal.transform.SetAsLastSibling();

            RectTransform mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;

            Image backdrop = modal.GetComponent<Image>();
            backdrop.color = new Color(0.02f, 0.04f, 0.08f, 0.92f);
            backdrop.raycastTarget = true;

            CanvasGroup cg = modal.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Center Cyber Panel
            GameObject panel = new GameObject("CyberPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(modal.transform, false);

            RectTransform prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(600f, 680f);

            Image pImg = panel.GetComponent<Image>();
            pImg.color = new Color(0.04f, 0.08f, 0.15f, 0.95f);
            pImg.raycastTarget = false;

            VerticalLayoutGroup vlg = panel.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(36, 36, 32, 32);
            vlg.spacing = 16f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            // 1. Header Title
            CreateHeader(panel.transform);

            // 2. Master Slider Row
            _masterSlider = CreateSliderRow(panel.transform, "VOLUME PRINCIPAL (MASTER)", out _masterValueText);

            // 3. SFX Slider Row
            _sfxSlider = CreateSliderRow(panel.transform, "EFEITOS SONOROS (SFX)", out _sfxValueText);

            // 4. Music Slider Row
            _musicSlider = CreateSliderRow(panel.transform, "TRILHA SONORA (MUSIC)", out _musicValueText);

            // 5. Haptics Button
            CreateHapticsRow(panel.transform);

            // Spacer
            CreateSpacer(panel.transform, 10f);

            // 6. Action Buttons
            _resumeButton = CreateCyberButton(panel.transform, "CONTINUAR OPERAÇÃO", new Color(0f, 0.85f, 0.9f, 0.85f), ResumeGame);
            _restartButton = CreateCyberButton(panel.transform, "REINICIAR SETOR", new Color(1f, 0.65f, 0.1f, 0.85f), RestartSector);
            _quitButton = CreateCyberButton(panel.transform, "RETORNAR AO MENU", new Color(1f, 0.25f, 0.35f, 0.85f), ReturnToMenu);

            return modal;
        }

        private void CreateHeader(Transform parent)
        {
            GameObject headerGo = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            headerGo.transform.SetParent(parent, false);
            LayoutElement le = headerGo.GetComponent<LayoutElement>();
            le.preferredHeight = 65f;

            TextMeshProUGUI title = headerGo.GetComponent<TextMeshProUGUI>();
            title.text = "<b>// SISTEMA EM PAUSA //</b>\n<size=55%><color=#00F0FF>[ OPERAÇÃO TÁTICA SUSPENSA ]</color></size>";
            title.fontSize = 24;
            title.alignment = TextAlignmentOptions.Center;
            title.color = Color.white;
            title.raycastTarget = false;
        }

        private Slider CreateSliderRow(Transform parent, string labelText, out TextMeshProUGUI valueLabel)
        {
            GameObject row = new GameObject("SliderRow_" + labelText, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            LayoutElement le = row.GetComponent<LayoutElement>();
            le.preferredHeight = 60f;

            VerticalLayoutGroup vlg = row.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            // Top text row with label and value percentage
            GameObject textRow = new GameObject("TextRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            textRow.transform.SetParent(row.transform, false);
            HorizontalLayoutGroup hlg = textRow.GetComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(textRow.transform, false);
            TextMeshProUGUI lbl = lblGo.GetComponent<TextMeshProUGUI>();
            lbl.text = labelText;
            lbl.fontSize = 15;
            lbl.color = new Color(0.85f, 0.9f, 0.95f, 0.9f);
            lbl.alignment = TextAlignmentOptions.Left;
            lbl.raycastTarget = false;

            GameObject valGo = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            valGo.transform.SetParent(textRow.transform, false);
            valueLabel = valGo.GetComponent<TextMeshProUGUI>();
            valueLabel.text = "100%";
            valueLabel.fontSize = 15;
            valueLabel.color = new Color(0f, 1f, 0.85f, 1f);
            valueLabel.alignment = TextAlignmentOptions.Right;
            valueLabel.raycastTarget = false;

            // Slider Component
            GameObject sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row.transform, false);
            RectTransform srt = sliderGo.GetComponent<RectTransform>();
            srt.sizeDelta = new Vector2(0f, 26f);

            Slider slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;

            // Background
            GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(sliderGo.transform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.3f);
            bgRt.anchorMax = new Vector2(1f, 0.7f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color(0.1f, 0.16f, 0.25f, 0.9f);
            bgImg.raycastTarget = true;

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.3f);
            faRt.anchorMax = new Vector2(1f, 0.7f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.sizeDelta = Vector2.zero;
            Image fImg = fill.GetComponent<Image>();
            fImg.color = new Color(0f, 0.85f, 1f, 0.95f);
            fImg.raycastTarget = false;

            slider.targetGraphic = bgImg;
            slider.fillRect = fRt;

            return slider;
        }

        private void CreateHapticsRow(Transform parent)
        {
            GameObject row = new GameObject("HapticsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            LayoutElement le = row.GetComponent<LayoutElement>();
            le.preferredHeight = 48f;

            HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.spacing = 12f;

            GameObject lblGo = new GameObject("HapticsLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(row.transform, false);
            TextMeshProUGUI lbl = lblGo.GetComponent<TextMeshProUGUI>();
            lbl.text = "VIBRAÇÃO / HAPTICS TÁTIL";
            lbl.fontSize = 15;
            lbl.color = new Color(0.85f, 0.9f, 0.95f, 0.9f);
            lbl.alignment = TextAlignmentOptions.MidlineLeft;
            lbl.raycastTarget = false;

            GameObject btnGo = new GameObject("BtnToggleHaptics", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(row.transform, false);
            RectTransform brt = btnGo.GetComponent<RectTransform>();
            brt.sizeDelta = new Vector2(150f, 42f);

            _hapticsIndicatorGlow = btnGo.GetComponent<Image>();
            _hapticsIndicatorGlow.color = new Color(0.08f, 0.2f, 0.3f, 0.8f);
            _hapticsIndicatorGlow.raycastTarget = true;

            _hapticsToggleButton = btnGo.GetComponent<Button>();

            GameObject textGo = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(btnGo.transform, false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = Vector2.zero;

            _hapticsStatusText = textGo.GetComponent<TextMeshProUGUI>();
            _hapticsStatusText.text = "[ATIVADO]";
            _hapticsStatusText.fontSize = 14;
            _hapticsStatusText.alignment = TextAlignmentOptions.Center;
            _hapticsStatusText.color = new Color(0f, 1f, 0.85f, 1f);
            _hapticsStatusText.raycastTarget = false;
        }

        private Button CreateCyberButton(Transform parent, string label, Color color, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnGo = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, false);

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredHeight = 58f;

            Image img = btnGo.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;

            Button btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(onClick);

            GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(btnGo.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.text = $"<b>{label}</b>";
            tmp.fontSize = 17;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.04f, 0.08f, 0.12f, 1f); // Dark bold cyber text on glowing button
            tmp.raycastTarget = false;

            return btn;
        }

        private void CreateSpacer(Transform parent, float height)
        {
            GameObject sp = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            sp.transform.SetParent(parent, false);
            LayoutElement le = sp.GetComponent<LayoutElement>();
            le.preferredHeight = height;
        }
    }
}
