using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.EditorScripts
{
    public static class FixUIScript
    {
        [MenuItem("Tools/CatKeeper/Fix UI Scaling")]
        public static void Fix()
        {
            // 1. Fix Canvas Scalers to Landscape 1920x1080
            var scalers = Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None);
            foreach (var scaler in scalers)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080); // Change to Landscape
                scaler.matchWidthOrHeight = 0.5f;
                EditorUtility.SetDirty(scaler);
            }

            // 2. Fix TMP wrapping and overlapping
            var tmps = Object.FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None);
            foreach (var tmp in tmps)
            {
                tmp.textWrappingMode = TextWrappingModes.NoWrap; // Prevent "UPG RADE" weird wrapping
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 14;
                tmp.fontSizeMax = tmp.fontSize; // Keep current size as max
                
                // Centralize alignments better for scaling
                if (tmp.alignment == TextAlignmentOptions.TopLeft)
                    tmp.alignment = TextAlignmentOptions.Left;

                EditorUtility.SetDirty(tmp);
            }

            // 3. Fix Layouts (Ensure no overlapping Canvases if possible)
            var hangar = GameObject.Find("Hangar_Canvas");
            var inGame = GameObject.Find("InGameHUD_Canvas");
            var menu = GameObject.Find("MainMenu_Canvas");

            if (hangar != null) hangar.SetActive(true);
            if (inGame != null) inGame.SetActive(false);
            if (menu != null) menu.SetActive(false);

            Debug.Log("[CatKeeper] UI Fixed: Landscape Mode, NoWrap, AutoSize!");
        }
    }
}
