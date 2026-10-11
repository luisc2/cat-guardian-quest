#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

namespace CatKeeper.Editor
{
    public static class HangarUIBuilder
    {
        // Paleta Visual Sci-Fi Cyberpunk
        private static readonly Color ColorBgDark       = new Color(0.04f, 0.06f, 0.10f, 0.95f);
        private static readonly Color ColorSurface      = new Color(0.08f, 0.12f, 0.20f, 0.90f);
        private static readonly Color ColorNeonCyan     = new Color(0.00f, 0.85f, 1.00f, 1.00f);
        private static readonly Color ColorAmberGold    = new Color(1.00f, 0.75f, 0.10f, 1.00f);
        private static readonly Color ColorEmeraldGreen = new Color(0.10f, 0.90f, 0.45f, 1.00f);
        private static readonly Color ColorTextMuted    = new Color(0.60f, 0.70f, 0.80f, 1.00f);

        [MenuItem("Tools/CatKeeper/Build Polished Hangar UI")]
        public static void BuildHangar()
        {
            // 1. Garante EventSystem
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var eventSystem = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
            }

            // 2. Canvas Principal
            GameObject canvasGo = new GameObject("Hangar_Canvas");
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create Hangar Canvas");

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<GraphicRaycaster>();

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); // Corrigido para Paisagem
            scaler.matchWidthOrHeight = 0.5f;

            // 3. Fundo Principal (Backdrop)
            GameObject bgGo = CreateUIElement("Background_Dim", canvasGo.transform);
            SetStretch(bgGo);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = ColorBgDark;

            // 4. Painel Central do Hangar
            GameObject panelGo = CreateUIElement("Hangar_Panel", bgGo.transform);
            RectTransform panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.05f, 0.05f);
            panelRect.anchorMax = new Vector2(0.95f, 0.95f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            Image panelImg = panelGo.AddComponent<Image>();
            panelImg.color = ColorSurface;

            // 5. Header Superior (Título + Saldo de Ressonância)
            GameObject headerGo = CreateUIElement("Header_Bar", panelGo.transform);
            RectTransform headerRect = headerGo.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 0.88f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.offsetMin = new Vector2(30, 0);
            headerRect.offsetMax = new Vector2(-30, -20);

            // Título
            GameObject titleGo = CreateTextElement("Title_Text", headerGo.transform, "HANGAR QUÂNTICO", 54, ColorNeonCyan, TextAlignmentOptions.Left);
            RectTransform titleRect = titleGo.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(0.6f, 1f);

            // Display de Dados de Ressonância (Cofre)
            GameObject resonanceGo = CreateUIElement("ResonanceVault_Badge", headerGo.transform);
            RectTransform resRect = resonanceGo.GetComponent<RectTransform>();
            resRect.anchorMin = new Vector2(0.6f, 0.1f);
            resRect.anchorMax = new Vector2(1f, 0.9f);
            Image resBadgeImg = resonanceGo.AddComponent<Image>();
            resBadgeImg.color = new Color(0.12f, 0.18f, 0.28f, 1f);

            GameObject resTextGo = CreateTextElement("Resonance_Value", resonanceGo.transform, "ORBS 1,450", 42, ColorAmberGold, TextAlignmentOptions.Center);
            SetStretch(resTextGo);

            // 6. Abas de Navegação (Arquétipos de Gato | Melhorias)
            GameObject tabsGo = CreateUIElement("Tabs_Row", panelGo.transform);
            RectTransform tabsRect = tabsGo.GetComponent<RectTransform>();
            tabsRect.anchorMin = new Vector2(0.05f, 0.80f);
            tabsRect.anchorMax = new Vector2(0.95f, 0.86f);
            tabsRect.offsetMin = Vector2.zero;
            tabsRect.offsetMax = Vector2.zero;

            CreateTabButton("Tab_Cats", tabsGo.transform, "ARQUÉTIPOS DE GATO", 0f, 0.48f, true);
            CreateTabButton("Tab_Upgrades", tabsGo.transform, "MELHORIAS DE TRAJE", 0.52f, 1f, false);

            // 7. Área de Conteúdo (Cards dos Gatos)
            GameObject contentArea = CreateUIElement("Cards_Container", panelGo.transform);
            RectTransform contentRect = contentArea.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0.05f, 0.12f);
            contentRect.anchorMax = new Vector2(0.75f, 0.78f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            VerticalLayoutGroup vLayout = contentArea.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 24;
            vLayout.childControlHeight = true;
            vLayout.childControlWidth = true;
            vLayout.childForceExpandHeight = false;

            // Criar 3 Cards Demonstrativos com Estilo Cyberpunk
            CreateCatCard(contentArea.transform, "TAURIEL-01", "Âncora Quântica. Pulso de choque em área a cada 5 abates.", "EQUIPADO", ColorEmeraldGreen, false);
            CreateCatCard(contentArea.transform, "BASTET-V", "Escudo Cinético. Absorve até 80 de dano antes da ejeção.", "EQUIPAR", ColorNeonCyan, true);
            CreateCatCard(contentArea.transform, "NIKOLA-X", "Bobina de Alta Tensão. Disparos eletrificados com chance de ricochete.", "DESBLOQUEAR (250 ORBS)", ColorAmberGold, true);

            // 8. Botão Inferior de Fechar / Voltar ao Jogo
            GameObject closeBtnGo = CreateUIElement("Btn_CloseHangar", panelGo.transform);
            RectTransform closeRect = closeBtnGo.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0.2f, 0.02f);
            closeRect.anchorMax = new Vector2(0.8f, 0.09f);
            closeRect.offsetMin = Vector2.zero;
            closeRect.offsetMax = Vector2.zero;

            Image closeImg = closeBtnGo.AddComponent<Image>();
            closeImg.color = new Color(0.2f, 0.25f, 0.35f, 1f);
            closeBtnGo.AddComponent<Button>();

            GameObject closeTxtGo = CreateTextElement("Txt_Close", closeBtnGo.transform, "VOLTAR AO MENU", 36, Color.white, TextAlignmentOptions.Center);
            SetStretch(closeTxtGo);

            Selection.activeGameObject = canvasGo;
            Debug.Log("<color=#00e5ff>[CatKeeper]</color> UI Polida do Hangar Quântico gerada com sucesso!");
        }

        private static void CreateCatCard(Transform parent, string catName, string desc, string btnText, Color btnColor, bool isInteractable)
        {
            GameObject cardGo = CreateUIElement("Card_" + catName, parent);
            LayoutElement le = cardGo.AddComponent<LayoutElement>();
            le.minHeight = 240;
            le.preferredHeight = 260;

            Image cardBg = cardGo.AddComponent<Image>();
            cardBg.color = new Color(0.10f, 0.15f, 0.25f, 0.95f);

            // Nome do Gato
            GameObject nameGo = CreateTextElement("Name", cardGo.transform, catName, 40, ColorNeonCyan, TextAlignmentOptions.TopLeft);
            RectTransform nameRect = nameGo.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0.04f, 0.65f);
            nameRect.anchorMax = new Vector2(0.65f, 0.92f);

            // Descrição
            GameObject descGo = CreateTextElement("Desc", cardGo.transform, desc, 26, ColorTextMuted, TextAlignmentOptions.TopLeft);
            RectTransform descRect = descGo.GetComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0.04f, 0.15f);
            descRect.anchorMax = new Vector2(0.65f, 0.60f);

            // Botão de Ação (Equipar/Desbloquear)
            GameObject btnGo = CreateUIElement("Action_Button", cardGo.transform);
            RectTransform btnRect = btnGo.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.68f, 0.25f);
            btnRect.anchorMax = new Vector2(0.96f, 0.75f);

            Image btnImg = btnGo.AddComponent<Image>();
            btnImg.color = btnColor;
            Button btn = btnGo.AddComponent<Button>();
            btn.interactable = isInteractable;

            GameObject btnTxtGo = CreateTextElement("Btn_Text", btnGo.transform, btnText, 28, Color.black, TextAlignmentOptions.Center);
            SetStretch(btnTxtGo);
            btnTxtGo.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
        }

        private static void CreateTabButton(string name, Transform parent, string label, float xMin, float xMax, bool isActive)
        {
            GameObject tabGo = CreateUIElement(name, parent);
            RectTransform rect = tabGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(xMin, 0f);
            rect.anchorMax = new Vector2(xMax, 1f);

            Image img = tabGo.AddComponent<Image>();
            img.color = isActive ? ColorNeonCyan : new Color(0.12f, 0.18f, 0.28f, 0.8f);

            GameObject textGo = CreateTextElement("Label", tabGo.transform, label, 30, isActive ? Color.black : ColorTextMuted, TextAlignmentOptions.Center);
            SetStretch(textGo);
            textGo.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
        }

        private static GameObject CreateUIElement(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreateTextElement(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            GameObject go = CreateUIElement(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14;
            tmp.fontSizeMax = size;
            return go;
        }

        private static void SetStretch(GameObject go)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
#endif
