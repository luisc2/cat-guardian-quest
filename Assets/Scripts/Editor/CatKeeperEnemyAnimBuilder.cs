using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CatKeeper.Editor
{
    public static class CatKeeperEnemyAnimBuilder
    {
        [MenuItem("Tools/CatKeeper/Fix Enemy Animations")]
        public static void FixEnemyAnims()
        {
            FixEnemy("Enemy_void", "Assets/Prefabs/Meshy_AI_Fragmented_Android_biped/Meshy_AI_Fragmented_Android_biped_Animation_Shield_Push_Left_frame_rate_60.fbx");
            FixEnemy("Enemy_wolf", "Assets/Prefabs/Meshy_AI_Voidshard_Wolf_quadruped/Meshy_AI_Voidshard_Wolf_quadruped_Animation_Walking_frame_rate_60.fbx");
            FixEnemy("Enemy_titan", "Assets/Prefabs/Meshy_AI_Voidbreaker_Titan_biped/Meshy_AI_Voidbreaker_Titan_biped_Animation_all_frame_rate_60.fbx");
            FixEnemy("Enemy_boss_colossus", "Assets/Prefabs/Meshy_AI_Voidshard_Colossus_biped/Meshy_AI_Voidshard_Colossus_biped_Animation_Walking_frame_rate_60.fbx");
            
            AssetDatabase.SaveAssets();
            Debug.Log("[EnemyAnimBuilder] Enemy Animations Fixed!");
        }

        private static void FixEnemy(string prefabName, string animFbxPath)
        {
            string prefabPath = $"Assets/Prefabs/{prefabName}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;

            AnimationClip clip = GetClipFromFbx(animFbxPath);
            if (clip == null)
            {
                Debug.LogWarning($"Could not find animation clip in {animFbxPath}");
                return;
            }

            string controllerPath = $"Assets/Animations/AC_{prefabName}.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            }

            if (controller.layers[0].stateMachine.states.Length == 0)
            {
                AnimatorState state = controller.layers[0].stateMachine.AddState("Move");
                state.motion = clip;
                controller.layers[0].stateMachine.defaultState = state;
            }
            else
            {
                controller.layers[0].stateMachine.states[0].state.motion = clip;
            }

            Animator anim = prefab.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                anim.runtimeAnimatorController = controller;
                EditorUtility.SetDirty(prefab);
            }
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

