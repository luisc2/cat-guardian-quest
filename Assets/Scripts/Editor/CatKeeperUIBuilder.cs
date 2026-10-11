#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.Editor
{
    public static class CatKeeperUIBuilder
    {
        private const string FONT_PATH = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/CatKeeper/Build Full Gameplay HUD and Shop", false, 100)]
        public static void BuildUI()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            Undo.SetCurrentGroupName("Build CatKeeper UI");
            int undoGroup = Undo.GetCurrentGroup();

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_PATH);
            if (font == null)
            {
                font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }
            if (font == null)
            {
                Debug.LogError("[UIBuilder] Could not find LiberationSans SDF font asset.");
                return;
            }

            // 1. Ensure EventSystem exists
            EnsureEventSystem();

            // 2. Setup or retrieve GameplayCanvas
            GameObject canvasGo = GameObject.Find("GameplayCanvas");
            if (canvasGo != null)
            {
                Undo.DestroyObjectImmediate(canvasGo);
            }

            canvasGo = new GameObject("GameplayCanvas");
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create GameplayCanvas");

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // Ensure GameOverCanvas has higher sorting order so it displays on top when active
            GameObject gameOverCanvasGo = GameObject.Find("GameOverCanvas");
            if (gameOverCanvasGo != null)
            {
                Canvas goc = gameOverCanvasGo.GetComponent<Canvas>();
                if (goc != null) goc.sortingOrder = 20;
            }

            // 3. Create HUD Layer
            GameObject hudPanel = CreateUIObject("HUDPanel", canvasGo.transform);
            StretchFull(hudPanel.GetComponent<RectTransform>());
            hudPanel.AddComponent<CatKeeper.UI.SafeAreaFitter>();

            // â”€â”€ Stability Bar (Top-Left) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            GameObject stabilityGroup = CreateUIObject("StabilityGroup", hudPanel.transform);
            RectTransform stRt = stabilityGroup.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0f, 1f);
            stRt.anchorMax = new Vector2(0f, 1f);
            stRt.pivot = new Vector2(0f, 1f);
            stRt.anchoredPosition = new Vector2(40f, -40f);
            stRt.sizeDelta = new Vector2(340f, 60f);

            TMP_Text stabilityTitle = CreateText("StabilityTitle", stabilityGroup.transform, "ANCHOR STABILITY", font, 14, FontStyles.Bold, new Color(0.4f, 1f, 0.6f), TextAlignmentOptions.Left);
            RectTransform stTitleRt = stabilityTitle.rectTransform;
            stTitleRt.anchorMin = new Vector2(0f, 1f);
            stTitleRt.anchorMax = new Vector2(1f, 1f);
            stTitleRt.pivot = new Vector2(0f, 1f);
            stTitleRt.anchoredPosition = new Vector2(4f, 0f);
            stTitleRt.sizeDelta = new Vector2(0f, 20f);

            GameObject sliderGo = CreateUIObject("StabilitySlider", stabilityGroup.transform);
            RectTransform sliderRt = sliderGo.GetComponent<RectTransform>();
            sliderRt.anchorMin = new Vector2(0f, 0f);
            sliderRt.anchorMax = new Vector2(1f, 0f);
            sliderRt.pivot = new Vector2(0f, 0f);
            sliderRt.anchoredPosition = new Vector2(0f, 4f);
            sliderRt.sizeDelta = new Vector2(0f, 32f);

            Image sliderBg = sliderGo.AddComponent<Image>();
            sliderBg.color = new Color(0.08f, 0.12f, 0.12f, 0.85f);
            sliderBg.raycastTarget = false;

            GameObject fillArea = CreateUIObject("Fill Area", sliderGo.transform);
            RectTransform fillAreaRt = fillArea.GetComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0f);
            fillAreaRt.anchorMax = new Vector2(1f, 1f);
            fillAreaRt.offsetMin = new Vector2(4f, 4f);
            fillAreaRt.offsetMax = new Vector2(-4f, -4f);

            GameObject fill = CreateUIObject("Fill", fillArea.transform);
            RectTransform fillRt = fill.GetComponent<RectTransform>();
            fillRt.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.1f, 0.9f, 0.5f, 1f);
            fillImg.raycastTarget = false;

            Slider stabilitySlider = sliderGo.AddComponent<Slider>();
            stabilitySlider.fillRect = fillRt;
            stabilitySlider.minValue = 0f;
            stabilitySlider.maxValue = 1f;
            stabilitySlider.value = 1f;
            stabilitySlider.interactable = false;
            stabilitySlider.transition = Selectable.Transition.None;

            TMP_Text stabilityLabel = CreateText("StabilityLabel", sliderGo.transform, "100 / 100", font, 16, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(stabilityLabel.rectTransform);

            // â”€â”€ Wave Banner (Top-Center) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            GameObject waveBanner = CreateUIObject("WaveBanner", hudPanel.transform);
            RectTransform wbRt = waveBanner.GetComponent<RectTransform>();
            wbRt.anchorMin = new Vector2(0.5f, 1f);
            wbRt.anchorMax = new Vector2(0.5f, 1f);
            wbRt.pivot = new Vector2(0.5f, 1f);
            wbRt.anchoredPosition = new Vector2(0f, -25f);
            wbRt.sizeDelta = new Vector2(450f, 120f);

            TMP_Text waveLabel = CreateText("WaveLabel", waveBanner.transform, "WAVE 1", font, 40, FontStyles.Bold, new Color(1f, 0.85f, 0.2f), TextAlignmentOptions.Center);
            RectTransform wlRt = waveLabel.rectTransform;
            wlRt.anchorMin = new Vector2(0f, 1f);
            wlRt.anchorMax = new Vector2(1f, 1f);
            wlRt.pivot = new Vector2(0.5f, 1f);
            wlRt.anchoredPosition = new Vector2(0f, 0f);
            wlRt.sizeDelta = new Vector2(0f, 46f);

            TMP_Text enemiesLabel = CreateText("EnemiesLabel", waveBanner.transform, "ENEMIES: 0", font, 20, FontStyles.Normal, new Color(0.9f, 0.9f, 0.9f), TextAlignmentOptions.Center);
            RectTransform elRt = enemiesLabel.rectTransform;
            elRt.anchorMin = new Vector2(0f, 1f);
            elRt.anchorMax = new Vector2(1f, 1f);
            elRt.pivot = new Vector2(0.5f, 1f);
            elRt.anchoredPosition = new Vector2(0f, -46f);
            elRt.sizeDelta = new Vector2(0f, 26f);

            TMP_Text countdownLabel = CreateText("CountdownLabel", waveBanner.transform, "NEXT WAVE IN 10s", font, 26, FontStyles.Bold, new Color(0f, 0.95f, 1f), TextAlignmentOptions.Center);
            RectTransform clRt = countdownLabel.rectTransform;
            clRt.anchorMin = new Vector2(0f, 1f);
            clRt.anchorMax = new Vector2(1f, 1f);
            clRt.pivot = new Vector2(0.5f, 1f);
            clRt.anchoredPosition = new Vector2(0f, -76f);
            clRt.sizeDelta = new Vector2(0f, 32f);
            countdownLabel.gameObject.SetActive(false);

            // â”€â”€ Cat Danger Alert (Below Wave Banner) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            GameObject alertContainer = CreateUIObject("CatAlertContainer", hudPanel.transform);
            RectTransform alertRt = alertContainer.GetComponent<RectTransform>();
            alertRt.anchorMin = new Vector2(0.5f, 1f);
            alertRt.anchorMax = new Vector2(0.5f, 1f);
            alertRt.pivot = new Vector2(0.5f, 1f);
            alertRt.anchoredPosition = new Vector2(0f, -150f);
            alertRt.sizeDelta = new Vector2(400f, 40f);

            GameObject alertIconGo = CreateUIObject("AlertIcon", alertContainer.transform);
            StretchFull(alertIconGo.GetComponent<RectTransform>());
            TMP_Text alertText = CreateText("AlertText", alertIconGo.transform, "âš  ANCHOR UNDER ATTACK âš ", font, 22, FontStyles.Bold, new Color(1f, 0.2f, 0.2f), TextAlignmentOptions.Center);
            StretchFull(alertText.rectTransform);
            alertIconGo.SetActive(false);

            CatAlertUI catAlertUI = alertContainer.AddComponent<CatAlertUI>();
            SetPrivateField(catAlertUI, "alertIcon", alertIconGo);

            // â”€â”€ Currency & Fury (Top-Right) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            GameObject topRightGroup = CreateUIObject("TopRightGroup", hudPanel.transform);
            RectTransform trRt = topRightGroup.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(1f, 1f);
            trRt.anchorMax = new Vector2(1f, 1f);
            trRt.pivot = new Vector2(1f, 1f);
            trRt.anchoredPosition = new Vector2(-40f, -40f);
            trRt.sizeDelta = new Vector2(280f, 90f);

            TMP_Text fragmentsLabel = CreateText("FragmentsLabel", topRightGroup.transform, "â¬¡ 0", font, 32, FontStyles.Bold, new Color(0.2f, 0.9f, 1f), TextAlignmentOptions.Right);
            RectTransform fragRt = fragmentsLabel.rectTransform;
            fragRt.anchorMin = new Vector2(0f, 1f);
            fragRt.anchorMax = new Vector2(1f, 1f);
            fragRt.pivot = new Vector2(1f, 1f);
            fragRt.anchoredPosition = new Vector2(-6f, 0f);
            fragRt.sizeDelta = new Vector2(0f, 36f);

            TMP_Text furyTitle = CreateText("FuryTitle", topRightGroup.transform, "FURY MATRIX", font, 14, FontStyles.Bold, new Color(1f, 0.45f, 0.2f), TextAlignmentOptions.Right);
            RectTransform ftRt = furyTitle.rectTransform;
            ftRt.anchorMin = new Vector2(0f, 0f);
            ftRt.anchorMax = new Vector2(1f, 0f);
            ftRt.pivot = new Vector2(1f, 0f);
            ftRt.anchoredPosition = new Vector2(-4f, 26f);
            ftRt.sizeDelta = new Vector2(0f, 18f);

            GameObject furySliderGo = CreateUIObject("FurySlider", topRightGroup.transform);
            RectTransform fsRt = furySliderGo.GetComponent<RectTransform>();
            fsRt.anchorMin = new Vector2(0f, 0f);
            fsRt.anchorMax = new Vector2(1f, 0f);
            fsRt.pivot = new Vector2(1f, 0f);
            fsRt.anchoredPosition = new Vector2(0f, 2f);
            fsRt.sizeDelta = new Vector2(0f, 22f);

            Image furyBg = furySliderGo.AddComponent<Image>();
            furyBg.color = new Color(0.15f, 0.08f, 0.08f, 0.85f);
            furyBg.raycastTarget = false;

            GameObject furyFillArea = CreateUIObject("Fill Area", furySliderGo.transform);
            RectTransform ffaRt = furyFillArea.GetComponent<RectTransform>();
            ffaRt.anchorMin = new Vector2(0f, 0f);
            ffaRt.anchorMax = new Vector2(1f, 1f);
            ffaRt.offsetMin = new Vector2(3f, 3f);
            ffaRt.offsetMax = new Vector2(-3f, -3f);

            GameObject furyFill = CreateUIObject("Fill", furyFillArea.transform);
            RectTransform ffRt = furyFill.GetComponent<RectTransform>();
            ffRt.sizeDelta = Vector2.zero;
            Image ffImg = furyFill.AddComponent<Image>();
            ffImg.color = new Color(1f, 0.35f, 0.1f, 1f);
            ffImg.raycastTarget = false;

            Slider furySlider = furySliderGo.AddComponent<Slider>();
            furySlider.fillRect = ffRt;
            furySlider.minValue = 0f;
            furySlider.maxValue = 1f;
            furySlider.value = 0f;
            furySlider.interactable = false;
            furySlider.transition = Selectable.Transition.None;

            // â”€â”€ Ammo Display (Bottom-Right) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            GameObject ammoGroup = CreateUIObject("AmmoGroup", hudPanel.transform);
            RectTransform amRt = ammoGroup.GetComponent<RectTransform>();
            amRt.anchorMin = new Vector2(1f, 0f);
            amRt.anchorMax = new Vector2(1f, 0f);
            amRt.pivot = new Vector2(1f, 0f);
            amRt.anchoredPosition = new Vector2(-40f, 40f);
            amRt.sizeDelta = new Vector2(260f, 80f);

            TMP_Text ammoLabel = CreateText("AmmoLabel", ammoGroup.transform, "30 / 30", font, 40, FontStyles.Bold, Color.white, TextAlignmentOptions.Right);
            RectTransform alRt = ammoLabel.rectTransform;
            alRt.anchorMin = new Vector2(0f, 0f);
            alRt.anchorMax = new Vector2(1f, 0f);
            alRt.pivot = new Vector2(1f, 0f);
            alRt.anchoredPosition = new Vector2(0f, 0f);
            alRt.sizeDelta = new Vector2(0f, 46f);

            GameObject reloadIndicator = CreateUIObject("ReloadIndicator", ammoGroup.transform);
            RectTransform riRt = reloadIndicator.GetComponent<RectTransform>();
            riRt.anchorMin = new Vector2(0f, 1f);
            riRt.anchorMax = new Vector2(1f, 1f);
            riRt.pivot = new Vector2(1f, 1f);
            riRt.anchoredPosition = new Vector2(0f, 0f);
            riRt.sizeDelta = new Vector2(0f, 28f);

            TMP_Text reloadText = CreateText("ReloadText", reloadIndicator.transform, "RELOADING...", font, 20, FontStyles.Bold, new Color(1f, 0.25f, 0.25f), TextAlignmentOptions.Right);
            StretchFull(reloadText.rectTransform);
            reloadIndicator.SetActive(false);

            // â”€â”€ Fury Full-screen Tint Overlay â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
            GameObject furyOverlay = CreateUIObject("FuryActiveOverlay", canvasGo.transform);
            StretchFull(furyOverlay.GetComponent<RectTransform>());
            Image foImg = furyOverlay.AddComponent<Image>();
            foImg.color = new Color(1f, 0.1f, 0f, 0.18f);
            foImg.raycastTarget = false;
            furyOverlay.SetActive(false);

            // 4. Create Upgrade Shop Panel
            GameObject shopPanel = CreateUIObject("UpgradeShopPanel", canvasGo.transform);
            RectTransform shopRt = shopPanel.GetComponent<RectTransform>();
            shopRt.anchorMin = new Vector2(0.5f, 0.5f);
            shopRt.anchorMax = new Vector2(0.5f, 0.5f);
            shopRt.pivot = new Vector2(0.5f, 0.5f);
            shopRt.anchoredPosition = Vector2.zero;
            shopRt.sizeDelta = new Vector2(680f, 560f);

            Image shopBg = shopPanel.AddComponent<Image>();
            shopBg.color = new Color(0.06f, 0.08f, 0.11f, 0.95f);
            shopBg.raycastTarget = true; // Block clicks through shop window

            TMP_Text shopTitle = CreateText("ShopTitle", shopPanel.transform, "CYBERNETIC ARSENAL", font, 28, FontStyles.Bold, new Color(0.35f, 0.75f, 1f), TextAlignmentOptions.Center);
            RectTransform sttRt = shopTitle.rectTransform;
            sttRt.anchorMin = new Vector2(0f, 1f);
            sttRt.anchorMax = new Vector2(1f, 1f);
            sttRt.pivot = new Vector2(0.5f, 1f);
            sttRt.anchoredPosition = new Vector2(0f, -25f);
            sttRt.sizeDelta = new Vector2(0f, 36f);

            TMP_Text shopSubtitle = CreateText("ShopSubtitle", shopPanel.transform, "UPGRADE MATRIX & DEFENSE SYSTEMS", font, 14, FontStyles.Normal, new Color(0.6f, 0.7f, 0.8f), TextAlignmentOptions.Center);
            RectTransform ssRt = shopSubtitle.rectTransform;
            ssRt.anchorMin = new Vector2(0f, 1f);
            ssRt.anchorMax = new Vector2(1f, 1f);
            ssRt.pivot = new Vector2(0.5f, 1f);
            ssRt.anchoredPosition = new Vector2(0f, -58f);
            ssRt.sizeDelta = new Vector2(0f, 22f);

            TMP_Text shopFragments = CreateText("ShopFragments", shopPanel.transform, "AVAILABLE: 0 â¬¡", font, 22, FontStyles.Bold, new Color(0.3f, 1f, 0.5f), TextAlignmentOptions.Center);
            RectTransform sfrRt = shopFragments.rectTransform;
            sfrRt.anchorMin = new Vector2(0f, 1f);
            sfrRt.anchorMax = new Vector2(1f, 1f);
            sfrRt.pivot = new Vector2(0.5f, 1f);
            sfrRt.anchoredPosition = new Vector2(0f, -86f);
            sfrRt.sizeDelta = new Vector2(0f, 28f);

            Vector2 shopBtnSize = new Vector2(285f, 52f);

            // Left Column (Arsenal)
            Button btnDamage = CreateShopButton("BtnBuyDamage", shopPanel.transform, new Vector2(-155f, -140f), "[ WEAPON DAMAGE +10 ]", "3 â¬¡", font, new Color(0.15f, 0.2f, 0.28f), shopBtnSize);
            Button btnFireRate = CreateShopButton("BtnBuyFireRate", shopPanel.transform, new Vector2(-155f, -202f), "[ FIRE RATE +15% ]", "4 â¬¡", font, new Color(0.15f, 0.2f, 0.28f), shopBtnSize);
            Button btnScatterShotgun = CreateShopButton("BtnBuyScatterShotgun", shopPanel.transform, new Vector2(-155f, -264f), "[ SCATTER SHOTGUN ]", "6 â¬¡", font, new Color(0.18f, 0.25f, 0.35f), shopBtnSize);
            Button btnQuantumArc = CreateShopButton("BtnBuyQuantumArc", shopPanel.transform, new Vector2(-155f, -326f), "[ QUANTUM ARC BEAM ]", "10 â¬¡", font, new Color(0.18f, 0.25f, 0.35f), shopBtnSize);

            // Right Column (Mobility & Defense)
            Button btnCarrierAgility = CreateShopButton("BtnBuyCarrierAgility", shopPanel.transform, new Vector2(155f, -140f), "[ CARRIER AGILITY +25% ]", "4 â¬¡", font, new Color(0.12f, 0.28f, 0.26f), shopBtnSize);
            Button btnTemporalAegis = CreateShopButton("BtnBuyTemporalAegis", shopPanel.transform, new Vector2(155f, -202f), "[ TEMPORAL AEGIS SHIELD ]", "4 â¬¡", font, new Color(0.12f, 0.28f, 0.26f), shopBtnSize);
            Button btnHealCat = CreateShopButton("BtnBuyHealCat", shopPanel.transform, new Vector2(155f, -264f), "[ REPAIR ANCHOR +20 HP ]", "5 â¬¡", font, new Color(0.12f, 0.24f, 0.2f), shopBtnSize);
            Button btnMaxStab = CreateShopButton("BtnBuyMaxStability", shopPanel.transform, new Vector2(155f, -326f), "[ OVERCLOCK CORE +25 MAX HP ]", "8 â¬¡", font, new Color(0.12f, 0.24f, 0.2f), shopBtnSize);

            TMP_Text statusFeedback = CreateText("StatusFeedback", shopPanel.transform, string.Empty, font, 16, FontStyles.Bold, new Color(1f, 0.7f, 0.2f), TextAlignmentOptions.Center);
            RectTransform sfbRt = statusFeedback.rectTransform;
            sfbRt.anchorMin = new Vector2(0f, 0f);
            sfbRt.anchorMax = new Vector2(1f, 0f);
            sfbRt.pivot = new Vector2(0.5f, 0f);
            sfbRt.anchoredPosition = new Vector2(0f, 85f);
            sfbRt.sizeDelta = new Vector2(500f, 26f);

            Button btnReady = CreateActionButton("BtnReadyNextWave", shopPanel.transform, new Vector2(0f, 30f), "READY (START NEXT WAVE)", font, new Color(0.12f, 0.55f, 0.25f));

            shopPanel.SetActive(false);

            // 5. Wire UIManager
            UIManager uiManager = canvasGo.AddComponent<UIManager>();
            var uiSo = new SerializedObject(uiManager);
            uiSo.FindProperty("stabilitySlider").objectReferenceValue = stabilitySlider;
            uiSo.FindProperty("stabilityLabel").objectReferenceValue = stabilityLabel;
            uiSo.FindProperty("furySlider").objectReferenceValue = furySlider;
            uiSo.FindProperty("furyActiveOverlay").objectReferenceValue = furyOverlay;
            uiSo.FindProperty("waveLabel").objectReferenceValue = waveLabel;
            uiSo.FindProperty("enemiesLabel").objectReferenceValue = enemiesLabel;
            uiSo.FindProperty("countdownLabel").objectReferenceValue = countdownLabel;
            uiSo.FindProperty("ammoLabel").objectReferenceValue = ammoLabel;
            uiSo.FindProperty("reloadIndicator").objectReferenceValue = reloadIndicator;
            uiSo.FindProperty("fragmentsLabel").objectReferenceValue = fragmentsLabel;
            uiSo.ApplyModifiedProperties();

            // 6. Ensure UpgradeShop logic exists
            UpgradeShop shopLogic = Object.FindFirstObjectByType<UpgradeShop>();
            if (shopLogic == null)
            {
                GameObject shopMgr = GameObject.Find("ShopManager");
                if (shopMgr == null)
                {
                    shopMgr = new GameObject("ShopManager");
                    Undo.RegisterCreatedObjectUndo(shopMgr, "Create ShopManager");
                }
                shopLogic = shopMgr.AddComponent<UpgradeShop>();
            }

            // 7. Wire UpgradeShopUI
            UpgradeShopUI shopUI = canvasGo.AddComponent<UpgradeShopUI>();
            var shopSo = new SerializedObject(shopUI);
            shopSo.FindProperty("shopPanel").objectReferenceValue = shopPanel;
            shopSo.FindProperty("btnBuyDamage").objectReferenceValue = btnDamage;
            shopSo.FindProperty("btnBuyFireRate").objectReferenceValue = btnFireRate;
            shopSo.FindProperty("btnBuyScatterShotgun").objectReferenceValue = btnScatterShotgun;
            shopSo.FindProperty("btnBuyQuantumArc").objectReferenceValue = btnQuantumArc;
            shopSo.FindProperty("btnBuyCarrierAgility").objectReferenceValue = btnCarrierAgility;
            shopSo.FindProperty("btnBuyTemporalAegis").objectReferenceValue = btnTemporalAegis;
            shopSo.FindProperty("btnBuyHealCat").objectReferenceValue = btnHealCat;
            shopSo.FindProperty("btnBuyMaxStability").objectReferenceValue = btnMaxStab;
            shopSo.FindProperty("btnCloseOrReady").objectReferenceValue = btnReady;
            shopSo.FindProperty("fragmentsCounterText").objectReferenceValue = shopFragments;
            shopSo.FindProperty("statusFeedbackText").objectReferenceValue = statusFeedback;
            shopSo.ApplyModifiedProperties();

            // 8. Create Mobile Virtual Controls Layer
            BuildMobileControls(canvasGo.transform, font);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log("[UIBuilder] Complete HUD, Upgrade Shop, and Mobile Controls successfully created and wired in SampleScene.unity!");
        }

        private static void BuildMobileControls(Transform canvasTransform, TMP_FontAsset font)
        {
            GameObject controlsPanel = CreateUIObject("MobileControlsPanel", canvasTransform);
            StretchFull(controlsPanel.GetComponent<RectTransform>());

            // Cyberpunk palette
            Color colCyan   = new Color(0.05f, 0.75f, 1.00f, 1.00f);
            Color colOrange = new Color(1.00f, 0.45f, 0.10f, 1.00f);
            Color colRed    = new Color(0.95f, 0.15f, 0.20f, 1.00f);
            Color colGold   = new Color(0.95f, 0.70f, 0.05f, 1.00f);
            Color colTeal   = new Color(0.05f, 0.55f, 0.50f, 1.00f);
            Color colPurple = new Color(0.55f, 0.10f, 0.90f, 1.00f);
            Color colBlue   = new Color(0.10f, 0.45f, 0.95f, 1.00f);

            // Move Joystick - bottom left, cyan
            VirtualJoystick moveJoy = CreateJoystick("MoveJoystick", controlsPanel.transform,
                new Vector2(200f, 200f), new Vector2(200f, 200f),
                new Color(0.05f, 0.14f, 0.22f, 0.82f), colCyan, "MOVE", font);

            // Aim Joystick - bottom right, orange
            VirtualJoystick aimJoy = CreateJoystick("AimJoystick", controlsPanel.transform,
                new Vector2(-200f, 200f), new Vector2(200f, 200f),
                new Color(0.20f, 0.08f, 0.04f, 0.82f), colOrange, "AIM", font);

            // FIRE button - large red, right side
            GameObject btnShootGo = CreateRoundButton("BtnShoot", controlsPanel.transform,
                new Vector2(-430f, 220f), new Vector2(130f, 130f),
                colRed, "FIRE", font, 26);
            PointerHoldButton shootHold = btnShootGo.AddComponent<PointerHoldButton>();

            // DROP CAT button - gold, above FIRE
            GameObject btnDropCatGo = CreateRoundButton("BtnDropCat", controlsPanel.transform,
                new Vector2(-430f, 378f), new Vector2(94f, 94f),
                colGold, "DROP\nCAT", font, 14);
            PointerHoldButton btnDropCat = btnDropCatGo.AddComponent<PointerHoldButton>();

            // RELOAD button - teal pill
            GameObject btnReloadGo = CreatePillButton("BtnReload", controlsPanel.transform,
                new Vector2(-310f, 72f), new Vector2(115f, 56f),
                colTeal, "RELOAD", font, 14);
            Button btnReload = btnReloadGo.GetComponent<Button>();

            // DASH button - purple pill
            GameObject btnDashGo = CreatePillButton("BtnDash", controlsPanel.transform,
                new Vector2(-310f, 142f), new Vector2(115f, 56f),
                colPurple, "DASH", font, 14);
            Button btnDash = btnDashGo.GetComponent<Button>();

            // EMP button - blue pill
            GameObject btnEmpGo = CreatePillButton("BtnEMP", controlsPanel.transform,
                new Vector2(-445f, 72f), new Vector2(100f, 56f),
                colBlue, "EMP", font, 14);
            Button btnEmp = btnEmpGo.GetComponent<Button>();

            // Wire MobileInputManager
            MobileInputManager mobileInput = Object.FindFirstObjectByType<MobileInputManager>();
            if (mobileInput != null)
            {
                var mimSo = new SerializedObject(mobileInput);
                var propMoveJoy = mimSo.FindProperty("moveJoystick");
                if (propMoveJoy != null) propMoveJoy.objectReferenceValue = moveJoy;
                var propAimJoy = mimSo.FindProperty("aimJoystick");
                if (propAimJoy != null) propAimJoy.objectReferenceValue = aimJoy;
                mimSo.ApplyModifiedProperties();

                UnityEventTools.AddPersistentListener(shootHold.onPointerDown,  mobileInput.OnShootButtonPressed);
                UnityEventTools.AddPersistentListener(shootHold.onPointerUp,    mobileInput.OnShootButtonReleased);
                UnityEventTools.AddPersistentListener(btnDropCat.onPointerDown, mobileInput.OnDropCatButtonPressed);
                UnityEventTools.AddPersistentListener(btnReload.onClick,        mobileInput.OnReloadButtonPressed);
                UnityEventTools.AddPersistentListener(btnDash.onClick,          mobileInput.OnDashButtonPressed);
                UnityEventTools.AddPersistentListener(btnEmp.onClick,           mobileInput.OnEMPButtonPressed);
            }
        }

        // Round action button (for FIRE, DROP CAT)
        private static GameObject CreateRoundButton(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color color, string label, TMP_FontAsset font, int fontSize)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;

            // Gloss inner ring
            GameObject ring = CreateUIObject("Ring", go.transform);
            RectTransform ringRt = ring.GetComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.05f, 0.05f);
            ringRt.anchorMax = new Vector2(0.95f, 0.95f);
            ringRt.offsetMin = Vector2.zero;
            ringRt.offsetMax = Vector2.zero;
            Image ringImg = ring.AddComponent<Image>();
            ringImg.color = new Color(1f, 1f, 1f, 0.14f);
            ringImg.raycastTarget = false;

            // Top gloss highlight
            GameObject gloss = CreateUIObject("Gloss", go.transform);
            RectTransform glossRt = gloss.GetComponent<RectTransform>();
            glossRt.anchorMin = new Vector2(0.1f, 0.58f);
            glossRt.anchorMax = new Vector2(0.9f, 0.92f);
            glossRt.offsetMin = Vector2.zero;
            glossRt.offsetMax = Vector2.zero;
            Image glossImg = gloss.AddComponent<Image>();
            glossImg.color = new Color(1f, 1f, 1f, 0.18f);
            glossImg.raycastTarget = false;

            TMP_Text txt = CreateText("Label", go.transform, label, font, fontSize, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);

            return go;
        }

        // Pill action button (for RELOAD, DASH, EMP)
        private static GameObject CreatePillButton(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color color, string label, TMP_FontAsset font, int fontSize)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor      = color;
            cb.highlightedColor = color * 1.35f;
            cb.pressedColor     = color * 0.70f;
            cb.selectedColor    = color;
            btn.colors = cb;

            // Top highlight strip
            GameObject strip = CreateUIObject("Highlight", go.transform);
            RectTransform stripRt = strip.GetComponent<RectTransform>();
            stripRt.anchorMin = new Vector2(0f, 0.55f);
            stripRt.anchorMax = new Vector2(1f, 1f);
            stripRt.offsetMin = new Vector2(4f, 0f);
            stripRt.offsetMax = new Vector2(-4f, -2f);
            Image stripImg = strip.AddComponent<Image>();
            stripImg.color = new Color(1f, 1f, 1f, 0.12f);
            stripImg.raycastTarget = false;

            TMP_Text txt = CreateText("Label", go.transform, label, font, fontSize, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);

            return go;
        }


        private static VirtualJoystick CreateJoystick(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color ringColor, Color knobColor, string label, TMP_FontAsset font)
        {
            GameObject joyGo = CreateUIObject(name, parent);
            RectTransform rt = joyGo.GetComponent<RectTransform>();
            bool isLeft = (anchoredPos.x >= 0f);

            rt.anchorMin = isLeft ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
            rt.anchorMax = isLeft ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            // Outer ring
            Image ringImg = joyGo.AddComponent<Image>();
            ringImg.color = ringColor;
            ringImg.raycastTarget = true;

            // Inner translucent accent circle
            GameObject innerRing = CreateUIObject("InnerRing", joyGo.transform);
            RectTransform irRt = innerRing.GetComponent<RectTransform>();
            irRt.anchorMin = new Vector2(0.08f, 0.08f);
            irRt.anchorMax = new Vector2(0.92f, 0.92f);
            irRt.offsetMin = Vector2.zero;
            irRt.offsetMax = Vector2.zero;
            Image irImg = innerRing.AddComponent<Image>();
            irImg.color = new Color(knobColor.r, knobColor.g, knobColor.b, 0.18f);
            irImg.raycastTarget = false;

            // Label
            TMP_Text labelTmp = CreateText("Label", joyGo.transform, label, font, 13, FontStyles.Bold, new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.Center);
            RectTransform ltRt = labelTmp.rectTransform;
            ltRt.anchorMin = new Vector2(0f, 0f);
            ltRt.anchorMax = new Vector2(1f, 0f);
            ltRt.pivot = new Vector2(0.5f, 0f);
            ltRt.anchoredPosition = new Vector2(0f, 8f);
            ltRt.sizeDelta = new Vector2(0f, 18f);

            // Knob handle
            GameObject knobGo = CreateUIObject("Handle", joyGo.transform);
            RectTransform knobRt = knobGo.GetComponent<RectTransform>();
            knobRt.anchorMin = new Vector2(0.5f, 0.5f);
            knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.anchoredPosition = Vector2.zero;
            knobRt.sizeDelta = new Vector2(size.x * 0.40f, size.y * 0.40f);

            Image knobImg = knobGo.AddComponent<Image>();
            knobImg.color = knobColor;
            knobImg.raycastTarget = false;

            // Gloss on knob
            GameObject knobGloss = CreateUIObject("Gloss", knobGo.transform);
            RectTransform kgRt = knobGloss.GetComponent<RectTransform>();
            kgRt.anchorMin = new Vector2(0.1f, 0.5f);
            kgRt.anchorMax = new Vector2(0.9f, 0.95f);
            kgRt.offsetMin = Vector2.zero;
            kgRt.offsetMax = Vector2.zero;
            Image kgImg = knobGloss.AddComponent<Image>();
            kgImg.color = new Color(1f, 1f, 1f, 0.22f);
            kgImg.raycastTarget = false;

            VirtualJoystick vj = joyGo.AddComponent<VirtualJoystick>();
            var so = new SerializedObject(vj);
            so.FindProperty("containerRect").objectReferenceValue = rt;
            so.FindProperty("handle").objectReferenceValue = knobRt;
            so.FindProperty("handleRange").floatValue = 1f;
            so.FindProperty("deadZone").floatValue = 0.08f;
            so.ApplyModifiedProperties();

            return vj;
        }


        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TMP_Text CreateText(string name, Transform parent, string text, TMP_FontAsset font, float fontSize, FontStyles style, Color color, TextAlignmentOptions alignment)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateShopButton(string name, Transform parent, Vector2 anchoredPos, string title, string cost, TMP_FontAsset font, Color bgColor, Vector2? size = null)
        {
            GameObject btnGo = CreateUIObject(name, parent);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size ?? new Vector2(285f, 52f);

            Image img = btnGo.AddComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            Button btn = btnGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = bgColor * 1.35f;
            cb.pressedColor = bgColor * 0.8f;
            cb.selectedColor = bgColor;
            btn.colors = cb;

            TMP_Text titleText = CreateText("Title", btnGo.transform, title, font, 13, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            RectTransform ttRt = titleText.rectTransform;
            ttRt.anchorMin = new Vector2(0f, 0f);
            ttRt.anchorMax = new Vector2(0.75f, 1f);
            ttRt.offsetMin = new Vector2(10f, 0f);
            ttRt.offsetMax = new Vector2(0f, 0f);

            TMP_Text costText = CreateText("Cost", btnGo.transform, cost, font, 15, FontStyles.Bold, new Color(0.2f, 0.95f, 1f), TextAlignmentOptions.Right);
            RectTransform ctRt = costText.rectTransform;
            ctRt.anchorMin = new Vector2(0.72f, 0f);
            ctRt.anchorMax = new Vector2(1f, 1f);
            ctRt.offsetMin = new Vector2(0f, 0f);
            ctRt.offsetMax = new Vector2(-10f, 0f);

            return btn;
        }

        private static Button CreateActionButton(string name, Transform parent, Vector2 anchoredPosFromBottom, string text, TMP_FontAsset font, Color bgColor)
        {
            GameObject btnGo = CreateUIObject(name, parent);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPosFromBottom;
            rt.sizeDelta = new Vector2(480f, 50f);

            Image img = btnGo.AddComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            Button btn = btnGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = bgColor;
            cb.highlightedColor = bgColor * 1.3f;
            cb.pressedColor = bgColor * 0.75f;
            cb.selectedColor = bgColor;
            btn.colors = cb;

            TMP_Text btnText = CreateText("Label", btnGo.transform, text, font, 20, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            StretchFull(btnText.rectTransform);

            return btn;
        }

        private static void EnsureEventSystem()
        {
            var es = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (es == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
                Undo.RegisterCreatedObjectUndo(esGo, "Create EventSystem");
            }
        }

        [MenuItem("Tools/CatKeeper/Setup Audio Manager")]
        public static void SetupAudioManager()
        {
            GameObject audioMgrGo = GameObject.Find("[AudioManager]");
            if (audioMgrGo == null)
            {
                audioMgrGo = new GameObject("[AudioManager]");
                Undo.RegisterCreatedObjectUndo(audioMgrGo, "Create AudioManager");
            }

            var audioMgr = audioMgrGo.GetComponent<AudioManager>();
            if (audioMgr == null)
            {
                audioMgr = audioMgrGo.AddComponent<AudioManager>();
            }

            var so = new SerializedObject(audioMgr);
            so.Update();

            void WireClip(string propName, string filename)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/SFX/{filename}");
                var prop = so.FindProperty(propName);
                if (prop != null)
                {
                    prop.objectReferenceValue = clip;
                }
            }

            WireClip("laserFireClip", "sfx_laser_fire.wav");
            WireClip("laserHitClip", "sfx_laser_hit.wav");
            WireClip("reloadStartClip", "sfx_reload_start.wav");
            WireClip("reloadFinishClip", "sfx_reload_finish.wav");
            WireClip("catHappyClip", "sfx_cat_meow_happy.wav");
            WireClip("catDistressClip", "sfx_cat_meow_distress.wav");
            WireClip("furyActivateClip", "sfx_fury_activate.wav");
            WireClip("enemyExplodeClip", "sfx_enemy_explode.wav");
            WireClip("fragmentPickupClip", "sfx_fragment_pickup.wav");
            WireClip("shopPurchaseClip", "sfx_shop_purchase.wav");
            WireClip("shopFailClip", "sfx_shop_fail.wav");
            WireClip("waveHornClip", "sfx_wave_horn.wav");

            so.ApplyModifiedProperties();

            // Wire PlayerCombat furyActivateSFX
            var combat = Object.FindAnyObjectByType<PlayerCombat>();
            if (combat != null)
            {
                var combatSo = new SerializedObject(combat);
                combatSo.Update();
                var furyClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_fury_activate.wav");
                var furyProp = combatSo.FindProperty("furyActivateSFX");
                if (furyProp != null) furyProp.objectReferenceValue = furyClip;

                var audioSrcProp = combatSo.FindProperty("audioSource");
                if (audioSrcProp != null && audioSrcProp.objectReferenceValue == null)
                {
                    var pAudio = combat.GetComponent<AudioSource>();
                    if (pAudio == null) pAudio = combat.gameObject.AddComponent<AudioSource>();
                    pAudio.playOnAwake = false;
                    audioSrcProp.objectReferenceValue = pAudio;
                }
                combatSo.ApplyModifiedProperties();
            }

            // Wire CatSystem audio fields
            var catSystem = Object.FindAnyObjectByType<CatSystem>();
            if (catSystem != null)
            {
                var catSo = new SerializedObject(catSystem);
                catSo.Update();
                var happyClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_cat_meow_happy.wav");
                var distressClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_cat_meow_distress.wav");

                var droppedProp = catSo.FindProperty("droppedMeow");
                if (droppedProp != null) droppedProp.objectReferenceValue = distressClip;

                var capturedProp = catSo.FindProperty("capturedMeow");
                if (capturedProp != null) capturedProp.objectReferenceValue = distressClip;

                var catAudioProp = catSo.FindProperty("audioSource");
                if (catAudioProp != null && catAudioProp.objectReferenceValue == null)
                {
                    var cAudio = catSystem.GetComponent<AudioSource>();
                    if (cAudio == null) cAudio = catSystem.gameObject.AddComponent<AudioSource>();
                    cAudio.playOnAwake = false;
                    catAudioProp.objectReferenceValue = cAudio;
                }
                catSo.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

            Debug.Log("[CatKeeperUIBuilder] AudioManager successfully configured and wired in scene!");
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }
    }
}
#endif


