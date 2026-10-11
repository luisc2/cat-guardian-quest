using UnityEditor;
using UnityEngine;

namespace CatKeeper.Editor
{
    public static class CatKeeperCatUpgrader
    {
        [MenuItem("Tools/CatKeeper/Upgrade Cat Model In Scene")]
        public static void UpgradeCatModel()
        {
            GameObject existingCat = GameObject.FindGameObjectWithTag("CatPickup");
            if (existingCat == null) existingCat = GameObject.FindGameObjectWithTag("Cat");

            if (existingCat == null)
            {
                Debug.LogError("[CatUpgrader] Could not find any GameObject with tag 'CatPickup' or 'Cat' in the scene.");
                return;
            }

            string catFbxPath = "Assets/Prefabs/Meshy_AI_Midnight_Shadow_1001114544_texture_fbx/Meshy_AI_Midnight_Shadow_1001114544_texture.fbx";
            GameObject catFbx = AssetDatabase.LoadAssetAtPath<GameObject>(catFbxPath);

            if (catFbx == null)
            {
                Debug.LogError($"[CatUpgrader] High quality Cat FBX not found at {catFbxPath}");
                return;
            }

            // Remove old visual children
            foreach (Transform child in existingCat.transform)
            {
                if (child.name.Contains("Visual") || child.name.Contains("Mesh") || child.GetComponent<Renderer>() != null)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            // Add new high quality mesh
            GameObject newVisual = Object.Instantiate(catFbx, existingCat.transform);
            newVisual.name = "CatVisual";
            newVisual.transform.localPosition = Vector3.zero;
            newVisual.transform.localRotation = Quaternion.identity;
            newVisual.transform.localScale = Vector3.one * 0.5f;

            // Optional: Set up material if textures exist
            Renderer[] renderers = newVisual.GetComponentsInChildren<Renderer>();
            Material newMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Prefabs/Meshy_AI_Midnight_Shadow_1001114544_texture_fbx/Meshy_AI_Midnight_Shadow_1001114544_texture.png");
            if (albedo != null)
            {
                newMat.SetTexture("_BaseMap", albedo);
                newMat.SetTexture("_MainTex", albedo);
                foreach (var r in renderers) r.sharedMaterial = newMat;
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log("[CatUpgrader] Successfully upgraded the Cat model in the scene to the High-Quality Midnight Shadow FBX!");
        }
    }
}
