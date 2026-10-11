using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.EditorScripts
{
    public static class MatchEndUIBuilder
    {
        [MenuItem("Tools/CatKeeper/Build MatchEnd UI")]
        public static void BuildUI()
        {
            GameObject canvasObj = new GameObject("MatchEnd_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 99; // Fica sobre a HUD
            canvasObj.AddComponent<GraphicRaycaster>();

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); // Paisagem (corrigido para evitar bugs visuais)
            scaler.matchWidthOrHeight = 0.5f;

            CanvasGroup cg = canvasObj.AddComponent<CanvasGroup>();

            // Cores
            Color backdropColor = new Color(0.03f, 0.04f, 0.08f, 0.94f);
            Color alertRed = new Color(1f, 0.2f, 0.25f, 1f);
            Color neonCyan = new Color(0f, 0.95f, 1f, 1f);
            Color amberGold = new Color(1f, 0.78f, 0.2f, 1f);

            // Backdrop
            GameObject bg = new GameObject("Backdrop");
            bg.transform.SetParent(canvasObj.transform, false);
            RectTransform bgRect = bg.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = backdropColor;

            // Painel Central
            GameObject panel = new GameObject("ReportPanel");
            panel.transform.SetParent(canvasObj.transform, false);
            RectTransform pRect = panel.AddComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.5f, 0.5f);
            pRect.anchorMax = new Vector2(0.5f, 0.5f);
            pRect.sizeDelta = new Vector2(850, 1100);

            Image pImg = panel.AddComponent<Image>();
            pImg.color = new Color(0.06f, 0.08f, 0.14f, 1f);

            // Título: SINAL DA ÂNCORA PERDIDO
            GameObject titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(panel.transform, false);
            RectTransform tRect = titleObj.AddComponent<RectTransform>();
            tRect.anchorMin = new Vector2(0.5f, 1f);
            tRect.anchorMax = new Vector2(0.5f, 1f);
            tRect.pivot = new Vector2(0.5f, 1f);
            tRect.sizeDelta = new Vector2(800, 80);
            tRect.anchoredPosition = new Vector2(0, -60);
            TextMeshProUGUI tText = titleObj.AddComponent<TextMeshProUGUI>();
            tText.text = "SINAL DA ÂNCORA PERDIDO";
            tText.fontSize = 38;
            tText.fontStyle = FontStyles.Bold;
            tText.color = alertRed;
            tText.alignment = TextAlignmentOptions.Center;
            tText.enableAutoSizing = true;
            tText.fontSizeMin = 20;

            // Subtítulo
            GameObject subObj = new GameObject("SubText");
            subObj.transform.SetParent(panel.transform, false);
            RectTransform sRect = subObj.AddComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0.5f, 1f);
            sRect.anchorMax = new Vector2(0.5f, 1f);
            sRect.pivot = new Vector2(0.5f, 1f);
            sRect.sizeDelta = new Vector2(800, 40);
            sRect.anchoredPosition = new Vector2(0, -145);
            TextMeshProUGUI sText = subObj.AddComponent<TextMeshProUGUI>();
            sText.text = "RELATÓRIO DE TELEMETRIA QUÂNTICA";
            sText.fontSize = 20;
            sText.color = new Color(0.6f, 0.7f, 0.85f);
            sText.alignment = TextAlignmentOptions.Center;

            // Stats Container
            GameObject statsBox = new GameObject("StatsContainer");
            statsBox.transform.SetParent(panel.transform, false);
            RectTransform sbRect = statsBox.AddComponent<RectTransform>();
            sbRect.anchorMin = new Vector2(0.5f, 0.5f);
            sbRect.anchorMax = new Vector2(0.5f, 0.5f);
            sbRect.sizeDelta = new Vector2(720, 360);
            sbRect.anchoredPosition = new Vector2(0, 80);
            Image sbImg = statsBox.AddComponent<Image>();
            sbImg.color = new Color(0.03f, 0.05f, 0.1f, 1f);

            // Linha Ondas
            GameObject waveObj = CreateStatRow("WavesText", "ONDAS: 0", 80, statsBox, neonCyan);
            TextMeshProUGUI waveText = waveObj.GetComponent<TextMeshProUGUI>();

            // Badge Novo Recorde
            GameObject recObj = new GameObject("NewRecordBadge");
            recObj.transform.SetParent(statsBox.transform, false);
            RectTransform recRect = recObj.AddComponent<RectTransform>();
            recRect.sizeDelta = new Vector2(240, 35);
            recRect.anchoredPosition = new Vector2(200, 80);
            TextMeshProUGUI recText = recObj.AddComponent<TextMeshProUGUI>();
            recText.text = "★ NOVO RECORDE";
            recText.fontSize = 18;
            recText.fontStyle = FontStyles.Bold;
            recText.color = amberGold;

            // Linha Orbes
            GameObject orbObj = CreateStatRow("OrbsText", "ORBES COLETADOS: 0", 0, statsBox, Color.white);
            TextMeshProUGUI orbText = orbObj.GetComponent<TextMeshProUGUI>();

            // Linha Recompensa Ressonância
            GameObject resObj = CreateStatRow("ResonanceText", "+ 0 DADOS DE RESSONÂNCIA", -80, statsBox, amberGold);
            TextMeshProUGUI resText = resObj.GetComponent<TextMeshProUGUI>();
            resText.fontSize = 26;

            // Saldo Total no Cofre
            GameObject vaultObj = new GameObject("VaultText");
            vaultObj.transform.SetParent(panel.transform, false);
            RectTransform vRect = vaultObj.AddComponent<RectTransform>();
            vRect.sizeDelta = new Vector2(600, 40);
            vRect.anchoredPosition = new Vector2(0, -170);
            TextMeshProUGUI vText = vaultObj.AddComponent<TextMeshProUGUI>();
            vText.text = "COFRE: 0";
            vText.fontSize = 22;
            vText.color = neonCyan;
            vText.alignment = TextAlignmentOptions.Center;

            // Botão REINICIAR
            GameObject retryObj = CreateButton("RetryButton", "REINICIAR SIMULAÇÃO", new Vector2(0, -280), panel, neonCyan, Color.black);
            Button btnRetry = retryObj.GetComponent<Button>();

            // Botão HANGAR
            GameObject hangarObj = CreateButton("HangarButton", "VOLTAR AO HANGAR", new Vector2(0, -390), panel, new Color(0.12f, 0.16f, 0.25f), neonCyan);
            Button btnHangar = hangarObj.GetComponent<Button>();

            // Vincula ao Script
            MatchEndUI uiComp = canvasObj.AddComponent<MatchEndUI>();
            SerializedObject so = new SerializedObject(uiComp);
            so.FindProperty("canvasGroup").objectReferenceValue = cg;
            so.FindProperty("wavesSurvivedText").objectReferenceValue = waveText;
            so.FindProperty("orbsCollectedText").objectReferenceValue = orbText;
            so.FindProperty("newRecordBadge").objectReferenceValue = recText;
            so.FindProperty("resonanceGainedText").objectReferenceValue = resText;
            so.FindProperty("totalResonanceVaultText").objectReferenceValue = vText;
            so.FindProperty("retryButton").objectReferenceValue = btnRetry;
            so.FindProperty("hangarButton").objectReferenceValue = btnHangar;
            so.ApplyModifiedProperties();

            Undo.RegisterCreatedObjectUndo(canvasObj, "Build MatchEnd UI");
            Selection.activeGameObject = canvasObj;

            Debug.Log("[CatKeeper] MatchEnd_Canvas construído com sucesso e pronto para Game Over!");
        }

        private static GameObject CreateStatRow(string name, string text, float posY, GameObject parent, Color col)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent.transform, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(650, 45);
            rt.anchoredPosition = new Vector2(0, posY);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 24;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = col;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14;
            tmp.fontSizeMax = 24;
            return obj;
        }

        private static GameObject CreateButton(string name, string label, Vector2 pos, GameObject parent, Color bgCol, Color textCol)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent.transform, false);
            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(500, 80);
            rt.anchoredPosition = pos;

            Image img = btnObj.AddComponent<Image>();
            img.color = bgCol;

            Button btn = btnObj.AddComponent<Button>();

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 24;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = textCol;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14;
            tmp.fontSizeMax = 24;

            return btnObj;
        }
    }
}
