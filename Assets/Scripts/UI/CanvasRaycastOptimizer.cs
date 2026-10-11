// ═══════════════════════════════════════════════════════════════════════════
// CanvasRaycastOptimizer.cs — Mobile UI Touch Performance Booster
// Follows the canvas-performance skill (UGUI raycast target optimization):
// Disables raycastTarget on decorative, non-interactive images and labels
// preventing redundant GraphicRaycaster ray traversal on mobile touch events.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CatKeeper.UI
{
    [DisallowMultipleComponent]
    public class CanvasRaycastOptimizer : MonoBehaviour
    {
        [Serializable]
        public struct OptimizationReport
        {
            public int totalGraphics;
            public int interactiveRetained;
            public int tmpTextsOptimized;
            public int decorativeImagesOptimized;
            public int otherGraphicsOptimized;
            public int TotalOptimized => tmpTextsOptimized + decorativeImagesOptimized + otherGraphicsOptimized;

            public override string ToString()
            {
                return $"Total: {totalGraphics} | Interactive Retained: {interactiveRetained} | TMP_Text Disabled: {tmpTextsOptimized} | Decorative Images Disabled: {decorativeImagesOptimized} | Total Disabled: {TotalOptimized}";
            }
        }

        [Header("Optimization Settings")]
        [Tooltip("Run automatically when scene loads")]
        [SerializeField] private bool _optimizeOnAwake = true;
        [Tooltip("Log optimization metrics to console")]
        [SerializeField] private bool _verboseLogs = false;

        private void Awake()
        {
            if (_optimizeOnAwake)
            {
                OptimizeRaycastsInHierarchy(gameObject, _verboseLogs);
            }
        }

        /// <summary>
        /// Scans the target hierarchy and disables raycastTarget on purely visual elements.
        /// Returns total count of graphics optimized.
        /// </summary>
        public static int OptimizeRaycastsInHierarchy(GameObject root, bool logResults = true)
        {
            var report = OptimizeAndValidateHierarchy(root, logResults);
            return report.TotalOptimized;
        }

        /// <summary>
        /// Comprehensive validation and optimization routine:
        /// Specifically identifies non-interactive TMP_Text and decorative Image components,
        /// disables raycastTarget, and produces an OptimizationReport.
        /// </summary>
        public static OptimizationReport OptimizeAndValidateHierarchy(GameObject root, bool logResults = true)
        {
            var report = new OptimizationReport();
            if (root == null) return report;

            Graphic[] allGraphics = root.GetComponentsInChildren<Graphic>(true);
            report.totalGraphics = allGraphics.Length;

            for (int i = 0; i < allGraphics.Length; i++)
            {
                Graphic g = allGraphics[i];
                if (g == null) continue;

                if (!g.raycastTarget)
                {
                    // Already optimized / disabled
                    continue;
                }

                if (IsInteractive(g))
                {
                    report.interactiveRetained++;
                    continue;
                }

                // Non-interactive decorative element: disable raycastTarget
                g.raycastTarget = false;

                if (g is TMP_Text)
                {
                    report.tmpTextsOptimized++;
                }
                else if (g is Image || g is RawImage)
                {
                    report.decorativeImagesOptimized++;
                }
                else
                {
                    report.otherGraphicsOptimized++;
                }
            }

            if (logResults)
            {
                Debug.Log($"<color=#00F0FF>[CanvasRaycastOptimizer]</color> Otimização concluída em '{root.name}': {report}");
            }

            return report;
        }

        /// <summary>
        /// Evaluates whether a Graphic actually needs to intercept user touch/mouse pointer events.
        /// Non-interactive labels (TMP_Text) and decorative backdrops/icons return false.
        /// </summary>
        public static bool IsInteractive(Graphic g)
        {
            if (g == null) return false;
            GameObject go = g.gameObject;

            // 1. Direct Selectable check (Button, Toggle, Slider, Scrollbar, Dropdown, InputField)
            if (go.GetComponent<Selectable>() != null) return true;

            // 2. Direct Pointer event interfaces (IPointerClickHandler, IDragHandler, etc.)
            if (go.GetComponent<IPointerClickHandler>() != null ||
                go.GetComponent<IPointerDownHandler>() != null ||
                go.GetComponent<IPointerUpHandler>() != null ||
                go.GetComponent<IDragHandler>() != null ||
                go.GetComponent<IScrollHandler>() != null)
            {
                return true;
            }

            // 3. SPECIAL RULE FOR TMP_TEXT:
            // Text inside buttons or panels should NEVER intercept raycasts unless it specifically
            // has an interactive handler on its own GameObject. Raycasts should pass to the button background.
            if (g is TMP_Text)
            {
                return false;
            }

            // 4. Parent Selectable check: if parent is a Selectable and this graphic is its targetGraphic, retain it
            if (go.transform.parent != null)
            {
                var parentSelectable = go.transform.parent.GetComponent<Selectable>();
                if (parentSelectable != null && parentSelectable.targetGraphic == g)
                {
                    return true;
                }
            }

            // 5. Explicit interaction zones (joysticks, touch zones, modal blockers)
            string nameLower = go.name.ToLowerInvariant();
            if (nameLower.Contains("joystick") ||
                nameLower.Contains("handle") ||
                nameLower.Contains("touchzone") ||
                nameLower.Contains("touch_area") ||
                nameLower.Contains("clickblocker") ||
                nameLower.Contains("modal_backdrop") ||
                (nameLower.Contains("btn") && !nameLower.Contains("text") && !nameLower.Contains("label") && !nameLower.Contains("icon")) ||
                (nameLower.Contains("button") && !nameLower.Contains("text") && !nameLower.Contains("label") && !nameLower.Contains("icon")))
            {
                return true;
            }

            return false;
        }

#if UNITY_EDITOR
        [ContextMenu("Optimize Raycasts Now")]
        public void OptimizeNow()
        {
            Undo.RecordObject(this, "Optimize Raycasts");
            var report = OptimizeAndValidateHierarchy(gameObject, true);
            EditorUtility.SetDirty(gameObject);
            Debug.Log($"[CanvasRaycastOptimizer] Editor pass completed: {report.TotalOptimized} elements optimized.");
        }

        [MenuItem("CatKeeper/UI/Optimize All Raycast Targets")]
        [MenuItem("CatKeeper/UI/Optimize Canvas Raycasts")]
        public static void OptimizeAllSceneCanvases()
        {
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            int totalDisabled = 0;
            int totalTmpDisabled = 0;
            int totalImagesDisabled = 0;

            for (int i = 0; i < canvases.Length; i++)
            {
                Undo.RegisterFullObjectHierarchyUndo(canvases[i].gameObject, "Optimize Raycasts");
                var report = OptimizeAndValidateHierarchy(canvases[i].gameObject, false);
                totalDisabled += report.TotalOptimized;
                totalTmpDisabled += report.tmpTextsOptimized;
                totalImagesDisabled += report.decorativeImagesOptimized;
                EditorUtility.SetDirty(canvases[i].gameObject);
            }

            Debug.Log($"<color=#00F0FF>[CanvasRaycastOptimizer]</color> Otimização em Lote Concluída! " +
                      $"Total de {totalDisabled} raycast targets desativados em {canvases.Length} Canvases " +
                      $"(TMP_Texts: {totalTmpDisabled}, Imagens Decorativas: {totalImagesDisabled}).");
        }
#endif
    }
}
