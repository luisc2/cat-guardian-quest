using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CatKeeper.Editor
{
    public static class CatKeeperPlayerAnimBuilder
    {
        [MenuItem("Tools/CatKeeper/Update Player Animator")]
        public static void UpdatePlayerAnimator()
        {
            string controllerPath = "Assets/Animations/AC_Player_Nomad.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);

            if (controller == null)
            {
                Debug.LogError($"[PlayerAnimBuilder] Controller not found at {controllerPath}");
                return;
            }

            // Load new animation clips
            string idlePath = "Assets/Prefabs/Meshy_AI_Nebula_Nomad_0516005000_texture@Rifle Idle.fbx";
            string runPath = "Assets/Prefabs/Meshy_AI_Nebula_Nomad_0516005000_texture@Rifle Run.fbx";
            string strafeLeftPath = "Assets/Prefabs/Meshy_AI_Nebula_Nomad_0516005000_texture@Strafe Left.fbx";
            string strafeRightPath = "Assets/Prefabs/Meshy_AI_Nebula_Nomad_0516005000_texture@Strafe Right.fbx";
            string deathPath = "Assets/Prefabs/Meshy_AI_Nebula_Nomad_0516005000_texture@Rifle Death.fbx";

            AnimationClip idleClip = GetClipFromFbx(idlePath);
            AnimationClip runClip = GetClipFromFbx(runPath);
            AnimationClip strafeLeftClip = GetClipFromFbx(strafeLeftPath);
            AnimationClip strafeRightClip = GetClipFromFbx(strafeRightPath);
            AnimationClip deathClip = GetClipFromFbx(deathPath);

            if (idleClip == null || runClip == null || strafeLeftClip == null || strafeRightClip == null)
            {
                Debug.LogError("[PlayerAnimBuilder] Could not find all FBX animations. Ensure the names are correct.");
                return;
            }

            AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;

            // Clear old states
            ChildAnimatorState[] oldStates = rootStateMachine.states;
            foreach (var state in oldStates)
            {
                rootStateMachine.RemoveState(state.state);
            }

            // Ensure parameters exist
            EnsureParameter(controller, "VelocityX", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "VelocityZ", AnimatorControllerParameterType.Float);
            EnsureParameter(controller, "Die", AnimatorControllerParameterType.Trigger);

            // Create 2D Blend Tree
            BlendTree blendTree;
            AnimatorState blendTreeState = controller.CreateBlendTreeInController("Movement Blend 2D", out blendTree);
            blendTree.blendType = BlendTreeType.SimpleDirectional2D;
            blendTree.blendParameter = "VelocityX";
            blendTree.blendParameterY = "VelocityZ";
            
            // Map animations to 2D space (X is right/left, Z is forward/back)
            blendTree.AddChild(idleClip, new Vector2(0f, 0f));
            blendTree.AddChild(runClip, new Vector2(0f, 4.5f)); // Forward
            blendTree.AddChild(runClip, new Vector2(0f, -4.5f)); // Backward (using run)
            blendTree.AddChild(strafeLeftClip, new Vector2(-4.5f, 0f)); // Left
            blendTree.AddChild(strafeRightClip, new Vector2(4.5f, 0f)); // Right

            // Diagonals (using forward run to blend)
            blendTree.AddChild(runClip, new Vector2(-4.5f, 4.5f));
            blendTree.AddChild(runClip, new Vector2(4.5f, 4.5f));

            rootStateMachine.defaultState = blendTreeState;

            // Add Death State
            if (deathClip != null)
            {
                AnimatorState deathState = rootStateMachine.AddState("Death");
                deathState.motion = deathClip;
                AnimatorStateTransition deathTransition = rootStateMachine.AddAnyStateTransition(deathState);
                deathTransition.AddCondition(AnimatorConditionMode.If, 0, "Die");
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            
            Debug.Log("[PlayerAnimBuilder] Player Animator Controller successfully updated with 2D Strafing Blend Tree and Death!");
        }

        private static void EnsureParameter(AnimatorController controller, string paramName, AnimatorControllerParameterType type)
        {
            bool exists = false;
            foreach (var param in controller.parameters)
            {
                if (param.name == paramName) exists = true;
            }
            if (!exists) controller.AddParameter(paramName, type);
        }

        private static AnimationClip GetClipFromFbx(string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object asset in assets)
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }
    }
}

