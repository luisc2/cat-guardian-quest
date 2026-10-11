using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using CatKeeper.UI;

namespace CatKeeper.EditorScripts
{
    public static class InGameHUDBuilder
    {
        [MenuItem("Tools/CatKeeper/Build Polished In-Game HUD")]
        public static void BuildHUD()
        {
            // 1. Canvas Raiz
            GameObject canvasObj = new GameObject("InGame_HUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<GraphicRaycaster>();

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Cores Temáticas
            Color darkBg = new Color(0.04f, 0.06f, 0.12f, 0.85f);
            Color neonCyan = new Color(0f, 0.95f, 1f, 1f);
            Color amberGold = new Color(1f, 0.76f, 0.18f, 1f);
            Color alertRed = new Color(1f, 0.2f, 0.25f, 1f);

            // 2. Safe Area Container
            GameObject safeArea = new GameObject("SafeAreaContainer");
            safeArea.transform.SetParent(canvasObj.transform, false);
            RectTransform safeRect = safeArea.AddComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeArea.AddComponent<CatKeeper.UI.SafeAreaFitter>();

            // ==========================================
            // TOP LEFT: Cat HUD Widget (Status da Âncora)
            // ==========================================
            GameObject catWidgetObj = new GameObject("CatHUDWidget");
            catWidgetObj.transform.SetParent(safeArea.transform, false);
            RectTransform catWidgetRect = catWidgetObj.AddComponent<RectTransform>();
            catWidgetRect.anchorMin = new Vector2(0, 1);
            catWidgetRect.anchorMax = new Vector2(0, 1);
            catWidgetRect.pivot = new Vector2(0, 1);
            catWidgetRect.sizeDelta = new Vector2(360, 110);
            catWidgetRect.anchoredPosition = Vector2.zero;

            Image catBg = catWidgetObj.AddComponent<Image>();
            catBg.color = darkBg;

            // Borda Brilhante
            GameObject borderObj = new GameObject("GlowBorder");
            borderObj.transform.SetParent(catWidgetObj.transform, false);
            RectTransform borderRect = borderObj.AddComponent<RectTransform>();
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.sizeDelta = Vector2.zero;
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.color = neonCyan;
            borderImg.type = Image.Type.Simple;

            // Ícone do Gato
            GameObject iconObj = new GameObject("CatIcon");
            iconObj.transform.SetParent(catWidgetObj.transform, false);
            RectTransform iconRect = iconObj.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0, 0.5f);
            iconRect.anchorMax = new Vector2(0, 0.5f);
            iconRect.pivot = new Vector2(0, 0.5f);
            iconRect.sizeDelta = new Vector2(80, 80);
            iconRect.anchoredPosition = new Vector2(15, 0);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.color = new Color(0.15f, 0.25f, 0.45f, 1f);

            // Nome do Arquétipo
            GameObject nameObj = new GameObject("CatNameText");
            nameObj.transform.SetParent(catWidgetObj.transform, false);
            RectTransform nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 1);
            nameRect.anchorMax = new Vector2(0, 1);
            nameRect.pivot = new Vector2(0, 1);
            nameRect.sizeDelta = new Vector2(240, 35);
            nameRect.anchoredPosition = new Vector2(105, -12);
            TextMeshProUGUI nameText = nameObj.AddComponent<TextMeshProUGUI>();
            nameText.text = "TAURIEL-01 [ANCORA]";
            nameText.fontSize = 20;
            nameText.fontStyle = FontStyles.Bold;
            nameText.color = Color.white;

            // Raiz da Barra de Escudo (Bastet)
            GameObject shieldRoot = new GameObject("BastetShieldBar");
            shieldRoot.transform.SetParent(catWidgetObj.transform, false);
            RectTransform shieldRect = shieldRoot.AddComponent<RectTransform>();
            shieldRect.anchorMin = new Vector2(0, 0);
            shieldRect.anchorMax = new Vector2(0, 0);
            shieldRect.pivot = new Vector2(0, 0);
            shieldRect.sizeDelta = new Vector2(235, 24);
            shieldRect.anchoredPosition = new Vector2(105, 20);

            Image shieldBg = shieldRoot.AddComponent<Image>();
            shieldBg.color = new Color(0.1f, 0.15f, 0.25f, 1f);

            GameObject shieldFillObj = new GameObject("Fill");
            shieldFillObj.transform.SetParent(shieldRoot.transform, false);
            RectTransform fillRect = shieldFillObj.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;
            Image shieldFillImg = shieldFillObj.AddComponent<Image>();
            shieldFillImg.color = amberGold;
            shieldFillImg.type = Image.Type.Filled;
            shieldFillImg.fillMethod = Image.FillMethod.Horizontal;
            shieldFillImg.fillAmount = 1f;

            GameObject shieldValObj = new GameObject("ValueText");
            shieldValObj.transform.SetParent(shieldRoot.transform, false);
            RectTransform valRect = shieldValObj.AddComponent<RectTransform>();
            valRect.anchorMin = Vector2.zero;
            valRect.anchorMax = Vector2.one;
            valRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI valText = shieldValObj.AddComponent<TextMeshProUGUI>();
            valText.text = "80/80";
            valText.fontSize = 16;
            valText.alignment = TextAlignmentOptions.Center;
            valText.color = Color.black;

            CatHUDWidget widgetComp = catWidgetObj.AddComponent<CatHUDWidget>();
            // Configurar referências via SerializedObject
            SerializedObject soWidget = new SerializedObject(widgetComp);
            soWidget.FindProperty("catIconImage").objectReferenceValue = iconImg;
            soWidget.FindProperty("catNameText").objectReferenceValue = nameText;
            soWidget.FindProperty("statusBorderGlow").objectReferenceValue = borderImg;
            soWidget.FindProperty("shieldBarRoot").objectReferenceValue = shieldRoot;
            soWidget.FindProperty("shieldFillImage").objectReferenceValue = shieldFillImg;
            soWidget.FindProperty("shieldValueText").objectReferenceValue = valText;
            soWidget.ApplyModifiedProperties();

            // ==========================================
            // TOP RIGHT: In-Run Entropy Orbs (⚛ InRunWalletHUD)
            // ==========================================
            GameObject walletObj = new GameObject("InRunWalletHUD");
            walletObj.transform.SetParent(safeArea.transform, false);
            RectTransform walletRect = walletObj.AddComponent<RectTransform>();
            walletRect.anchorMin = new Vector2(1, 1);
            walletRect.anchorMax = new Vector2(1, 1);
            walletRect.pivot = new Vector2(1, 1);
            walletRect.sizeDelta = new Vector2(220, 60);
            walletRect.anchoredPosition = Vector2.zero;

            Image walletBg = walletObj.AddComponent<Image>();
            walletBg.color = darkBg;

            GameObject walletTextObj = new GameObject("OrbsText");
            walletTextObj.transform.SetParent(walletObj.transform, false);
            RectTransform wtRect = walletTextObj.AddComponent<RectTransform>();
            wtRect.anchorMin = Vector2.zero;
            wtRect.anchorMax = Vector2.one;
            wtRect.sizeDelta = Vector2.zero;
            TextMeshProUGUI wtText = walletTextObj.AddComponent<TextMeshProUGUI>();
            wtText.text = "⬡ 0";
            wtText.fontSize = 28;
            wtText.fontStyle = FontStyles.Bold;
            wtText.color = neonCyan;
            wtText.alignment = TextAlignmentOptions.Center;

            InRunWalletHUD walletComp = walletObj.AddComponent<InRunWalletHUD>();
            SerializedObject soWallet = new SerializedObject(walletComp);
            soWallet.FindProperty("orbsCountText").objectReferenceValue = wtText;
            soWallet.FindProperty("orbBadgeTransform").objectReferenceValue = walletObj.transform;
            soWallet.ApplyModifiedProperties();

            // ==========================================
            // OFF-SCREEN MARKER: Seta de Resgate do Gato
            // ==========================================
            GameObject markerObj = new GameObject("CatOffScreenMarker");
            markerObj.transform.SetParent(canvasObj.transform, false);
            RectTransform markerRect = markerObj.AddComponent<RectTransform>();
            markerRect.sizeDelta = new Vector2(60, 60);

            CanvasGroup markerCg = markerObj.AddComponent<CanvasGroup>();
            markerCg.alpha = 0f; // Começa oculto

            Image markerImg = markerObj.AddComponent<Image>();
            markerImg.color = alertRed;

            CatOffScreenIndicator markerComp = markerObj.AddComponent<CatOffScreenIndicator>();
            SerializedObject soMarker = new SerializedObject(markerComp);
            SerializedProperty rootProp = soMarker.FindProperty("_indicatorRoot");
            if (rootProp != null) rootProp.objectReferenceValue = markerRect;
            SerializedProperty imgProp = soMarker.FindProperty("_indicatorImage");
            if (imgProp != null) imgProp.objectReferenceValue = markerImg;
            soMarker.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(canvasObj, "Build Polished In-Game HUD");
            Selection.activeGameObject = canvasObj;

            Debug.Log("[CatKeeper] InGame_HUD_Canvas construído com sucesso e pronto para testes mobile!");
        }
    }
}
