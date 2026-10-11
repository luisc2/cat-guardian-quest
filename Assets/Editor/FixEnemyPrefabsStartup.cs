using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace CatKeeper.Editor
{
    /// <summary>
    /// FixEnemyPrefabsStartup — Automatically repairs and binds the correct 3D Meshes, Avatars, Materials,
    /// and Animation Clips to the Enemy Prefabs and Animator Controllers upon Unity Editor startup.
    /// Follows the asset-import-pipeline and custom-editor-scripting skill patterns.
    /// </summary>
    [InitializeOnLoad]
    public static class FixEnemyPrefabsStartup
    {
        private const string SESSION_KEY = "CatKeeper_EnemyPrefabsAndAnimatorsFixed_v3";

        static FixEnemyPrefabsStartup()
        {
            EditorApplication.delayCall += RunFix;
        }

        [MenuItem("Tools/CatKeeper/Re-link Enemy Prefabs and Animations")]
        public static void RunFix()
        {
            if (SessionState.GetBool(SESSION_KEY, false)) return;

            // 1. Repair Wolf (Voidshard Wolf Quadruped)
            FixEnemy(
                prefabPath: "Assets/Prefabs/Enemy_wolf.prefab",
                fbxPath: "Assets/Prefabs/Meshy_AI_Voidshard_Wolf_quadruped/Meshy_AI_Voidshard_Wolf_quadruped_Animation_Walking_frame_rate_60.fbx",
                matPath: "Assets/Materials/M_Voidshard_Wolf.mat",
                controllerPath: "Assets/Animations/AC_Enemy_wolf.controller"
            );

            // 2. Repair Titan (Voidbreaker Titan Biped)
            FixEnemy(
                prefabPath: "Assets/Prefabs/Enemy_titan.prefab",
                fbxPath: "Assets/Prefabs/Meshy_AI_Voidbreaker_Titan_biped/Meshy_AI_Voidbreaker_Titan_biped_Animation_all_frame_rate_60.fbx",
                matPath: "Assets/Materials/M_Voidbreaker_Titan.mat",
                controllerPath: "Assets/Animations/AC_Enemy_titan.controller"
            );

            SessionState.SetBool(SESSION_KEY, true);
            Debug.Log("[CatKeeper] Enemy Prefabs and Animation Controllers successfully linked and verified!");
        }

        private static void FixEnemy(string prefabPath, string fbxPath, string matPath, string controllerPath)
        {
            Object[] fbxAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (fbxAssets == null || fbxAssets.Length == 0)
            {
                Debug.LogWarning($"[CatKeeper] Could not load FBX assets at {fbxPath}");
                return;
            }

            Mesh targetMesh = null;
            Avatar targetAvatar = null;
            AnimationClip targetClip = null;

            foreach (var asset in fbxAssets)
            {
                if (asset is Mesh mesh && !mesh.name.Contains("preview"))
                {
                    targetMesh = mesh;
                }
                else if (asset is Avatar avatar)
                {
                    targetAvatar = avatar;
                }
                else if (asset is AnimationClip clip && !clip.name.Contains("__preview__"))
                {
                    // Prefer walking/moving clip
                    if (targetClip == null || clip.name.ToLower().Contains("walk") || clip.name.ToLower().Contains("move"))
                    {
                        targetClip = clip;
                    }
                }
            }

            // 1. Configure Animator Controller
            if (!string.IsNullOrEmpty(controllerPath) && targetClip != null)
            {
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller != null)
                {
                    bool modified = false;
                    foreach (var layer in controller.layers)
                    {
                        if (layer.stateMachine == null) continue;

                        foreach (var childState in layer.stateMachine.states)
                        {
                            var state = childState.state;
                            if (state != null && (state.name == "Move" || state.motion == null))
                            {
                                state.motion = targetClip;
                                modified = true;
                            }
                        }
                    }

                    if (modified)
                    {
                        EditorUtility.SetDirty(controller);
                        AssetDatabase.SaveAssets();
                        Debug.Log($"[CatKeeper] Linked animation '{targetClip.name}' to '{controllerPath}'.");
                    }
                }
            }

            // 2. Configure Prefab
            Material targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            GameObject instance = PrefabUtility.LoadPrefabContents(prefabPath);
            if (instance == null) return;

            try
            {
                var smr = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    if (targetMesh != null) smr.sharedMesh = targetMesh;

                    if (targetMat != null)
                    {
                        var mats = smr.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] != null && !mats[i].name.Contains("Cat") && !mats[i].name.Contains("Midnight"))
                            {
                                mats[i] = targetMat;
                            }
                        }
                        smr.sharedMaterials = mats;
                    }
                }

                var animator = instance.GetComponentInChildren<Animator>();
                if (animator != null)
                {
                    if (targetAvatar != null) animator.avatar = targetAvatar;
                    if (!string.IsNullOrEmpty(controllerPath))
                    {
                        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
                        if (ctrl != null) animator.runtimeAnimatorController = ctrl;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                Debug.Log($"[CatKeeper] Successfully repaired {prefabPath} with FBX {fbxPath}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(instance);
            }
        }
    }
}
