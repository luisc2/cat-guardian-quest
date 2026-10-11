using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using CatKeeper.UI;

namespace CatKeeper.EditorScripts
{
    public static class CatKeeperControlsPolisher
    {
        [InitializeOnLoadMethod]
        private static void Init()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    PolishControlsAndDesign();
                }
            };
        }

        [MenuItem("Tools/CatKeeper/Polish Controls and Tactical Design")]
        public static void PolishControlsAndDesign()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Polish Controls and Tactical Design");

            Debug.Log("[CatKeeperControlsPolisher] Starting controls & tactical design overhaul...");

            // 1. Setup TacticalAimLaser on Player
            SetupPlayerLaser();

            // 2. Polish Mobile Action Buttons & Cooldown Overlays
            SetupTacticalActionButtons();

            // 3. Reposition Ammo HUD to clean bottom center
            RepositionAmmoGroup();

            // 4. Optimize Raycast Targets across Canvas (Game Feel & Click Responsiveness)
            EnforceRaycastDiscipline();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log("[CatKeeperControlsPolisher] ✅ Controls & Tactical UI successfully polished and saved!");
        }

        private static void RepositionAmmoGroup()
        {
            GameObject ammoGroup = GameObject.Find("AmmoGroup");
            if (ammoGroup != null)
            {
                RectTransform rt = ammoGroup.GetComponent<RectTransform>();
                if (rt != null)
                {
                    Undo.RecordObject(rt, "Reposition AmmoGroup");
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0f, 25f);
                    rt.sizeDelta = new Vector2(300f, 40f);
                }
            }
        }

        private static void SetupPlayerLaser()
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player == null)
            {
                Debug.LogWarning("[CatKeeperControlsPolisher] PlayerController not found in scene.");
                return;
            }

            TacticalAimLaser laser = player.GetComponent<TacticalAimLaser>();
            if (laser == null)
            {
                laser = Undo.AddComponent<TacticalAimLaser>(player.gameObject);
                Debug.Log("[CatKeeperControlsPolisher] Attached TacticalAimLaser to Player.");
            }

            // Find FirePoint
            Transform fp = player.transform.Find("FirePoint") ?? player.transform.Find("WeaponPivot/FirePoint");
            if (fp == null)
            {
                // Search recursively
                Transform[] allChildren = player.GetComponentsInChildren<Transform>(true);
                foreach (var child in allChildren)
                {
                    if (child.name == "FirePoint")
                    {
                        fp = child;
                        break;
                    }
                }
            }

            if (fp != null)
            {
                SerializedObject soLaser = new SerializedObject(laser);
                var propFp = soLaser.FindProperty("firePoint");
                if (propFp != null) propFp.objectReferenceValue = fp;
                soLaser.ApplyModifiedProperties();
                Debug.Log($"[CatKeeperControlsPolisher] TacticalAimLaser configured with firePoint: {fp.name}");
            }
        }

        private static void SetupTacticalActionButtons()
        {
            MobileInputManager mobileInput = Object.FindFirstObjectByType<MobileInputManager>();
            if (mobileInput == null)
            {
                Debug.LogWarning("[CatKeeperControlsPolisher] MobileInputManager not found in scene.");
                return;
            }

            GameObject controlsPanel = GameObject.Find("MobileControlsPanel");
            if (controlsPanel == null)
            {
                Debug.LogWarning("[CatKeeperControlsPolisher] MobileControlsPanel not found.");
                return;
            }

            // Load cyber sprites
            Sprite ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/ui_cyber_ring.png");
            Sprite glassSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/ui_glass_disc.png");
            Sprite knobSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/ui_knob_core.png");
            Sprite solidCircleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/ui_solid_circle.png");

            // Polish Joysticks
            PolishJoysticks(controlsPanel, ringSprite, glassSprite, knobSprite);

            // Polish each action button
            UpgradeButton(controlsPanel, "BtnDash", ActionButtonAbilityType.Dash, mobileInput, glassSprite, solidCircleSprite);
            UpgradeButton(controlsPanel, "BtnEMP", ActionButtonAbilityType.EMP, mobileInput, glassSprite, solidCircleSprite);
            UpgradeButton(controlsPanel, "BtnShoot", ActionButtonAbilityType.Shoot, mobileInput, glassSprite, solidCircleSprite);
            UpgradeButton(controlsPanel, "BtnDropCat", ActionButtonAbilityType.TossCat, mobileInput, glassSprite, solidCircleSprite);
            UpgradeButton(controlsPanel, "BtnReload", ActionButtonAbilityType.Reload, mobileInput, glassSprite, solidCircleSprite);
        }

        private static void PolishJoysticks(GameObject panel, Sprite ringSprite, Sprite glassSprite, Sprite knobSprite)
        {
            // MoveJoystick
            Transform moveTrans = panel.transform.Find("MoveJoystick");
            if (moveTrans != null)
            {
                RectTransform rt = moveTrans.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(175f, 175f);
                rt.sizeDelta = new Vector2(185f, 185f);

                Image bg = moveTrans.GetComponent<Image>();
                if (bg != null)
                {
                    bg.sprite = ringSprite;
                    bg.color = new Color(0.1f, 0.75f, 1.0f, 0.45f);
                }

                Transform inner = moveTrans.Find("InnerRing");
                if (inner != null)
                {
                    Image innerImg = inner.GetComponent<Image>();
                    if (innerImg != null)
                    {
                        innerImg.sprite = glassSprite;
                        innerImg.color = new Color(0.05f, 0.35f, 0.6f, 0.20f);
                    }
                }

                Transform handle = moveTrans.Find("Handle");
                if (handle != null)
                {
                    RectTransform hRt = handle.GetComponent<RectTransform>();
                    hRt.sizeDelta = new Vector2(80f, 80f);
                    Image hImg = handle.GetComponent<Image>();
                    if (hImg != null)
                    {
                        hImg.sprite = knobSprite;
                        hImg.color = new Color(0.2f, 0.88f, 1.0f, 0.90f);
                    }
                }
            }

            // AimJoystick
            Transform aimTrans = panel.transform.Find("AimJoystick");
            if (aimTrans != null)
            {
                RectTransform rt = aimTrans.GetComponent<RectTransform>();
                // Keep responsive right-half touch zone so dragging upwards has no height limit
                if (rt.sizeDelta.x < 400f)
                {
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    aimTrans.SetAsFirstSibling();
                }

                Image bg = aimTrans.GetComponent<Image>();
                if (bg != null)
                {
                    bg.sprite = ringSprite;
                    bg.color = new Color(1.0f, 0.45f, 0.15f, 0.45f);
                }

                Transform inner = aimTrans.Find("InnerRing");
                if (inner != null)
                {
                    Image innerImg = inner.GetComponent<Image>();
                    if (innerImg != null)
                    {
                        innerImg.sprite = glassSprite;
                        innerImg.color = new Color(0.5f, 0.2f, 0.05f, 0.20f);
                    }
                }

                Transform handle = aimTrans.Find("Handle");
                if (handle != null)
                {
                    RectTransform hRt = handle.GetComponent<RectTransform>();
                    hRt.sizeDelta = new Vector2(80f, 80f);
                    Image hImg = handle.GetComponent<Image>();
                    if (hImg != null)
                    {
                        hImg.sprite = knobSprite;
                        hImg.color = new Color(1.0f, 0.55f, 0.15f, 0.90f);
                    }
                }
            }
        }

        private static void UpgradeButton(GameObject panel, string btnName, ActionButtonAbilityType abilityType, MobileInputManager mobileInput, Sprite glassSprite, Sprite solidCircleSprite)
        {
            Transform btnTrans = panel.transform.Find(btnName);
            if (btnTrans == null)
            {
                Debug.LogWarning($"[CatKeeperControlsPolisher] Button {btnName} not found in MobileControlsPanel.");
                return;
            }

            GameObject btnGo = btnTrans.gameObject;
            Undo.RecordObject(btnGo, $"Upgrade {btnName}");

            Image bgImage = btnGo.GetComponent<Image>();
            if (bgImage != null)
            {
                bgImage.raycastTarget = true;
                bgImage.sprite = glassSprite;
            }

            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            if (btnRt != null)
            {
                btnRt.anchorMin = new Vector2(1f, 0f);
                btnRt.anchorMax = new Vector2(1f, 0f);
                btnRt.pivot = new Vector2(0.5f, 0.5f);

                switch (abilityType)
                {
                    case ActionButtonAbilityType.Shoot:
                        // Secondary manual fire (since AimJoystick has Aim-to-Shoot)
                        btnRt.anchoredPosition = new Vector2(-385f, 185f);
                        btnRt.sizeDelta = new Vector2(88f, 88f);
                        if (bgImage != null) bgImage.color = new Color(1.0f, 0.25f, 0.35f, 0.55f);
                        break;
                    case ActionButtonAbilityType.Dash:
                        // Primary emergency evasion: expanded hitbox, natural thumb resting arc
                        btnRt.anchoredPosition = new Vector2(-195f, 355f);
                        btnRt.sizeDelta = new Vector2(96f, 96f);
                        if (bgImage != null) bgImage.color = new Color(1.0f, 0.55f, 0.15f, 0.88f);
                        break;
                    case ActionButtonAbilityType.EMP:
                        // Tactical panic blast: prominent size and generous 120px separation from Dash
                        btnRt.anchoredPosition = new Vector2(-315f, 310f);
                        btnRt.sizeDelta = new Vector2(90f, 90f);
                        if (bgImage != null) bgImage.color = new Color(0.75f, 0.28f, 1.0f, 0.88f);
                        break;
                    case ActionButtonAbilityType.TossCat:
                        // Upper cluster anchor/toss placement (generous separation from Dash)
                        btnRt.anchoredPosition = new Vector2(-280f, 435f);
                        btnRt.sizeDelta = new Vector2(90f, 90f);
                        if (bgImage != null) bgImage.color = new Color(1.0f, 0.85f, 0.2f, 0.78f);
                        break;
                    case ActionButtonAbilityType.Reload:
                        // Active reload: bottom edge placement
                        btnRt.anchoredPosition = new Vector2(-360f, 95f);
                        btnRt.sizeDelta = new Vector2(88f, 88f);
                        if (bgImage != null) bgImage.color = new Color(0.12f, 0.90f, 0.65f, 0.78f);
                        break;
                }
            }

            // Cleanup any old child square frames/rings that clutter the button
            for (int i = 0; i < btnTrans.childCount; i++)
            {
                Transform child = btnTrans.GetChild(i);
                if (child.name == "Ring" || child.name == "Gloss" || child.name == "Highlight")
                {
                    Image cImg = child.GetComponent<Image>();
                    if (cImg != null) cImg.sprite = glassSprite;
                }
            }

            CanvasGroup cg = btnGo.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = Undo.AddComponent<CanvasGroup>(btnGo);
            }

            // Remove legacy PointerHoldButton or Button if switching to TacticalActionButton
            var legacyHold = btnGo.GetComponent<PointerHoldButton>();
            if (legacyHold != null)
            {
                Undo.DestroyObjectImmediate(legacyHold);
            }

            TacticalActionButton tacticalBtn = btnGo.GetComponent<TacticalActionButton>();
            if (tacticalBtn == null)
            {
                tacticalBtn = Undo.AddComponent<TacticalActionButton>(btnGo);
            }

            // Cooldown Overlay (for Dash and EMP)
            Image cooldownOverlay = null;
            TextMeshProUGUI cooldownText = null;

            if (abilityType == ActionButtonAbilityType.Dash || abilityType == ActionButtonAbilityType.EMP)
            {
                Transform overlayTrans = btnTrans.Find("CooldownOverlay");
                GameObject overlayGo;
                if (overlayTrans == null)
                {
                    overlayGo = new GameObject("CooldownOverlay", typeof(RectTransform), typeof(Image));
                    overlayGo.transform.SetParent(btnTrans, false);
                    Undo.RegisterCreatedObjectUndo(overlayGo, "Create CooldownOverlay");
                }
                else
                {
                    overlayGo = overlayTrans.gameObject;
                }

                RectTransform overlayRt = overlayGo.GetComponent<RectTransform>();
                overlayRt.anchorMin = Vector2.zero;
                overlayRt.anchorMax = Vector2.one;
                overlayRt.offsetMin = Vector2.zero;
                overlayRt.offsetMax = Vector2.zero;

                cooldownOverlay = overlayGo.GetComponent<Image>();
                cooldownOverlay.sprite = solidCircleSprite;
                cooldownOverlay.color = new Color(0.02f, 0.04f, 0.08f, 0.85f);
                cooldownOverlay.type = Image.Type.Filled;
                cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
                cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
                cooldownOverlay.fillClockwise = false;
                cooldownOverlay.raycastTarget = false;

                // Cooldown Text
                Transform textTrans = btnTrans.Find("CooldownText");
                GameObject textGo;
                if (textTrans == null)
                {
                    textGo = new GameObject("CooldownText", typeof(RectTransform), typeof(TextMeshProUGUI));
                    textGo.transform.SetParent(btnTrans, false);
                    Undo.RegisterCreatedObjectUndo(textGo, "Create CooldownText");
                }
                else
                {
                    textGo = textTrans.gameObject;
                }

                RectTransform textRt = textGo.GetComponent<RectTransform>();
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.offsetMin = Vector2.zero;
                textRt.offsetMax = Vector2.zero;

                cooldownText = textGo.GetComponent<TextMeshProUGUI>();
                cooldownText.alignment = TextAlignmentOptions.Center;
                cooldownText.fontSize = 16;
                cooldownText.fontStyle = FontStyles.Bold;
                cooldownText.color = new Color(1f, 0.95f, 0.6f, 1f);
                cooldownText.raycastTarget = false;
                cooldownText.text = "";
                cooldownText.gameObject.SetActive(false);
            }

            tacticalBtn.Configure(abilityType, bgImage, cooldownOverlay, cooldownText, cg);

            // Wire UnityEvents
            tacticalBtn.onClick.RemoveAllListeners();
            tacticalBtn.onPointerDown.RemoveAllListeners();
            tacticalBtn.onPointerUp.RemoveAllListeners();

            switch (abilityType)
            {
                case ActionButtonAbilityType.Dash:
                    UnityEventTools.AddPersistentListener(tacticalBtn.onPointerDown, mobileInput.OnDashButtonPressed);
                    break;

                case ActionButtonAbilityType.EMP:
                    UnityEventTools.AddPersistentListener(tacticalBtn.onPointerDown, mobileInput.OnEMPButtonPressed);
                    break;

                case ActionButtonAbilityType.Shoot:
                    UnityEventTools.AddPersistentListener(tacticalBtn.onPointerDown, mobileInput.OnShootButtonPressed);
                    UnityEventTools.AddPersistentListener(tacticalBtn.onPointerUp, mobileInput.OnShootButtonReleased);
                    break;

                case ActionButtonAbilityType.TossCat:
                    UnityEventTools.AddPersistentListener(tacticalBtn.onPointerDown, mobileInput.OnDropCatButtonPressed);
                    break;

                case ActionButtonAbilityType.Reload:
                    UnityEventTools.AddPersistentListener(tacticalBtn.onClick, mobileInput.OnReloadButtonPressed);
                    break;
            }

            Debug.Log($"[CatKeeperControlsPolisher] Upgraded {btnName} with TacticalActionButton ({abilityType}).");
        }

        private static void EnforceRaycastDiscipline()
        {
            Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            int countDisabled = 0;

            foreach (var canvas in allCanvases)
            {
                Graphic[] graphics = canvas.GetComponentsInChildren<Graphic>(true);
                foreach (var g in graphics)
                {
                    // Check if it's an interactive element
                    bool isInteractive = g.GetComponent<Button>() != null ||
                                         g.GetComponent<TacticalActionButton>() != null ||
                                         g.GetComponent<VirtualJoystick>() != null ||
                                         g.GetComponent<Slider>() != null ||
                                         g.GetComponent<Toggle>() != null ||
                                         g.GetComponent<ScrollRect>() != null ||
                                         g.name.StartsWith("Btn") ||
                                         g.name.Contains("Joystick");

                    if (!isInteractive && g.raycastTarget)
                    {
                        Undo.RecordObject(g, "Disable Non-Interactive Raycast Target");
                        g.raycastTarget = false;
                        countDisabled++;
                    }
                }
            }

            Debug.Log($"[CatKeeperControlsPolisher] Raycast discipline enforced: disabled {countDisabled} non-interactive raycast targets across UI canvases.");
        }
    }
}
