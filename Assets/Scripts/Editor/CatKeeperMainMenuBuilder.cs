// ═══════════════════════════════════════════════════════════════════════════
// CatKeeperMainMenuBuilder.cs
// Menu : CatKeeper → Build → Main Menu Scene
//
// Cria a hierarquia completa da cena MainMenu.unity automaticamente:
//   Canvas principal → Painéis → Elementos de UI → Sistemas de suporte
// E realiza o wiring (linkagem) de todas as referências do Inspector.
// ═══════════════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using CatKeeper.Menu;

namespace CatKeeper.Editor
{
    public static class CatKeeperMainMenuBuilder
    {
        private static readonly Color ColBackground = new Color(0.04f, 0.04f, 0.08f);
        private static readonly Color ColAccentCyan = new Color(0.00f, 1.00f, 0.92f);
        private static readonly Color ColAccentPurple = new Color(0.61f, 0.19f, 1.00f);
        private static readonly Color ColPanelBg    = new Color(0.06f, 0.06f, 0.12f, 0.92f);
        private static readonly Color ColButtonBg   = new Color(0.08f, 0.08f, 0.16f, 1.00f);

        [MenuItem("CatKeeper/Build/Main Menu Scene")]
        public static void BuildMainMenuScene()
        {
            Debug.Log("[MainMenuBuilder] Construindo hierarquia do MainMenu...");

            // EventSystem
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            // Create Config if missing
            MenuConfigSO config = GetOrCreateMenuConfig();

            // Create Prefab if missing
            GameObject mapCardPrefab = GetOrCreateMapSectorCardPrefab();

            // Systems
            GameObject systems = new GameObject("=== SYSTEMS ===");
            Undo.RegisterCreatedObjectUndo(systems, "Build Main Menu");

            GameObject menuManagerGo = CreateSystemGO("MainMenuManager", systems, typeof(MainMenuManager));
            MainMenuManager manager = menuManagerGo.GetComponent<MainMenuManager>();
            
            GameObject bgFXGo = CreateSystemGO("MenuBackgroundFX", systems, typeof(MenuBackgroundFX));
            MenuBackgroundFX bgFX = bgFXGo.GetComponent<MenuBackgroundFX>();

            CreateSystemGO("MenuReturnBridge", systems, typeof(MenuReturnBridge));

            // Canvas
            GameObject canvasGO = new GameObject("Canvas_MainMenu");
            Undo.RegisterCreatedObjectUndo(canvasGO, "Build Main Menu Canvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Fade & Background
            GameObject fadeGO = CreateUIPanel("FadeOverlay", canvasGO.transform, Vector2.zero, Vector2.one, ColBackground);
            CanvasGroup fadeGroup = fadeGO.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 1f;
            fadeGroup.blocksRaycasts = false;
            SetSortOrder(fadeGO, 100);

            GameObject bgGO = CreateUIPanel("Background_Gradient", canvasGO.transform, Vector2.zero, Vector2.one, new Color(0.04f, 0.02f, 0.10f));
            SetSortOrder(bgGO, 0);
            
            // Partículas
            GameObject particlesGo = new GameObject("DataParticles");
            particlesGo.transform.SetParent(bgGO.transform, false);
            ParticleSystem ps = particlesGo.AddComponent<ParticleSystem>();

            // Wire MenuBackgroundFX
            var soBg = new SerializedObject(bgFX);
            soBg.FindProperty("backgroundGradient").objectReferenceValue = bgGO.GetComponent<Image>();
            soBg.FindProperty("dataParticles").objectReferenceValue = ps;
            soBg.ApplyModifiedProperties();

            // Panels
            GameObject panelTitle     = BuildTitlePanel(canvasGO.transform, config);
            GameObject panelMapSelect = BuildMapSelectPanel(canvasGO.transform, config, manager, mapCardPrefab);
            GameObject panelOptions   = BuildOptionsPanel(canvasGO.transform);
            GameObject panelCredits   = BuildCreditsPanel(canvasGO.transform, config);
            GameObject panelLoading   = BuildLoadingPanel(canvasGO.transform);

            // Wire MainMenuManager
            var soMgr = new SerializedObject(manager);
            soMgr.FindProperty("menuConfig").objectReferenceValue = config;
            soMgr.FindProperty("panelTitle").objectReferenceValue = panelTitle;
            soMgr.FindProperty("panelMapSelect").objectReferenceValue = panelMapSelect;
            soMgr.FindProperty("panelOptions").objectReferenceValue = panelOptions;
            soMgr.FindProperty("panelCredits").objectReferenceValue = panelCredits;
            soMgr.FindProperty("panelLoading").objectReferenceValue = panelLoading;
            soMgr.FindProperty("fadeOverlay").objectReferenceValue = fadeGroup;
            soMgr.ApplyModifiedProperties();

            panelMapSelect.SetActive(false);
            panelOptions.SetActive(false);
            panelCredits.SetActive(false);
            panelLoading.SetActive(false);

            Debug.Log("<color=#00FFEA>[CatKeeperMainMenuBuilder]</color> Cena montada 100% automatizada! Todas as referências e prefabs foram gerados e linkados.");
        }

        // ── Construtores de Painéis ────────────────────────────────────────

        private static GameObject BuildTitlePanel(Transform parent, MenuConfigSO config)
        {
            GameObject panel = CreateUIPanel("Panel_Title", parent, Vector2.zero, Vector2.one, ColPanelBg);
            TitlePanelUI ui = panel.AddComponent<TitlePanelUI>();

            var logo = CreateTMPText("Txt_Logo", panel.transform, new Vector2(0f, 200f), new Vector2(800f, 150f), "CATKEEPER", 80, FontStyles.Bold, ColAccentCyan);
            var sub  = CreateTMPText("Txt_Subtitle", panel.transform, new Vector2(0f, 120f), new Vector2(700f, 50f), "O ÚLTIMO GUARDIÃO DA REALIDADE", 24, FontStyles.Normal, new Color(0.7f, 0.7f, 0.8f));
            CreateMenuButton("Btn_Start", panel.transform, new Vector2(0f, -50f), "INICIAR", () => Object.FindFirstObjectByType<MainMenuManager>().GoToMapSelect());
            CreateMenuButton("Btn_Options", panel.transform, new Vector2(0f, -130f), "OPÇÕES", () => Object.FindFirstObjectByType<MainMenuManager>().GoToOptions());
            CreateMenuButton("Btn_Credits", panel.transform, new Vector2(0f, -210f), "CRÉDITOS", () => Object.FindFirstObjectByType<MainMenuManager>().GoToCredits());
            CreateMenuButton("Btn_Quit", panel.transform, new Vector2(0f, -310f), "SAIR", () => Object.FindFirstObjectByType<MainMenuManager>().QuitGame(), new Color(0.8f, 0.2f, 0.2f));

            var tap = CreateTMPText("Txt_TapToStart", panel.transform, new Vector2(0f, -450f), new Vector2(600f, 40f), "[ TOQUE PARA INICIAR ]", 20, FontStyles.Normal, ColAccentCyan);

            GameObject statsContainer = new GameObject("Stats_Container");
            statsContainer.transform.SetParent(panel.transform, false);
            RectTransform statsRect = statsContainer.AddComponent<RectTransform>();
            statsRect.anchoredPosition = new Vector2(0f, -520f);
            statsRect.sizeDelta = new Vector2(500f, 60f);

            var wMax = CreateTMPText("Txt_HighestWave", statsContainer.transform, new Vector2(-120f, 0f), new Vector2(250f, 30f), "ONDA MÁXIMA: 0", 18, FontStyles.Normal, Color.white);
            var frag = CreateTMPText("Txt_Fragments", statsContainer.transform, new Vector2(120f, 0f), new Vector2(250f, 30f), "FRAGMENTOS: 0", 18, FontStyles.Normal, Color.white);
            var vers = CreateTMPText("Txt_Version", panel.transform, new Vector2(0f, -650f), new Vector2(300f, 30f), "v0.1.0", 14, FontStyles.Normal, new Color(0.4f, 0.4f, 0.5f));

            var so = new SerializedObject(ui);
            so.FindProperty("logoText").objectReferenceValue = logo;
            so.FindProperty("subtitleText").objectReferenceValue = sub;
            so.FindProperty("highestWaveText").objectReferenceValue = wMax;
            so.FindProperty("totalFragmentsText").objectReferenceValue = frag;
            so.FindProperty("statsContainer").objectReferenceValue = statsContainer;
            so.FindProperty("versionText").objectReferenceValue = vers;
            so.FindProperty("tapToStartText").objectReferenceValue = tap;
            so.FindProperty("menuConfig").objectReferenceValue = config;
            so.ApplyModifiedProperties();

            return panel;
        }

        private static GameObject BuildMapSelectPanel(Transform parent, MenuConfigSO config, MainMenuManager manager, GameObject prefab)
        {
            GameObject panel = CreateUIPanel("Panel_MapSelect", parent, Vector2.zero, Vector2.one, ColPanelBg);
            MapSelectPanelUI ui = panel.AddComponent<MapSelectPanelUI>();

            CreateTMPText("Txt_Header", panel.transform, new Vector2(0f, 380f), new Vector2(700f, 70f), "SELECIONAR SETOR", 48, FontStyles.Bold, ColAccentCyan);

            GameObject cardContainer = new GameObject("CardContainer");
            cardContainer.transform.SetParent(panel.transform, false);
            RectTransform cr = cardContainer.AddComponent<RectTransform>();
            cr.anchoredPosition = new Vector2(0f, 100f);
            cr.sizeDelta = new Vector2(1000f, 400f);
            HorizontalLayoutGroup hlg = cardContainer.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            GameObject detailPanel = CreateUIPanel("Panel_SectorDetail", panel.transform, new Vector2(0f, -230f), new Vector2(900f, 280f), ColButtonBg);
            var dCode = CreateTMPText("Txt_DetailSectorCode", detailPanel.transform, new Vector2(-300f, 80f), new Vector2(200f, 40f), "SETOR", 28, FontStyles.Bold, ColAccentCyan);
            var dName = CreateTMPText("Txt_DetailMapName", detailPanel.transform, new Vector2(0f, 80f), new Vector2(600f, 40f), "NOME DO MAPA", 24, FontStyles.Bold, Color.white);
            var dDesc = CreateTMPText("Txt_DetailDescription", detailPanel.transform, new Vector2(0f, 10f), new Vector2(820f, 80f), "Descrição...", 16, FontStyles.Normal, new Color(0.7f, 0.7f, 0.8f));
            var dBoss = CreateTMPText("Txt_DetailBossName", detailPanel.transform, new Vector2(0f, -60f), new Vector2(500f, 35f), "CHEFE: —", 18, FontStyles.Normal, new Color(1f, 0.4f, 0.4f));

            CreateMenuButton("Btn_EnterSector", panel.transform, new Vector2(0f, -430f), "ENTRAR NO SETOR", () => ui.OnEnterSectorPressed(), ColAccentCyan);
            CreateMenuButton("Btn_Back", panel.transform, new Vector2(0f, -510f), "← VOLTAR", () => manager.GoBack(), new Color(0.3f, 0.3f, 0.4f));

            var so = new SerializedObject(ui);
            so.FindProperty("menuConfig").objectReferenceValue = config;
            so.FindProperty("menuManager").objectReferenceValue = manager;
            so.FindProperty("cardContainer").objectReferenceValue = cardContainer.transform;
            so.FindProperty("cardPrefab").objectReferenceValue = prefab;
            so.FindProperty("detailSectorCode").objectReferenceValue = dCode;
            so.FindProperty("detailMapName").objectReferenceValue = dName;
            so.FindProperty("detailDescription").objectReferenceValue = dDesc;
            so.FindProperty("detailBossName").objectReferenceValue = dBoss;
            so.FindProperty("detailPanel").objectReferenceValue = detailPanel;
            so.ApplyModifiedProperties();

            return panel;
        }

        private static GameObject BuildOptionsPanel(Transform parent)
        {
            GameObject panel = CreateUIPanel("Panel_Options", parent, Vector2.zero, Vector2.one, ColPanelBg);
            OptionsPanelUI ui = panel.AddComponent<OptionsPanelUI>();

            CreateTMPText("Txt_Header", panel.transform, new Vector2(0f, 380f), new Vector2(600f, 70f), "OPÇÕES", 48, FontStyles.Bold, ColAccentCyan);

            // Labels
            CreateTMPText("Txt_MusicLabel", panel.transform, new Vector2(-200f, 150f), new Vector2(300f, 40f), "MÚSICA", 24, FontStyles.Normal, Color.white);
            CreateTMPText("Txt_SFXLabel", panel.transform, new Vector2(-200f, 50f), new Vector2(300f, 40f), "EFEITOS", 24, FontStyles.Normal, Color.white);
            CreateTMPText("Txt_GraphicsLabel", panel.transform, new Vector2(-200f, -80f), new Vector2(300f, 40f), "QUALIDADE", 24, FontStyles.Normal, Color.white);
            
            var lMus = CreateTMPText("Val_Music", panel.transform, new Vector2(300f, 150f), new Vector2(100f, 40f), "100", 24, FontStyles.Normal, ColAccentCyan);
            var lSfx = CreateTMPText("Val_SFX", panel.transform, new Vector2(300f, 50f), new Vector2(100f, 40f), "100", 24, FontStyles.Normal, ColAccentCyan);

            // Sliders e Toggles criados via helper
            Slider sMus = CreateSlider("Slider_Music", panel.transform, new Vector2(50f, 150f), new Vector2(400f, 20f));
            Slider sSfx = CreateSlider("Slider_SFX", panel.transform, new Vector2(50f, 50f), new Vector2(400f, 20f));
            
            GameObject hapRow = new GameObject("HapticsRow");
            hapRow.transform.SetParent(panel.transform, false);
            RectTransform hRect = hapRow.AddComponent<RectTransform>();
            hRect.anchoredPosition = new Vector2(0, -10f); // Escondido default no código, mas posicionado
            Toggle tHap = CreateToggle("Toggle_Haptics", hapRow.transform, new Vector2(50f, 0f), "VIBRAÇÃO / HAPTICS");

            var bLow = CreateMenuButton("Btn_QualityLow",  panel.transform, new Vector2(-200f, -150f), "BAIXO", null);
            var bMed = CreateMenuButton("Btn_QualityMed",  panel.transform, new Vector2(   0f, -150f), "MÉDIO", null);
            var bHi  = CreateMenuButton("Btn_QualityHigh", panel.transform, new Vector2( 200f, -150f), "ALTO", null);

            CreateMenuButton("Btn_Back", panel.transform, new Vector2(0f, -430f), "← VOLTAR", () => Object.FindFirstObjectByType<MainMenuManager>().GoBack(), new Color(0.3f, 0.3f, 0.4f));

            var so = new SerializedObject(ui);
            so.FindProperty("sliderMusic").objectReferenceValue = sMus;
            so.FindProperty("sliderSFX").objectReferenceValue = sSfx;
            so.FindProperty("labelMusicValue").objectReferenceValue = lMus;
            so.FindProperty("labelSFXValue").objectReferenceValue = lSfx;
            so.FindProperty("toggleHaptics").objectReferenceValue = tHap;
            so.FindProperty("hapticsRow").objectReferenceValue = hapRow;
            so.FindProperty("btnQualityLow").objectReferenceValue = bLow.GetComponent<Button>();
            so.FindProperty("btnQualityMed").objectReferenceValue = bMed.GetComponent<Button>();
            so.FindProperty("btnQualityHigh").objectReferenceValue = bHi.GetComponent<Button>();
            so.ApplyModifiedProperties();

            return panel;
        }

        private static GameObject BuildCreditsPanel(Transform parent, MenuConfigSO config)
        {
            GameObject panel = CreateUIPanel("Panel_Credits", parent, Vector2.zero, Vector2.one, ColPanelBg);
            CreditsPanelUI ui = panel.AddComponent<CreditsPanelUI>();

            CreateTMPText("Txt_Header", panel.transform, new Vector2(0f, 380f), new Vector2(600f, 70f), "CRÉDITOS", 48, FontStyles.Bold, ColAccentPurple);

            GameObject scrollGO = new GameObject("ScrollRect_Credits");
            scrollGO.transform.SetParent(panel.transform, false);
            RectTransform scrollRect = scrollGO.AddComponent<RectTransform>();
            scrollRect.anchoredPosition = new Vector2(0f, -50f);
            scrollRect.sizeDelta = new Vector2(800f, 650f);
            
            // Mask e Content para o ScrollRect funcionar corretamente
            Image maskImg = scrollGO.AddComponent<Image>();
            maskImg.color = new Color(1,1,1,0.1f);
            scrollGO.AddComponent<Mask>().showMaskGraphic = false;
            ScrollRect sr = scrollGO.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;

            var txt = CreateTMPText("Txt_Credits", scrollGO.transform, Vector2.zero, new Vector2(780f, 1500f), "Créditos...", 18, FontStyles.Normal, new Color(0.8f, 0.8f, 0.9f));
            txt.alignment = TextAlignmentOptions.Top;
            
            sr.content = txt.rectTransform;

            CreateMenuButton("Btn_Back", panel.transform, new Vector2(0f, -440f), "← VOLTAR", () => Object.FindFirstObjectByType<MainMenuManager>().GoBack(), new Color(0.3f, 0.3f, 0.4f));

            var so = new SerializedObject(ui);
            so.FindProperty("creditsText").objectReferenceValue = txt;
            so.FindProperty("scrollRect").objectReferenceValue = sr;
            so.FindProperty("menuConfig").objectReferenceValue = config;
            so.ApplyModifiedProperties();

            return panel;
        }

        private static GameObject BuildLoadingPanel(Transform parent)
        {
            GameObject panel = CreateUIPanel("Panel_Loading", parent, Vector2.zero, Vector2.one, new Color(0.02f, 0.02f, 0.05f, 0.98f));
            LoadingPanelUI ui = panel.AddComponent<LoadingPanelUI>();

            var name = CreateTMPText("Txt_MapName", panel.transform, new Vector2(0f, 100f), new Vector2(800f, 60f), "CARREGANDO...", 36, FontStyles.Bold, ColAccentCyan);

            GameObject progressBG = CreateUIPanel("ProgressBar_BG", panel.transform, new Vector2(0f, 0f), new Vector2(700f, 20f), new Color(0.1f, 0.1f, 0.15f));
            var fill = CreateUIPanel("ProgressBar_Fill", progressBG.transform, Vector2.zero, new Vector2(0f, 20f), ColAccentCyan).AddComponent<Image>();
            
            // Fake Slider for the UI script
            Slider sld = progressBG.AddComponent<Slider>();
            sld.fillRect = fill.rectTransform;
            sld.interactable = false;

            var perc = CreateTMPText("Txt_Percentage", panel.transform, new Vector2(0f, -40f), new Vector2(200f, 35f), "0%", 24, FontStyles.Normal, Color.white);
            var hint = CreateTMPText("Txt_Hint", panel.transform, new Vector2(0f, -120f), new Vector2(750f, 80f), "DICA...", 16, FontStyles.Italic, new Color(0.5f, 0.5f, 0.6f));

            var so = new SerializedObject(ui);
            so.FindProperty("progressBar").objectReferenceValue = sld;
            so.FindProperty("txtMapName").objectReferenceValue = name;
            so.FindProperty("txtPercentage").objectReferenceValue = perc;
            so.FindProperty("txtLoadingHint").objectReferenceValue = hint;
            so.ApplyModifiedProperties();

            return panel;
        }

        // ── Component Generators ──────────────────────────────────────────

        private static GameObject GetOrCreateMapSectorCardPrefab()
        {
            string folder = "Assets/Prefabs/UI";
            string path = $"{folder}/MapSectorCard.prefab";
            
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");

            GameObject root = new GameObject("MapSectorCard");
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(240f, 340f);
            root.AddComponent<Image>().color = ColButtonBg; // Base BG
            
            var card = root.AddComponent<MapSectorCard>();

            Image preview = CreateUIPanel("Img_Preview", root.transform, Vector2.zero, new Vector2(220f, 150f), Color.gray).GetComponent<Image>();
            preview.rectTransform.anchoredPosition = new Vector2(0, 60f);

            Image accent = CreateUIPanel("Img_AccentBar", root.transform, new Vector2(0f, 150f), new Vector2(240f, 10f), ColAccentCyan).GetComponent<Image>();
            
            TMP_Text code = CreateTMPText("Txt_SectorCode", root.transform, new Vector2(0f, -40f), new Vector2(220f, 30f), "SETOR XX", 18, FontStyles.Bold, ColAccentCyan);
            TMP_Text cname = CreateTMPText("Txt_MapName", root.transform, new Vector2(0f, -90f), new Vector2(220f, 60f), "MAPA", 16, FontStyles.Normal, Color.white);
            
            GameObject locked = CreateUIPanel("Overlay_Locked", root.transform, Vector2.zero, new Vector2(240f, 340f), new Color(0,0,0,0.8f));
            CreateTMPText("Img_Lock", locked.transform, Vector2.zero, new Vector2(50f, 50f), "🔒", 40, FontStyles.Normal, Color.white); // Fake icon

            Image outline = CreateUIPanel("Outline_Selected", root.transform, Vector2.zero, new Vector2(250f, 350f), new Color(1,1,1,0)).GetComponent<Image>();

            var so = new SerializedObject(card);
            so.FindProperty("imgPreview").objectReferenceValue = preview;
            so.FindProperty("imgAccentBar").objectReferenceValue = accent;
            so.FindProperty("txtSectorCode").objectReferenceValue = code;
            so.FindProperty("txtMapName").objectReferenceValue = cname;
            so.FindProperty("overlayLocked").objectReferenceValue = locked;
            so.FindProperty("outlineSelected").objectReferenceValue = outline;
            so.ApplyModifiedProperties();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static MenuConfigSO GetOrCreateMenuConfig()
        {
            string path = "Assets/Resources/MenuConfig.asset";
            MenuConfigSO config = AssetDatabase.LoadAssetAtPath<MenuConfigSO>(path);
            if (config == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                config = ScriptableObject.CreateInstance<MenuConfigSO>();
                AssetDatabase.CreateAsset(config, path);
                AssetDatabase.SaveAssets();
            }
            return config;
        }

        private static Slider CreateSlider(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject go = CreateUIPanel(name, parent, pos, size, new Color(0.1f, 0.1f, 0.1f));
            Slider slider = go.AddComponent<Slider>();
            
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillRect = fillArea.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;

            GameObject fill = CreateUIPanel("Fill", fillArea.transform, Vector2.zero, Vector2.zero, ColAccentCyan);
            RectTransform fr = fill.GetComponent<RectTransform>();
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
            
            slider.fillRect = fr;
            slider.value = 0.5f;
            return slider;
        }

        private static Toggle CreateToggle(string name, Transform parent, Vector2 pos, string labelTxt)
        {
            GameObject go = CreateUIPanel(name, parent, pos, new Vector2(40f, 40f), new Color(0.1f, 0.1f, 0.1f));
            Toggle toggle = go.AddComponent<Toggle>();
            
            GameObject checkmark = CreateTMPText("Checkmark", go.transform, Vector2.zero, new Vector2(40f, 40f), "X", 24, FontStyles.Bold, ColAccentCyan).gameObject;
            toggle.graphic = checkmark.GetComponent<TMP_Text>();
            toggle.isOn = true;

            CreateTMPText("Label", go.transform, new Vector2(150f, 0f), new Vector2(250f, 40f), labelTxt, 20, FontStyles.Normal, Color.white).alignment = TextAlignmentOptions.Left;

            return toggle;
        }

        private static GameObject CreateUIPanel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static TMP_Text CreateTMPText(string name, Transform parent, Vector2 position, Vector2 size, string text, int fontSize, FontStyles style, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = position;
            rt.sizeDelta = size;

            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            return tmp;
        }

        private static GameObject CreateMenuButton(string name, Transform parent, Vector2 position, string label, UnityEngine.Events.UnityAction action = null, Color? accentColor = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(360f, 60f);

            Image img = go.AddComponent<Image>();
            img.color = ColButtonBg;

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = accentColor ?? ColAccentCyan;
            cb.pressedColor = Color.white;
            btn.colors = cb;

            CreateTMPText("Label", go.transform, Vector2.zero, new Vector2(340f, 55f), label, 22, FontStyles.Bold, accentColor ?? Color.white);

            if (action != null) UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(btn.onClick, action);
            
            return go;
        }

        private static GameObject CreateSystemGO(string name, GameObject parent, params System.Type[] components)
        {
            GameObject go = new GameObject(name, components);
            go.transform.SetParent(parent.transform);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            return go;
        }

        private static void SetSortOrder(GameObject go, int order)
        {
            Canvas c = go.GetComponent<Canvas>() ?? go.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = order;
        }
    }
}
#endif

