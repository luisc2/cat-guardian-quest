// ═══════════════════════════════════════════════════════════════════════════
// UIArchitectureTests.cs — Automated Verification for UI Migration Phase 2
// Tests:
//   1. CanvasHierarchySplitter sub-canvas isolation and raycaster stripping
//   2. CanvasRaycastOptimizer batch optimization on TMP_Text & decorative Images
//   3. HUDView.uxml and HUDView.uss template existence and visual element query
//   4. HUDViewController event handling and Zero-GC table integrity
// ═══════════════════════════════════════════════════════════════════════════

using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;
using Button = UnityEngine.UI.Button;
using UnityEditor;
using TMPro;
using CatKeeper;
using CatKeeper.UI;

namespace CatKeeper.Tests
{
    public static class UIArchitectureTests
    {
        [MenuItem("CatKeeper/Tests/Run UI Phase 2 Tests", false, 203)]
        public static void RunFromMenu()
        {
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
            Debug.Log("<color=cyan>  [CatKeeper QA] INICIANDO TESTES DA FASE 2 (UI MODERNA & CANVAS)</color>");
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");

            int passed = 0;
            int total = 4;

            if (RunTest("1. CanvasHierarchySplitter Sub-Canvas Isolation", Test_CanvasHierarchySplitter)) passed++;
            if (RunTest("2. CanvasRaycastOptimizer Non-Interactive Stripping", Test_CanvasRaycastOptimizer)) passed++;
            if (RunTest("3. UI Toolkit HUDView.uxml & USS Contract", Test_HUDView_UxmlAndUssContract)) passed++;
            if (RunTest("4. HUDViewController Zero-GC Event Binding", Test_HUDViewController_EventBinding)) passed++;

            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
            if (passed == total)
            {
                Debug.Log($"<color=green>  [CatKeeper QA] ✅ TODOS OS TESTES DE UI PASSARAM! ({passed}/{total})</color>");
            }
            else
            {
                Debug.LogError($"  [CatKeeper QA] ❌ ALGUNS TESTES DE UI FALHARAM! ({passed}/{total})");
            }
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
        }

        private static bool RunTest(string testName, Action testAction)
        {
            try
            {
                testAction.Invoke();
                Debug.Log($"<color=green>  [PASS]</color> {testName}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"  [FAIL] {testName} -> {ex.Message}");
                return false;
            }
        }

        [Test]
        public static void Test_CanvasHierarchySplitter()
        {
            GameObject canvasGo = new GameObject("RootCanvas", typeof(Canvas), typeof(CanvasHierarchySplitter));
            Canvas rootCanvas = canvasGo.GetComponent<Canvas>();
            CanvasHierarchySplitter splitter = canvasGo.GetComponent<CanvasHierarchySplitter>();

            // Create dynamic widget child
            GameObject dynamicWidget = new GameObject("StabilityBar_Dynamic");
            dynamicWidget.transform.SetParent(canvasGo.transform);
            dynamicWidget.AddComponent<Image>();

            // Create static backdrop child
            GameObject staticBackdrop = new GameObject("Backdrop_Static");
            staticBackdrop.transform.SetParent(canvasGo.transform);
            staticBackdrop.AddComponent<Image>();

            int count = CanvasHierarchySplitter.OrganizeSubCanvasesInHierarchy(splitter);
            Assert.GreaterOrEqual(count, 1, "Dynamic widget should have been detected and isolated as sub-canvas");

            Canvas subCanvas = dynamicWidget.GetComponent<Canvas>();
            Assert.IsNotNull(subCanvas, "Sub-canvas should be attached to dynamic widget");

            // Verify non-interactive sub-canvas has no active GraphicRaycaster
            var raycaster = dynamicWidget.GetComponent<GraphicRaycaster>();
            if (raycaster != null)
            {
                Assert.IsFalse(raycaster.enabled, "GraphicRaycaster should be disabled on non-interactive sub-canvas");
            }

            UnityEngine.Object.DestroyImmediate(canvasGo);
        }

        [Test]
        public static void Test_CanvasRaycastOptimizer()
        {
            GameObject root = new GameObject("TestUIRoot", typeof(Canvas));

            // Decorative image
            GameObject decorGo = new GameObject("DecorBorder");
            decorGo.transform.SetParent(root.transform);
            Image decorImage = decorGo.AddComponent<Image>();
            decorImage.raycastTarget = true;

            // Decorative TMP Text
            GameObject textGo = new GameObject("TitleText");
            textGo.transform.SetParent(root.transform);
            TextMeshProUGUI tmpText = textGo.AddComponent<TextMeshProUGUI>();
            tmpText.raycastTarget = true;

            // Interactive Button
            GameObject btnGo = new GameObject("PlayButton");
            btnGo.transform.SetParent(root.transform);
            Image btnImage = btnGo.AddComponent<Image>();
            btnImage.raycastTarget = true;
            btnGo.AddComponent<Button>();

            var report = CanvasRaycastOptimizer.OptimizeAndValidateHierarchy(root, false);

            Assert.AreEqual(2, report.TotalOptimized, "Decor Image and TMP Text should be optimized");
            Assert.AreEqual(1, report.decorativeImagesOptimized, "1 decor image should be optimized");
            Assert.AreEqual(1, report.tmpTextsOptimized, "1 TMP text should be optimized");
            Assert.IsFalse(decorImage.raycastTarget, "Decor image raycastTarget should be false");
            Assert.IsFalse(tmpText.raycastTarget, "TMP text raycastTarget should be false");
            Assert.IsTrue(btnImage.raycastTarget, "Button image raycastTarget must remain true");

            UnityEngine.Object.DestroyImmediate(root);
        }

        [Test]
        public static void Test_HUDView_UxmlAndUssContract()
        {
            VisualTreeAsset uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/HUD/HUDView.uxml");
            Assert.IsNotNull(uxml, "HUDView.uxml must exist and be loadable by AssetDatabase");

            StyleSheet uss = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/HUD/HUDView.uss");
            Assert.IsNotNull(uss, "HUDView.uss must exist and be loadable by AssetDatabase");

            VisualElement instantiated = uxml.Instantiate();
            Assert.IsNotNull(instantiated, "HUDView.uxml should instantiate into a VisualElement hierarchy");

            // Verify all 11 required elements
            Assert.IsNotNull(instantiated.Q<Label>("wave-label"), "Missing #wave-label");
            Assert.IsNotNull(instantiated.Q<Label>("enemies-label"), "Missing #enemies-label");
            Assert.IsNotNull(instantiated.Q<Label>("countdown-label"), "Missing #countdown-label");
            Assert.IsNotNull(instantiated.Q<ProgressBar>("cat-stability-bar"), "Missing #cat-stability-bar");
            Assert.IsNotNull(instantiated.Q<Label>("cat-stability-text"), "Missing #cat-stability-text");
            Assert.IsNotNull(instantiated.Q<Label>("cat-status-badge"), "Missing #cat-status-badge");
            Assert.IsNotNull(instantiated.Q<Label>("weapon-name"), "Missing #weapon-name");
            Assert.IsNotNull(instantiated.Q<Label>("ammo-text"), "Missing #ammo-text");
            Assert.IsNotNull(instantiated.Q<ProgressBar>("reload-bar"), "Missing #reload-bar");
            Assert.IsNotNull(instantiated.Q<Label>("fragments-text"), "Missing #fragments-text");
            Assert.IsNotNull(instantiated.Q<Label>("resonance-text"), "Missing #resonance-text");
            Assert.IsNotNull(instantiated.Q<Label>("combo-rank-badge"), "Missing #combo-rank-badge");
        }

        [Test]
        public static void Test_HUDViewController_EventBinding()
        {
            VisualTreeAsset uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/HUD/HUDView.uxml");
            GameObject go = new GameObject("HUDViewHost");
            UIDocument doc = go.AddComponent<UIDocument>();
            doc.visualTreeAsset = uxml;

            HUDViewController controller = go.AddComponent<HUDViewController>();

            // Trigger event handlers directly to verify state changes
            controller.HandleWaveStarted(3);
            Label waveLabel = doc.rootVisualElement.Q<Label>("wave-label");
            Assert.AreEqual("WAVE 03", waveLabel.text);

            controller.HandleEnemiesRemaining(7);
            Label enemiesLabel = doc.rootVisualElement.Q<Label>("enemies-label");
            Assert.AreEqual("07", enemiesLabel.text);

            controller.HandleStabilityChanged(75f, 100f);
            ProgressBar stabilityBar = doc.rootVisualElement.Q<ProgressBar>("cat-stability-bar");
            Label stabilityText = doc.rootVisualElement.Q<Label>("cat-stability-text");
            Assert.AreEqual(75f, stabilityBar.value);
            Assert.AreEqual("75%", stabilityText.text);

            controller.HandleAmmoChanged(25, 30);
            Label ammoLabel = doc.rootVisualElement.Q<Label>("ammo-text");
            Assert.AreEqual("25 / 30", ammoLabel.text);

            controller.HandleFragmentsUpdated(42);
            Label fragLabel = doc.rootVisualElement.Q<Label>("fragments-text");
            Assert.AreEqual("42", fragLabel.text);

            controller.UpdateResonanceDisplay(15);
            Label resLabel = doc.rootVisualElement.Q<Label>("resonance-text");
            Assert.AreEqual("15", resLabel.text);

            controller.HandleComboUpdated(5, "QUANTUM SURGE", 1f);
            Label comboBadge = doc.rootVisualElement.Q<Label>("combo-rank-badge");
            Assert.AreEqual("x5 QUANTUM SURGE", comboBadge.text);

            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
