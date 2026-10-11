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
        /// </summary>
        public static int OptimizeRaycastsInHierarchy(GameObject root, bool logResults = true)
        {
            if (root == null) return 0;

            Graphic[] allGraphics = root.GetComponentsInChildren<Graphic>(true);
            int optimizedCount = 0;

            for (int i = 0; i < allGraphics.Length; i++)
            {
                Graphic g = allGraphics[i];
                if (g == null || !g.raycastTarget) continue;

                if (IsInteractive(g)) continue;

                // Non-interactive decorative element: disable raycastTarget
                g.raycastTarget = false;
                optimizedCount++;
            }

            if (logResults)
            {
                Debug.Log($"<color=#00F0FF>[CanvasRaycastOptimizer]</color> Otimizados {optimizedCount} elementos gráficos (raycastTarget desativado em elementos puramente visuais).");
            }

            return optimizedCount;
        }

        private static bool IsInteractive(Graphic g)
        {
            GameObject go = g.gameObject;

            // 1. Selectable components (Buttons, Sliders, Toggles, etc.)
            if (go.GetComponent<Selectable>() != null) return true;

            // 2. Custom Pointer event handlers
            if (go.GetComponent<IPointerClickHandler>() != null ||
                go.GetComponent<IPointerDownHandler>() != null ||
                go.GetComponent<IPointerUpHandler>() != null ||
                go.GetComponent<IDragHandler>() != null)
            {
                return true;
            }

            // 3. Parent check: check if direct parent is a button or slider that depends on child graphic
            if (go.transform.parent != null)
            {
                var parentSelectable = go.transform.parent.GetComponent<Selectable>();
                if (parentSelectable != null && parentSelectable.targetGraphic == g)
                {
                    return true;
                }
            }

            // 4. Name keywords reserved for interaction zones
            string nameLower = go.name.ToLowerInvariant();
            if (nameLower.Contains("joystick") ||
                nameLower.Contains("handle") ||
                nameLower.Contains("touchzone") ||
                nameLower.Contains("backdrop") ||
                nameLower.Contains("modal") ||
                nameLower.Contains("btn") ||
                nameLower.Contains("button"))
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
            int count = OptimizeRaycastsInHierarchy(gameObject, true);
            EditorUtility.SetDirty(gameObject);
            Debug.Log($"[CanvasRaycastOptimizer] Editor pass completed: {count} elements optimized.");
        }

        [MenuItem("CatKeeper/UI/Optimize Canvas Raycasts")]
        public static void OptimizeAllSceneCanvases()
        {
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            int total = 0;

            for (int i = 0; i < canvases.Length; i++)
            {
                Undo.RecordObject(canvases[i].gameObject, "Optimize Raycasts");
                total += OptimizeRaycastsInHierarchy(canvases[i].gameObject, false);
                EditorUtility.SetDirty(canvases[i].gameObject);
            }

            Debug.Log($"<color=#00F0FF>[CanvasRaycastOptimizer]</color> Total de {total} raycast targets desativados em {canvases.Length} Canvases da cena!");
        }
#endif
    }
}
