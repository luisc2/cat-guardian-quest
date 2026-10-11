using UnityEngine;
using UnityEditor;

public class FixEnemyPrefabs
{
    public static void Run()
    {
        FixPrefab("Assets/Prefabs/Enemy_wolf.prefab", 
                  "Assets/modelos_inimigos/Enemies/Meshy_AI_Voidshard_Wolf_quadruped/Meshy_AI_Voidshard_Wolf_quadruped_Animation_Walking_frame_rate_60.fbx",
                  "Assets/Materials/M_Voidshard_Wolf.mat");
        
        FixPrefab("Assets/Prefabs/Enemy_titan.prefab",
                  "Assets/modelos_inimigos/Enemies/Meshy_AI_Voidbreaker_Titan_biped/Meshy_AI_Voidbreaker_Titan_biped_Animation_all_frame_rate_60.fbx",
                  "Assets/Materials/M_Voidbreaker_Titan.mat");

        Debug.Log("Prefab fix complete!");
    }

    private static void FixPrefab(string prefabPath, string fbxPath, string matPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;

        Object[] fbxAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        Mesh targetMesh = null;
        Avatar targetAvatar = null;

        foreach (var asset in fbxAssets)
        {
            if (asset is Mesh mesh && !mesh.name.Contains("preview")) targetMesh = mesh;
            if (asset is Avatar avatar) targetAvatar = avatar;
        }

        Material targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

        // We instantiate the prefab to modify it safely
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        
        var smr = instance.GetComponentInChildren<SkinnedMeshRenderer>();
        if (smr != null)
        {
            if (targetMesh != null) smr.sharedMesh = targetMesh;
            
            // Set the main material (keep the Cat material if it exists as a second material)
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
        if (animator != null && targetAvatar != null)
        {
            animator.avatar = targetAvatar;
        }

        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Object.DestroyImmediate(instance);
        Debug.Log($"Fixed {prefabPath}");
    }
}
