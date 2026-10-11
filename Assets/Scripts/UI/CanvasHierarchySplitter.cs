// ═══════════════════════════════════════════════════════════════════════════
// CanvasHierarchySplitter.cs — Sub-Canvas Isolation & Dirty Rebuild Preventer
// Follows the canvas-performance skill:
// Isolates static elements (Canvas_Static) from frequently changing dynamic elements
// (Canvas_Dynamic) by placing sub-canvases in the hierarchy. This prevents
// constant mesh rebuilds and dirty canvas invalidations on the entire UI tree.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace CatKeeper.UI
{
    /// <summary>
    /// CanvasHierarchySplitter manages sub-canvas isolation to eliminate dirty canvas rebuild cascades.
    /// In UGUI, modifying any element in a canvas invalidates all geometry in that canvas.
    /// By separating into Canvas_Static and Canvas_Dynamic (or attaching isolated sub-canvases to dynamic widgets),
    /// dynamic redraws (health bars, ammo counters, damage numbers) do NOT force static meshes (borders, backgrounds) to redraw.
    /// </summary>
    [DisallowMultipleComponent]
    public class CanvasHierarchySplitter : MonoBehaviour
    {
        [Header("Sub-Canvas Group References")]
        [Tooltip("Sub-canvas containing static visual elements (backdrops, frames, vignettes).")]
        [SerializeField] private Canvas staticSubCanvas;

        [Tooltip("Sub-canvas containing dynamic elements updated via tick or frequent events.")]
        [SerializeField] private Canvas dynamicSubCanvas;

        [Header("Isolated Dynamic Sub-Canvases")]
        [Tooltip("Sub-canvases attached directly to dynamic widgets (ammo counters, stability bars, floating text).")]
        [SerializeField] private List<Canvas> isolatedDynamicCanvases = new List<Canvas>();

        [Header("Runtime Settings")]
        [Tooltip("Automatically ensures sub-canvas isolation and cleans unnecessary raycasters on Awake.")]
        [SerializeField] private bool autoConfigureOnAwake = true;

        public Canvas StaticCanvas => staticSubCanvas;
        public Canvas DynamicCanvas => dynamicSubCanvas;
        public IReadOnlyList<Canvas> IsolatedDynamicCanvases => isolatedDynamicCanvases;

        private void Awake()
        {
            if (autoConfigureOnAwake)
            {
                OptimizeSubCanvases();
            }
        }

        /// <summary>
        /// Validates that isolated sub-canvases are properly configured and disables
        /// redundant GraphicRaycasters on non-interactive sub-canvases to save mobile touch traversal.
        /// </summary>
        public void OptimizeSubCanvases()
        {
            if (staticSubCanvas != null)
            {
                ConfigureSubCanvas(staticSubCanvas);
            }

            if (dynamicSubCanvas != null)
            {
                ConfigureSubCanvas(dynamicSubCanvas);
            }

            for (int i = isolatedDynamicCanvases.Count - 1; i >= 0; i--)
            {
                Canvas sub = isolatedDynamicCanvases[i];
                if (sub == null)
                {
                    isolatedDynamicCanvases.RemoveAt(i);
                    continue;
                }
                ConfigureSubCanvas(sub);
            }
        }

        /// <summary>
        /// Configures an isolated sub-canvas. Disables GraphicRaycaster if no interactive components are found.
        /// </summary>
        public static void ConfigureSubCanvas(Canvas subCanvas)
        {
            if (subCanvas == null) return;

            // Check if there are any interactive components in this sub-tree
            bool hasInteractive = false;
            var selectables = subCanvas.GetComponentsInChildren<Selectable>(true);
            if (selectables != null && selectables.Length > 0)
            {
                hasInteractive = true;
            }

            var raycaster = subCanvas.GetComponent<GraphicRaycaster>();
            if (!hasInteractive && raycaster != null)
            {
                // Purely visual sub-canvas (e.g., ammo text, stability bar, floating numbers).
                // Disabling raycaster saves CPU overhead during input events.
                raycaster.enabled = false;
            }
        }

        /// <summary>
        /// Attaches an isolated Sub-Canvas to a dynamic GameObject transform.
        /// </summary>
        public static Canvas AttachSubCanvasTo(GameObject target, bool overrideSorting = false, int sortingOrder = 0)
        {
            if (target == null) return null;

            Canvas subCanvas = target.GetComponent<Canvas>();
            if (subCanvas == null)
            {
                subCanvas = target.AddComponent<Canvas>();
            }

            subCanvas.overrideSorting = overrideSorting;
            if (overrideSorting)
            {
                subCanvas.sortingOrder = sortingOrder;
            }

            // Ensure no unwanted GraphicRaycaster unless needed
            ConfigureSubCanvas(subCanvas);
            return subCanvas;
        }

#if UNITY_EDITOR
        [ContextMenu("Organize Split Canvases Now")]
        public void OrganizeNow()
        {
            Undo.RegisterFullObjectHierarchyUndo(gameObject, "Organize Split Canvases");
            int count = OrganizeSubCanvasesInHierarchy(this);
            EditorUtility.SetDirty(gameObject);
            Debug.Log($"<color=#00F0FF>[CanvasHierarchySplitter]</color> Organized hierarchy on '{name}': {count} dynamic elements isolated.");
        }

        /// <summary>
        /// Editor tool: scans all scene root canvases, organizes static vs dynamic elements,
        /// and attaches sub-canvases to dynamic widgets to eliminate dirty canvas rebuilds.
        /// </summary>
        [MenuItem("CatKeeper/UI/Organize Split Canvases")]
        public static void OrganizeSplitCanvasesInActiveScene()
        {
            Canvas[] allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            int rootCount = 0;
            int isolatedTotal = 0;

            for (int i = 0; i < allCanvases.Length; i++)
            {
                Canvas canvas = allCanvases[i];
                if (canvas == null || !canvas.isRootCanvas) continue;

                rootCount++;
                Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject, "Organize Split Canvases");

                var splitter = canvas.GetComponent<CanvasHierarchySplitter>();
                if (splitter == null)
                {
                    splitter = Undo.AddComponent<CanvasHierarchySplitter>(canvas.gameObject);
                }

                int isolated = OrganizeSubCanvasesInHierarchy(splitter);
                isolatedTotal += isolated;
                EditorUtility.SetDirty(canvas.gameObject);
            }

            Debug.Log($"<color=#00F0FF>[CanvasHierarchySplitter]</color> Organizados {rootCount} Root Canvases na cena. Total de {isolatedTotal} sub-canvases dinâmicos isolados com sucesso!");
        }

        private static readonly string[] DynamicKeywords = new string[]
        {
            "ammo", "stability", "health", "shield", "timer", "countdown",
            "wave", "combo", "damage", "floating", "wallet", "fragments",
            "fury", "reload", "hudwidget", "oscilloscope", "dynamic", "counter",
            "streak", "pulse", "progress"
        };

        private static readonly string[] StaticKeywords = new string[]
        {
            "static", "background", "backdrop", "vignette", "frame", "border",
            "panel_bg", "decor", "scanline", "overlay_static"
        };

        public static int OrganizeSubCanvasesInHierarchy(CanvasHierarchySplitter splitter)
        {
            if (splitter == null) return 0;
            Transform root = splitter.transform;
            int isolatedCount = 0;

            // 1. Identify or link existing Canvas_Static and Canvas_Dynamic child containers
            Transform staticChild = root.Find("Canvas_Static");
            if (staticChild != null)
            {
                var c = staticChild.GetComponent<Canvas>();
                if (c == null) c = staticChild.gameObject.AddComponent<Canvas>();
                splitter.staticSubCanvas = c;
            }

            Transform dynamicChild = root.Find("Canvas_Dynamic");
            if (dynamicChild != null)
            {
                var c = dynamicChild.GetComponent<Canvas>();
                if (c == null) c = dynamicChild.gameObject.AddComponent<Canvas>();
                splitter.dynamicSubCanvas = c;
            }

            // 2. Scan children for dynamic candidates and isolate them as sub-canvases
            Transform[] allDescendants = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allDescendants.Length; i++)
            {
                Transform t = allDescendants[i];
                if (t == root || t == staticChild || t == dynamicChild) continue;

                // Don't nest sub-canvases too deeply if an ancestor already is an isolated sub-canvas
                if (HasAncestorSubCanvas(t, root)) continue;

                string nameLower = t.name.ToLowerInvariant();
                bool isDynamic = false;

                for (int k = 0; k < DynamicKeywords.Length; k++)
                {
                    if (nameLower.Contains(DynamicKeywords[k]))
                    {
                        isDynamic = true;
                        break;
                    }
                }

                // Components indicating high dynamic redraw frequency
                if (!isDynamic)
                {
                    if (t.GetComponent<Slider>() != null ||
                        t.GetComponent<InRunWalletHUD>() != null ||
                        t.GetComponent<CatHUDWidget>() != null ||
                        t.GetComponent<ComboTracker>() != null)
                    {
                        isDynamic = true;
                    }
                }

                if (isDynamic)
                {
                    // Attach sub-canvas to isolate its dirty batch rebuilds
                    Canvas sub = AttachSubCanvasTo(t.gameObject);
                    if (sub != null && !splitter.isolatedDynamicCanvases.Contains(sub))
                    {
                        splitter.isolatedDynamicCanvases.Add(sub);
                        isolatedCount++;
                    }
                }
            }

            splitter.OptimizeSubCanvases();
            return isolatedCount;
        }

        private static bool HasAncestorSubCanvas(Transform t, Transform root)
        {
            Transform curr = t.parent;
            while (curr != null && curr != root)
            {
                if (curr.GetComponent<Canvas>() != null) return true;
                curr = curr.parent;
            }
            return false;
        }
#endif
    }
}
