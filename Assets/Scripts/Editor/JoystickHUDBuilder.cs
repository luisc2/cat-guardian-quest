using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using CatKeeper.UI;

namespace CatKeeper.Editor
{
    public static class JoystickHUDBuilder
    {
        [MenuItem("Tools/CatKeeper/Build Cyberpunk Joysticks", false, 110)]
        public static void BuildCyberpunkJoysticksMenu()
        {
            BuildCyberpunkJoysticks(showDialog: true);
        }

        public static void BuildCyberpunkJoysticks(bool showDialog = true)
        {
            // 1. Locate Canvas (Targeting InGame_HUD_Canvas or GameplayCanvas)
            GameObject targetCanvasGo = GameObject.Find("InGame_HUD_Canvas") ?? GameObject.Find("GameplayCanvas");
            if (targetCanvasGo == null)
            {
                Canvas anyCanvas = Object.FindFirstObjectByType<Canvas>();
                if (anyCanvas != null) targetCanvasGo = anyCanvas.gameObject;
            }

            if (targetCanvasGo == null)
            {
                if (showDialog) EditorUtility.DisplayDialog("Erro", "Nenhum Canvas ativo encontrado na cena para criar os Joysticks.", "OK");
                return;
            }

            // 2. Confirmation Dialog to clean legacy square joysticks
            if (showDialog)
            {
                bool confirmed = EditorUtility.DisplayDialog(
                    "Substituir Joysticks por Versão Cyberpunk Neon",
                    "Deseja remover os joysticks quadrados legados e gerar os novos joysticks circulares neon com origem flutuante e safe area?",
                    "Sim, Substituir",
                    "Cancelar"
                );

                if (!confirmed)
                {
                    Debug.Log("[JoystickHUDBuilder] Operação cancelada pelo usuário.");
                    return;
                }
            }

            Undo.SetCurrentGroupName("Build Cyberpunk Joysticks");
            int undoGroup = Undo.GetCurrentGroup();

            // 3. Find and remove legacy square joysticks across canvases
            RemoveLegacyJoysticks();

            // 4. Setup SafeArea Container under targetCanvas
            Transform parentLayer = targetCanvasGo.transform.Find("MobileControlsPanel");
            if (parentLayer == null) parentLayer = targetCanvasGo.transform.Find("SafeAreaContainer");
            if (parentLayer == null) parentLayer = targetCanvasGo.transform;

            GameObject safeAreaGo = targetCanvasGo.transform.Find("JoystickSafeArea")?.gameObject;
            if (safeAreaGo == null)
            {
                safeAreaGo = new GameObject("JoystickSafeArea", typeof(RectTransform), typeof(SafeAreaFitter));
                Undo.RegisterCreatedObjectUndo(safeAreaGo, "Create JoystickSafeArea");
                safeAreaGo.transform.SetParent(parentLayer, false);
                safeAreaGo.transform.SetAsFirstSibling(); // Render beneath buttons so action buttons stay clickable!
            }

            RectTransform safeRt = safeAreaGo.GetComponent<RectTransform>();
            safeRt.anchorMin = Vector2.zero;
            safeRt.anchorMax = Vector2.one;
            safeRt.offsetMin = Vector2.zero;
            safeRt.offsetMax = Vector2.zero;

            // 5. Create Left Capture Zone: Move_JoystickZone (Cyan)
            VirtualJoystick moveJoystick = CreateJoystickZone(
                "Move_JoystickZone",
                safeAreaGo.transform,
                new Vector2(0f, 0f),
                new Vector2(0.5f, 1f),
                VirtualJoystick.JoystickVisualTheme.MovementCyan
            );

            // 6. Create Right Capture Zone: Aim_JoystickZone (Magenta)
            VirtualJoystick aimJoystick = CreateJoystickZone(
                "Aim_JoystickZone",
                safeAreaGo.transform,
                new Vector2(0.5f, 0f),
                new Vector2(1f, 1f),
                VirtualJoystick.JoystickVisualTheme.CombatMagenta
            );

            // 7. Wire to MobileInputManager on GameManager
            MobileInputManager inputMgr = Object.FindFirstObjectByType<MobileInputManager>();
            if (inputMgr != null)
            {
                SerializedObject soInput = new SerializedObject(inputMgr);
                var propMove = soInput.FindProperty("moveJoystick");
                var propAim = soInput.FindProperty("aimJoystick");

                if (propMove != null) propMove.objectReferenceValue = moveJoystick;
                if (propAim != null) propAim.objectReferenceValue = aimJoystick;

                soInput.ApplyModifiedProperties();
                EditorUtility.SetDirty(inputMgr);
                Debug.Log("<color=cyan>[JoystickHUDBuilder]</color> MobileInputManager conectado com sucesso ao Move (Ciano) e Aim (Magenta)!");
            }
            else
            {
                Debug.LogWarning("[JoystickHUDBuilder] MobileInputManager não encontrado para conexão automática.");
            }

            Undo.CollapseUndoOperations(undoGroup);

            // 8. Save the Scene
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);

            Debug.Log("<color=green>[JoystickHUDBuilder] ✅ Joysticks Cyberpunk Neon construídos e cena salva com sucesso!</color>");
        }

        private static void RemoveLegacyJoysticks()
        {
            var oldJoysticks = Object.FindObjectsByType<VirtualJoystick>(FindObjectsSortMode.None);
            foreach (var joy in oldJoysticks)
            {
                if (joy.gameObject.name.Contains("Move_JoystickZone") || joy.gameObject.name.Contains("Aim_JoystickZone"))
                    continue;

                Undo.DestroyObjectImmediate(joy.gameObject);
                Debug.Log($"[JoystickHUDBuilder] Removido joystick antigo: {joy.gameObject.name}");
            }

            // Remove legacy objects by name if they remain without script
            string[] legacyNames = { "MoveJoystick", "AimJoystick", "Move_Joystick", "Aim_Joystick" };
            foreach (var name in legacyNames)
            {
                GameObject legacyGo = GameObject.Find(name);
                if (legacyGo != null)
                {
                    Undo.DestroyObjectImmediate(legacyGo);
                    Debug.Log($"[JoystickHUDBuilder] Removido GameObject legado: {name}");
                }
            }
        }

        private static VirtualJoystick CreateJoystickZone(
            string zoneName,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            VirtualJoystick.JoystickVisualTheme theme)
        {
            GameObject existing = parent.Find(zoneName)?.gameObject;
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }

            GameObject zoneGo = new GameObject(zoneName, typeof(RectTransform), typeof(VirtualJoystick));
            Undo.RegisterCreatedObjectUndo(zoneGo, $"Create {zoneName}");
            zoneGo.transform.SetParent(parent, false);

            RectTransform zoneRt = zoneGo.GetComponent<RectTransform>();
            zoneRt.anchorMin = anchorMin;
            zoneRt.anchorMax = anchorMax;
            zoneRt.offsetMin = Vector2.zero;
            zoneRt.offsetMax = Vector2.zero;

            VirtualJoystick vj = zoneGo.GetComponent<VirtualJoystick>();
            SerializedObject so = new SerializedObject(vj);
            so.FindProperty("visualTheme").enumValueIndex = (int)theme;
            so.FindProperty("radius").floatValue = 140f;
            so.FindProperty("deadZoneNormalized").floatValue = 0.08f;
            so.FindProperty("springSpeed").floatValue = 24f;
            so.FindProperty("fadeDuration").floatValue = 0.15f;
            so.ApplyModifiedProperties();

            return vj;
        }
    }
}
