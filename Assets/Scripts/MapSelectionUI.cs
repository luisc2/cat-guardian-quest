using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatKeeper
{
    /// <summary>
    /// MapSelectionUI — Sector & Level selection interface for CatKeeper.
    /// Allows players to browse and deploy between Sector 01 (Abandoned Lab)
    /// and Sector 02 (Quantum Reactor Core) seamlessly.
    /// Fully self-assembling and responsive across all aspect ratios.
    /// </summary>
    [DisallowMultipleComponent]
    public class MapSelectionUI : MonoBehaviour
    {
        public static MapSelectionUI Instance { get; private set; }

        [System.Serializable]
        public struct MapInfo
        {
            public string sectorTitle;
            public string sceneName;
            public string description;
            public Color accentColor;
        }

        [Header("Available Sectors")]
        [SerializeField] private MapInfo[] sectors = new MapInfo[]
        {
            new MapInfo {
                sectorTitle = "SETOR 01 // LABORATÓRIO ABANDONADO",
                sceneName = "SampleScene",
                description = "Complexo de pesquisa criogênica pós-colapso. Ambientes frios, corredores estreitos e servidores.",
                accentColor = new Color(0.2f, 0.95f, 1f, 1f)
            },
            new MapInfo {
                sectorTitle = "SETOR 02 // REATOR DE FUSÃO QUÂNTICA",
                sceneName = "Map02_ReactorCore",
                description = "Núcleo de contenção energética. Conduítes de plasma incandescente, transformadores e radiação térmica.",
                accentColor = new Color(1f, 0.55f, 0.1f, 1f)
            },
            new MapInfo {
                sectorTitle = "SETOR 03 // CATEDRAL DE DADOS",
                sceneName = "Map03_DataCathedral",
                description = "Monumento gótico de arquivos quânticos. Piso de mármore espelhado revelando silhuetas camufladas e vitrais em neon.",
                accentColor = new Color(0.85f, 0.25f, 1f, 1f)
            },
            new MapInfo {
                sectorTitle = "SETOR 04 // CEMITÉRIO ORBITAL",
                sceneName = "Map04_OrbitalGraveyard",
                description = "Brecha cósmica e destroços no vácuo espacial. Passadiços suspensos com microgravidade, amortecimento acústico e inércia.",
                accentColor = new Color(0.3f, 0.85f, 0.95f, 1f)
            }
        };

        private CanvasGroup _canvasGroup;
        private RectTransform _containerRect;
        private TMP_Text _titleText;
        private TMP_Text _descText;
        private TMP_Text _statusText;
        private Button _deployButton;
        private Button _prevButton;
        private Button _nextButton;
        private Button _closeButton;

        private int _currentSectorIndex = 0;
        public int CurrentSectorIndex => _currentSectorIndex;

        [Header("Settings")]
        [SerializeField] private bool pauseTimeWhenOpen = true;

        public bool IsOpen => _canvasGroup != null && _canvasGroup.alpha > 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;

            // Find an active overlay canvas or create one
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            Canvas targetCanvas = null;
            foreach (var c in canvases)
            {
                if (c.isActiveAndEnabled && c.renderMode != RenderMode.WorldSpace)
                {
                    targetCanvas = c;
                    break;
                }
            }

            if (targetCanvas == null)
            {
                GameObject canvasObj = new GameObject("MapSelection_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                targetCanvas = canvasObj.GetComponent<Canvas>();
                targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                targetCanvas.sortingOrder = 999;
            }

            CreateHudToggleButton(targetCanvas.transform);

            GameObject mapUIObj = new GameObject("MapSelectionUI", typeof(RectTransform), typeof(MapSelectionUI));
            mapUIObj.transform.SetParent(targetCanvas.transform, false);
        }

        private static void CreateHudToggleButton(Transform canvasTransform)
        {
            if (canvasTransform.Find("Btn_SectorSelect") != null) return;

            GameObject btnObj = new GameObject("Btn_SectorSelect", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(canvasTransform, false);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-155f, -10f);
            rt.sizeDelta = new Vector2(130f, 30f);

            Image img = btnObj.GetComponent<Image>();
            img.color = new Color(0.12f, 0.16f, 0.22f, 0.88f);

            Button btn = btnObj.GetComponent<Button>();
            btn.onClick.AddListener(() => {
                if (Instance != null) Instance.Toggle();
            });

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(btnObj.transform, false);
            RectTransform textRT = textObj.GetComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.sizeDelta = Vector2.zero;

            TMP_Text t = textObj.GetComponent<TextMeshProUGUI>();
            t.text = "SETOR [M]";
            t.fontSize = 12;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(0.35f, 0.9f, 1f, 1f);
        }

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

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                if (pauseTimeWhenOpen && Time.timeScale == 0f)
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M))
            {
                Toggle();
            }
            else if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                Hide();
            }
        }

        public void Toggle()
        {
            if (IsOpen) Hide();
            else Show();
        }

        private void BuildUIHierarchy()
        {
            _containerRect = GetComponent<RectTransform>();
            if (_containerRect == null) _containerRect = gameObject.AddComponent<RectTransform>();

            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            // Fullscreen backdrop overlay
            _containerRect.anchorMin = Vector2.zero;
            _containerRect.anchorMax = Vector2.one;
            _containerRect.sizeDelta = Vector2.zero;

            GameObject bgObj = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            bgObj.transform.SetParent(transform, false);
            RectTransform bgRT = bgObj.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.sizeDelta = Vector2.zero;
            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.color = new Color(0.03f, 0.04f, 0.06f, 0.92f);
            Button bgBtn = bgObj.GetComponent<Button>();
            bgBtn.onClick.AddListener(Hide);

            // Modal Panel (Center)
            GameObject panelObj = new GameObject("ModalPanel", typeof(RectTransform), typeof(Image));
            panelObj.transform.SetParent(transform, false);
            RectTransform panelRT = panelObj.GetComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.5f, 0.5f);
            panelRT.anchorMax = new Vector2(0.5f, 0.5f);
            panelRT.pivot = new Vector2(0.5f, 0.5f);
            panelRT.sizeDelta = new Vector2(620f, 380f);
            Image panelImg = panelObj.GetComponent<Image>();
            panelImg.color = new Color(0.08f, 0.09f, 0.12f, 0.98f);

            // Panel Header
            GameObject headerObj = new GameObject("HeaderTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            headerObj.transform.SetParent(panelObj.transform, false);
            RectTransform headerRT = headerObj.GetComponent<RectTransform>();
            headerRT.anchorMin = new Vector2(0f, 0.82f);
            headerRT.anchorMax = new Vector2(1f, 1f);
            headerRT.anchoredPosition = new Vector2(0f, -8f);
            TMP_Text headerText = headerObj.GetComponent<TextMeshProUGUI>();
            headerText.text = "SELEÇÃO DE SETOR // NAVEGAÇÃO QUÂNTICA";
            headerText.fontSize = 17;
            headerText.fontStyle = FontStyles.Bold;
            headerText.alignment = TextAlignmentOptions.Center;
            headerText.color = new Color(0.85f, 0.90f, 0.95f, 1f);

            // Sector Title (Dynamic)
            GameObject titleObj = new GameObject("SectorTitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(panelObj.transform, false);
            RectTransform titleRT = titleObj.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.1f, 0.62f);
            titleRT.anchorMax = new Vector2(0.9f, 0.80f);
            _titleText = titleObj.GetComponent<TextMeshProUGUI>();
            _titleText.fontSize = 18;
            _titleText.fontStyle = FontStyles.Bold;
            _titleText.alignment = TextAlignmentOptions.Center;

            // Description Label
            GameObject descObj = new GameObject("SectorDescription", typeof(RectTransform), typeof(TextMeshProUGUI));
            descObj.transform.SetParent(panelObj.transform, false);
            RectTransform descRT = descObj.GetComponent<RectTransform>();
            descRT.anchorMin = new Vector2(0.12f, 0.32f);
            descRT.anchorMax = new Vector2(0.88f, 0.58f);
            _descText = descObj.GetComponent<TextMeshProUGUI>();
            _descText.fontSize = 13;
            _descText.alignment = TextAlignmentOptions.Center;
            _descText.color = new Color(0.75f, 0.80f, 0.85f, 0.9f);

            // Status Label
            GameObject statusObj = new GameObject("SectorStatus", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(panelObj.transform, false);
            RectTransform statusRT = statusObj.GetComponent<RectTransform>();
            statusRT.anchorMin = new Vector2(0.1f, 0.22f);
            statusRT.anchorMax = new Vector2(0.9f, 0.30f);
            _statusText = statusObj.GetComponent<TextMeshProUGUI>();
            _statusText.fontSize = 11;
            _statusText.fontStyle = FontStyles.Italic;
            _statusText.alignment = TextAlignmentOptions.Center;
            _statusText.color = new Color(0.4f, 1f, 0.5f, 0.9f);

            // Left / Right Navigation Buttons
            _prevButton = CreateNavButton(panelObj.transform, "BtnPrev", "◀", new Vector2(36f, 190f), () => ChangeSector(-1));
            _nextButton = CreateNavButton(panelObj.transform, "BtnNext", "▶", new Vector2(584f, 190f), () => ChangeSector(1));

            // Deploy Button (Bottom Center)
            GameObject deployObj = new GameObject("BtnDeploy", typeof(RectTransform), typeof(Image), typeof(Button));
            deployObj.transform.SetParent(panelObj.transform, false);
            RectTransform deployRT = deployObj.GetComponent<RectTransform>();
            deployRT.anchorMin = new Vector2(0.5f, 0f);
            deployRT.anchorMax = new Vector2(0.5f, 0f);
            deployRT.pivot = new Vector2(0.5f, 0f);
            deployRT.anchoredPosition = new Vector2(0f, 20f);
            deployRT.sizeDelta = new Vector2(240f, 46f);
            Image deployImg = deployObj.GetComponent<Image>();
            deployImg.color = new Color(0.15f, 0.75f, 0.35f, 1f);
            _deployButton = deployObj.GetComponent<Button>();
            _deployButton.onClick.AddListener(DeployToSelectedSector);

            GameObject deployLabelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            deployLabelObj.transform.SetParent(deployObj.transform, false);
            RectTransform dlRT = deployLabelObj.GetComponent<RectTransform>();
            dlRT.anchorMin = Vector2.zero;
            dlRT.anchorMax = Vector2.one;
            dlRT.sizeDelta = Vector2.zero;
            TMP_Text dlText = deployLabelObj.GetComponent<TextMeshProUGUI>();
            dlText.text = "EMBARCAR NO SETOR";
            dlText.fontSize = 14;
            dlText.fontStyle = FontStyles.Bold;
            dlText.alignment = TextAlignmentOptions.Center;
            dlText.color = Color.white;

            // Close Button (Top Right)
            GameObject closeObj = new GameObject("BtnClose", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObj.transform.SetParent(panelObj.transform, false);
            RectTransform closeRT = closeObj.GetComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(1f, 1f);
            closeRT.anchorMax = new Vector2(1f, 1f);
            closeRT.pivot = new Vector2(1f, 1f);
            closeRT.anchoredPosition = new Vector2(-12f, -12f);
            closeRT.sizeDelta = new Vector2(32f, 32f);
            Image closeImg = closeObj.GetComponent<Image>();
            closeImg.color = new Color(0.7f, 0.15f, 0.15f, 0.85f);
            _closeButton = closeObj.GetComponent<Button>();
            _closeButton.onClick.AddListener(Hide);

            GameObject closeLabelObj = new GameObject("X", typeof(RectTransform), typeof(TextMeshProUGUI));
            closeLabelObj.transform.SetParent(closeObj.transform, false);
            RectTransform clRT = closeLabelObj.GetComponent<RectTransform>();
            clRT.anchorMin = Vector2.zero;
            clRT.anchorMax = Vector2.one;
            clRT.sizeDelta = Vector2.zero;
            TMP_Text clText = closeLabelObj.GetComponent<TextMeshProUGUI>();
            clText.text = "✕";
            clText.fontSize = 15;
            clText.alignment = TextAlignmentOptions.Center;
            clText.color = Color.white;
        }

        private Button CreateNavButton(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction action)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(40f, 40f);
            Image img = btnObj.GetComponent<Image>();
            img.color = new Color(0.2f, 0.25f, 0.35f, 0.85f);
            Button btn = btnObj.GetComponent<Button>();
            btn.onClick.AddListener(action);

            GameObject labelObj = new GameObject("Arrow", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(btnObj.transform, false);
            RectTransform lRT = labelObj.GetComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero;
            lRT.anchorMax = Vector2.one;
            lRT.sizeDelta = Vector2.zero;
            TMP_Text t = labelObj.GetComponent<TextMeshProUGUI>();
            t.text = label;
            t.fontSize = 16;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;

            return btn;
        }

        public void Show()
        {
            if (pauseTimeWhenOpen) Time.timeScale = 0f;
            UpdateSectorDisplay();
            StopAllCoroutines();
            StartCoroutine(CoFade(1f, 0.35f));
        }

        public void Hide()
        {
            if (pauseTimeWhenOpen) Time.timeScale = 1f;
            StopAllCoroutines();
            StartCoroutine(CoFade(0f, 0.25f));
        }

        public void HideImmediate()
        {
            if (pauseTimeWhenOpen && Time.timeScale == 0f) Time.timeScale = 1f;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        }

        private void ChangeSector(int direction)
        {
            if (sectors == null || sectors.Length == 0) return;
            _currentSectorIndex = (_currentSectorIndex + direction + sectors.Length) % sectors.Length;
            UpdateSectorDisplay();
        }

        private void UpdateSectorDisplay()
        {
            if (sectors == null || sectors.Length == 0) return;

            MapInfo info = sectors[_currentSectorIndex];

            if (_titleText != null)
            {
                _titleText.text = info.sectorTitle;
                _titleText.color = info.accentColor;
            }

            if (_descText != null)
            {
                _descText.text = info.description;
            }

            if (_statusText != null)
            {
                string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                bool isCurrent = activeScene.Equals(info.sceneName, StringComparison.OrdinalIgnoreCase);
                _statusText.text = isCurrent ? "● [SETOR ATIVO ATUAL]" : "○ [DISPONÍVEL PARA DESLOCAMENTO]";
                _statusText.color = isCurrent ? new Color(0.3f, 1f, 0.4f) : new Color(0.85f, 0.75f, 0.2f);
            }
        }

        private void DeployToSelectedSector()
        {
            if (sectors == null || sectors.Length == 0) return;
            MapInfo info = sectors[_currentSectorIndex];

            Debug.Log($"<color=cyan>[MapSelectionUI]</color> Deslocando para {info.sectorTitle} ({info.sceneName})...");
            if (pauseTimeWhenOpen) Time.timeScale = 1f;
            HideImmediate();

            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.LoadMap(info.sceneName);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(info.sceneName);
            }
        }

        private System.Collections.IEnumerator CoFade(float targetAlpha, float duration)
        {
            if (_canvasGroup == null) yield break;

            float startAlpha = _canvasGroup.alpha;
            float elapsed = 0f;

            if (targetAlpha > 0f)
            {
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            _canvasGroup.alpha = targetAlpha;

            if (targetAlpha <= 0f)
            {
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }
        }
    }
}
