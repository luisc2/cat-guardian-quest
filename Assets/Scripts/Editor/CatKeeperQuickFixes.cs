using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using CatKeeper;
using System.Reflection;

namespace CatKeeper.Editor
{
    public static class CatKeeperQuickFixes
    {
        // ── Master Fix ────────────────────────────────────────────────────────
        [MenuItem("Tools/CatKeeper/Quick Fixes/Apply ALL Fixes to Scene")]
        public static void ApplyAllFixes()
        {
            FixDropCatButton();
            FixPlayerInScene();
            FixJoystickFloating();
            FixButtonPressFeedback();
            SaveScene();
            Debug.Log("[QuickFixes] ✅ All fixes applied and scene saved.");
        }

        // ── 1: Drop Cat Button ─────────────────────────────────────────────────
        [MenuItem("Tools/CatKeeper/Quick Fixes/Fix Drop Cat Button")]
        public static void FixDropCatButton()
        {
            GameObject btnDropCatGo = GameObject.Find("BtnDropCat");
            if (btnDropCatGo == null) { Debug.LogWarning("[QuickFix] BtnDropCat not found in scene."); return; }

            Button oldBtn = btnDropCatGo.GetComponent<Button>();
            if (oldBtn != null) Object.DestroyImmediate(oldBtn);

            PointerHoldButton holdBtn = btnDropCatGo.GetComponent<PointerHoldButton>();
            if (holdBtn == null) holdBtn = btnDropCatGo.AddComponent<PointerHoldButton>();

            var mobileInput = Object.FindAnyObjectByType<MobileInputManager>();
            if (mobileInput != null)
            {
                UnityEventTools.RemovePersistentListener(holdBtn.onPointerDown, mobileInput.OnDropCatButtonPressed);
                UnityEventTools.AddPersistentListener(holdBtn.onPointerDown, mobileInput.OnDropCatButtonPressed);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[QuickFix] ✅ BtnDropCat → PointerHoldButton (instant touch).");
        }

        // ── 2: Player Grounding ────────────────────────────────────────────────
        [MenuItem("Tools/CatKeeper/Quick Fixes/Fix Player Height (Un-sink)")]
        public static void FixPlayerInScene()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) { Debug.LogWarning("[QuickFix] No GameObject tagged 'Player' found."); return; }

            // Fix visual child pivot (FBX origin is at hips; offset by +0.95m so feet stand on ground)
            foreach (Transform child in player.transform)
            {
                if (child.name.Contains("Visual") || child.name.Contains("Meshy") || child.name.Contains("Nomad"))
                    child.localPosition = new Vector3(0f, 0.95f, 0f);
                else if (child.name == "WeaponPivot")
                    child.localPosition = new Vector3(0.2f, 1.35f, 0.5f);
                else if (child.name == "FirePoint")
                    child.localPosition = new Vector3(0.2f, 1.45f, 0.8f);
                else if (child.name == "SuitWorklight")
                    child.localPosition = new Vector3(0f, 1.65f, 0.35f);
            }

            // Fix CharacterController center
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null)
            {
                // Height=2 humanoid: center at Y=1 means capsule base aligns with feet
                cc.center = new Vector3(0f, 1f, 0f);
                cc.height = 2f;
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[QuickFix] ✅ Player CharacterController center set to (0,1,0) and visual offset to (0, 0.95, 0). Player is now standing on ground.");
        }

        // ── 3: Joystick Floating ──────────────────────────────────────────────
        [MenuItem("Tools/CatKeeper/Quick Fixes/Enable Floating Joystick")]
        public static void FixJoystickFloating()
        {
            var joysticks = Object.FindObjectsByType<VirtualJoystick>(FindObjectsSortMode.None);
            int count = 0;

            foreach (var joy in joysticks)
            {
                var so = new SerializedObject(joy);
                var prop = so.FindProperty("isFloating");
                if (prop != null && !prop.boolValue)
                {
                    prop.boolValue = true;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(joy);
                    count++;
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[QuickFix] ✅ Floating enabled on {count} joystick(s). (Already-floating ones skipped.)");
        }

        // ── 4: Button Press Feedback ──────────────────────────────────────────
        [MenuItem("Tools/CatKeeper/Quick Fixes/Add Press Feedback to All Buttons")]
        public static void FixButtonPressFeedback()
        {
            // PointerHoldButton targets (FIRE, DROP CAT)
            var holdButtons = Object.FindObjectsByType<PointerHoldButton>(FindObjectsSortMode.None);
            foreach (var btn in holdButtons)
            {
                // Values are already baked into the new script defaults.
                // Just mark dirty so the Inspector refreshes.
                EditorUtility.SetDirty(btn);
            }

            // Standard Buttons (RELOAD, DASH, EMP) — add ColorBlock feedback
            var allButtons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            int count = 0;
            foreach (var btn in allButtons)
            {
                // Skip buttons inside the Shop panel (they have their own colors)
                if (IsInsideShop(btn.gameObject)) continue;

                ColorBlock cb = btn.colors;
                cb.pressedColor   = btn.image != null ? btn.image.color * 0.65f : new Color(0.3f, 0.3f, 0.3f, 1f);
                cb.highlightedColor = btn.image != null ? btn.image.color * 1.3f : Color.white;
                cb.fadeDuration   = 0.05f;
                btn.colors = cb;
                btn.transition = Selectable.Transition.ColorTint;
                EditorUtility.SetDirty(btn);
                count++;
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[QuickFix] ✅ Press feedback configured on {holdButtons.Length} hold buttons + {count} standard buttons.");
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        private static bool IsInsideShop(GameObject go)
        {
            Transform t = go.transform;
            while (t != null)
            {
                if (t.name.Contains("Shop")) return true;
                t = t.parent;
            }
            return false;
        }

        private static void SaveScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
