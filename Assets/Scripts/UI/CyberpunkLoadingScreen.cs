// ═══════════════════════════════════════════════════════════════════════════
// CyberpunkLoadingScreen.cs — Atmospheric Lore & Scene Transition Overlay
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;

namespace CatKeeper.UI
{
    /// <summary>
    /// Dark cybernetic transition screen with smooth procedural progress bars
    /// and rotating Protocolo Âncora-01 lore directives between scene changes.
    /// Operates with Zero-GC in runtime updates and unscaled coroutines.
    /// </summary>
    [DisallowMultipleComponent]
    public class CyberpunkLoadingScreen : MonoBehaviour
    {
        public static CyberpunkLoadingScreen Instance { get; private set; }

        private IObjectResolver _resolver;

        [Inject]
        public void Construct(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        [Header("UI References")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Slider progressBar;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text loreText;
        [SerializeField] private TMP_Text headerText;

        // ── Protocol Âncora-01 Lore Texts ─────────────────────────────────────
        private static readonly string[] LoreDirectives = new string[]
        {
            "\"TAURIEL-01 é a única âncora viva capaz de estabilizar a malha do espaço-tempo.\"",
            "\"Nunca abandone a âncora fora dos pedestais de contenção por mais de 10 segundos.\"",
            "\"O pulso EMP reinicia o sistema de camuflagem dos inimigos de elite.\"",
            "\"Dados de Ressonância extraídos no Game Over são imunes ao colapso do setor.\""
        };

        private readonly StringBuilder _percentSb = new StringBuilder(16);
        private int _currentLoreIndex = 0;
        private Coroutine _loadingRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (Instance == null && FindFirstObjectByType<CyberpunkLoadingScreen>() == null)
            {
                GameObject go = new GameObject("CyberpunkLoadingScreen", typeof(CyberpunkLoadingScreen));
                if (Application.isPlaying) DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);

            EnsureCanvasAndHierarchy();
            HideImmediate();
        }

        private void EnsureCanvasAndHierarchy()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 999; // Topmost
            }

            if (GetComponent<CanvasScaler>() == null)
            {
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
            }

            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // Build visual hierarchy if empty
            if (progressBar == null || loreText == null)
            {
                BuildVisualHierarchy();
            }
        }

        private void BuildVisualHierarchy()
        {
            // Background
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgObj.transform.SetParent(transform, false);
            var bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;
            bgObj.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 0.98f); // Deep cyber dark

            // Container
            GameObject container = new GameObject("Container", typeof(RectTransform));
            container.transform.SetParent(transform, false);
            var cRt = container.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(960f, 480f);
            cRt.anchoredPosition = Vector2.zero;

            // Header Title
            GameObject headerObj = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerObj.transform.SetParent(container.transform, false);
            var hRt = headerObj.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0.85f);
            hRt.anchorMax = new Vector2(0.5f, 0.85f);
            hRt.sizeDelta = new Vector2(900f, 50f);
            hRt.anchoredPosition = Vector2.zero;
            var hTmp = headerObj.GetComponent<TextMeshProUGUI>();
            hTmp.fontSize = 28;
            hTmp.fontStyle = FontStyles.Bold;
            hTmp.alignment = TextAlignmentOptions.Center;
            hTmp.color = new Color(0.15f, 0.95f, 1.0f, 1.0f);
            hTmp.text = "/// PROTOCOLO ÂNCORA-01: SINCRONIZAÇÃO QUÂNTICA ///";
            headerText = hTmp;

            // Lore Text Box
            GameObject loreObj = new GameObject("LoreText", typeof(RectTransform), typeof(TextMeshProUGUI));
            loreObj.transform.SetParent(container.transform, false);
            var lRt = loreObj.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.5f, 0.55f);
            lRt.anchorMax = new Vector2(0.5f, 0.55f);
            lRt.sizeDelta = new Vector2(880f, 100f);
            lRt.anchoredPosition = Vector2.zero;
            var lTmp = loreObj.GetComponent<TextMeshProUGUI>();
            lTmp.fontSize = 21;
            lTmp.fontStyle = FontStyles.Italic;
            lTmp.alignment = TextAlignmentOptions.Center;
            lTmp.textWrappingMode = TextWrappingModes.Normal;
            lTmp.color = new Color(0.85f, 0.92f, 1.0f, 0.92f);
            loreText = lTmp;

            // Slider Bar Root
            GameObject sliderObj = new GameObject("ProgressBar", typeof(RectTransform), typeof(Slider));
            sliderObj.transform.SetParent(container.transform, false);
            var sRt = sliderObj.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.28f);
            sRt.anchorMax = new Vector2(0.5f, 0.28f);
            sRt.sizeDelta = new Vector2(720f, 16f);
            sRt.anchoredPosition = Vector2.zero;
            progressBar = sliderObj.GetComponent<Slider>();
            progressBar.minValue = 0f;
            progressBar.maxValue = 1f;

            // Slider Background
            GameObject sBg = new GameObject("SliderBg", typeof(RectTransform), typeof(Image));
            sBg.transform.SetParent(sliderObj.transform, false);
            var sBgRt = sBg.GetComponent<RectTransform>();
            sBgRt.anchorMin = Vector2.zero;
            sBgRt.anchorMax = Vector2.one;
            sBgRt.sizeDelta = Vector2.zero;
            sBg.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.16f, 1.0f);

            // Slider Fill Area & Fill
            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderObj.transform, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.sizeDelta = Vector2.zero;

            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = new Vector2(0f, 1f);
            fRt.sizeDelta = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            fillImg.color = new Color(0.12f, 0.95f, 1.0f, 1.0f); // Cyan neon
            progressBar.fillRect = fRt;

            // Progress Percentage Text
            GameObject percentObj = new GameObject("ProgressText", typeof(RectTransform), typeof(TextMeshProUGUI));
            percentObj.transform.SetParent(container.transform, false);
            var pRt = percentObj.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.18f);
            pRt.anchorMax = new Vector2(0.5f, 0.18f);
            pRt.sizeDelta = new Vector2(300f, 32f);
            pRt.anchoredPosition = Vector2.zero;
            var pTmp = percentObj.GetComponent<TextMeshProUGUI>();
            pTmp.fontSize = 18;
            pTmp.alignment = TextAlignmentOptions.Center;
            pTmp.color = new Color(0.4f, 0.85f, 1.0f, 0.85f);
            progressText = pTmp;
        }

        private void HideImmediate()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
        }

        // ── Public Static API ─────────────────────────────────────────────────

        /// <summary>
        /// Initiates an atmospheric cyberpunk loading transition to the target scene name.
        /// </summary>
        public static void LoadScene(string sceneName)
        {
            if (Instance == null)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            Instance.StartTransition(sceneName, -1);
        }

        /// <summary>
        /// Initiates an atmospheric cyberpunk loading transition to the target build index.
        /// </summary>
        public static void LoadScene(int buildIndex)
        {
            if (Instance == null)
            {
                SceneManager.LoadScene(buildIndex);
                return;
            }

            Instance.StartTransition(null, buildIndex);
        }

        private void StartTransition(string sceneName, int buildIndex)
        {
            if (_loadingRoutine != null) StopCoroutine(_loadingRoutine);
            _loadingRoutine = StartCoroutine(CoLoadSceneTransition(sceneName, buildIndex));
        }

        private IEnumerator CoLoadSceneTransition(string sceneName, int buildIndex)
        {
            // 1. Cycle to next rotating lore entry
            _currentLoreIndex = (_currentLoreIndex + 1) % LoreDirectives.Length;
            if (loreText != null)
            {
                loreText.text = LoreDirectives[_currentLoreIndex];
            }

            if (progressBar != null) progressBar.value = 0f;
            UpdateProgressDisplay(0f);

            // 2. Smooth Fade In
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
            float fadeElapsed = 0f;
            float fadeDuration = 0.35f;

            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(fadeElapsed / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = 1.0f;

            // 3. Begin Async Operation
            AsyncOperation op = !string.IsNullOrEmpty(sceneName)
                ? SceneManager.LoadSceneAsync(sceneName)
                : SceneManager.LoadSceneAsync(buildIndex);

            if (op == null)
            {
                HideImmediate();
                yield break;
            }

            op.allowSceneActivation = false;

            float displayedProgress = 0f;
            while (displayedProgress < 1.0f)
            {
                // Target progress: op.progress ranges from 0 to 0.9 before activation
                float target = Mathf.Clamp01(op.progress / 0.9f);
                displayedProgress = Mathf.MoveTowards(displayedProgress, target, Time.unscaledDeltaTime * 1.4f);

                if (progressBar != null) progressBar.value = displayedProgress;
                UpdateProgressDisplay(displayedProgress);

                if (op.progress >= 0.9f && displayedProgress >= 0.99f)
                {
                    displayedProgress = 1.0f;
                    if (progressBar != null) progressBar.value = 1.0f;
                    UpdateProgressDisplay(1.0f);
                    break;
                }

                yield return null;
            }

            // Brief pause at 100% for smooth visual satisfaction
            yield return new WaitForSecondsRealtime(0.20f);

            op.allowSceneActivation = true;
            while (!op.isDone)
            {
                yield return null;
            }

            // 4. Smooth Fade Out
            fadeElapsed = 0f;
            while (fadeElapsed < fadeDuration)
            {
                fadeElapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(1.0f, 0f, fadeElapsed / fadeDuration);
                yield return null;
            }

            HideImmediate();
            _loadingRoutine = null;
        }

        private void UpdateProgressDisplay(float frac)
        {
            if (progressText == null) return;
            int pct = Mathf.Clamp(Mathf.RoundToInt(frac * 100f), 0, 100);
            _percentSb.Clear();
            _percentSb.Append(pct);
            _percentSb.Append("%");
            progressText.SetText(_percentSb);
        }
    }
}
