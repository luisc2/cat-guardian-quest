using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace CatKeeper.Editor
{
    public static class CatKeeperEnemyBuilder
    {
        private const string VOID_FOLDER = "Assets/Prefabs/Meshy_AI_Fragmented_Android_biped";
        private const string VOID_FBX    = "Meshy_AI_Fragmented_Android_biped_Animation_Shield_Push_Left_frame_rate_60.fbx";
        private const string VOID_TEX    = "Meshy_AI_Fragmented_Android_biped_texture_0";

        private const string WOLF_FOLDER = "Assets/Prefabs/Meshy_AI_Voidshard_Wolf_quadruped";
        private const string WOLF_FBX    = "Meshy_AI_Voidshard_Wolf_quadruped_Animation_Walking_frame_rate_60.fbx";
        private const string WOLF_TEX    = "Meshy_AI_Voidshard_Wolf_quadruped_texture_0";

        private const string TITAN_FOLDER = "Assets/Prefabs/Meshy_AI_Voidbreaker_Titan_biped";
        private const string TITAN_FBX    = "Meshy_AI_Voidbreaker_Titan_biped_Animation_all_frame_rate_60.fbx";
        private const string TITAN_TEX    = "Meshy_AI_Voidbreaker_Titan_biped_texture_0";

        private const string BOSS_FOLDER  = "Assets/Prefabs/Meshy_AI_Voidshard_Colossus_biped";
        private const string BOSS_FBX     = "Meshy_AI_Voidshard_Colossus_biped_Character_output.fbx";
        private const string BOSS_TEX     = "Meshy_AI_Voidshard_Colossus_biped_texture_0";

        private const string CAT_FOLDER   = "Assets/Prefabs/Meshy_AI_Midnight_Shadow_1001114544_texture_fbx";
        private const string CAT_FBX      = "Meshy_AI_Midnight_Shadow_1001114544_texture.fbx";

        [MenuItem("Tools/CatKeeper/Build Enemy Prefabs and Pool")]
        public static void BuildAll()
        {
            EnsureMaterialsDirectory();
            ConfigureNormalMapImporters();

            Material voidMat  = CreateOrUpdateMaterial("M_Fragmented_Android", VOID_FOLDER, VOID_TEX, 0.5f, 0.5f);
            Material wolfMat  = CreateOrUpdateMaterial("M_Voidshard_Wolf", WOLF_FOLDER, WOLF_TEX, 0.40f, 0.60f);
            Material titanMat = CreateOrUpdateMaterial("M_Voidbreaker_Titan", TITAN_FOLDER, TITAN_TEX, 0.75f, 0.45f);
            Material bossMat  = CreateOrUpdateMaterial("M_Colossus_Boss", BOSS_FOLDER, BOSS_TEX, 0.7f, 0.5f);

            GameObject voidPrefab  = BuildEnemyPrefab("Enemy_void", VOID_FOLDER, VOID_FBX, voidMat, CatKeeper.EnemyAI.EnemyArchetype.Voidling, 1.35f, 0.45f, 4.5f, 20f);
            GameObject wolfPrefab  = BuildEnemyPrefab("Enemy_wolf", WOLF_FOLDER, WOLF_FBX, wolfMat, CatKeeper.EnemyAI.EnemyArchetype.Wolf, 1.2f, 0.5f, 6.5f, 15f);
            GameObject titanPrefab = BuildEnemyPrefab("Enemy_titan", TITAN_FOLDER, TITAN_FBX, titanMat, CatKeeper.EnemyAI.EnemyArchetype.Titan, 2.1f, 0.85f, 3.2f, 80f);
            GameObject bossPrefab  = BuildBossColossus(bossMat);

            ConfigureScenePoolAndWave(voidPrefab, wolfPrefab, titanPrefab, bossPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[CatKeeperEnemyBuilder] Successfully built all prefabs with new FBX animations!");
        }

        private static void EnsureMaterialsDirectory()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        }

        private static void ConfigureNormalMapImporters()
        {
            FixNormal($"{VOID_FOLDER}/{VOID_TEX}_normal.png");
            FixNormal($"{WOLF_FOLDER}/{WOLF_TEX}_normal.png");
            FixNormal($"{TITAN_FOLDER}/{TITAN_TEX}_normal.png");
        }

        private static void FixNormal(string path)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.SaveAndReimport();
            }
        }

        private static Material CreateOrUpdateMaterial(string matName, string folder, string baseName, float metallic, float smoothness)
        {
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{baseName}.png");
            if (albedo == null) return null; // If no texture, use embedded FBX materials

            string matPath = $"Assets/Materials/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else mat.shader = urpLit;

            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{baseName}_normal.png");
            Texture2D metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{baseName}_metallic.png");

            mat.SetTexture("_BaseMap", albedo);
            mat.SetTexture("_MainTex", albedo);
            if (normal) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (metallicMap) { mat.SetTexture("_MetallicGlossMap", metallicMap); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            return mat;
        }

        private static GameObject BuildEnemyPrefab(string prefabName, string fbxFolder, string fbxName, Material customMat, CatKeeper.EnemyAI.EnemyArchetype archetype, float height, float radius, float speed, float maxHealth)
        {
            string fbxPath = $"{fbxFolder}/{fbxName}";
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) { Debug.LogError($"FBX not found: {fbxPath}"); return null; }

            GameObject root = new GameObject(prefabName);
            root.layer = LayerMask.NameToLayer("Enemy");
            if (root.layer == 0) root.layer = 8; // Fallback

            GameObject meshRoot = Object.Instantiate(fbx, root.transform);
            meshRoot.name = "MeshRenderer";

            Animator fbxAnimator = meshRoot.GetComponent<Animator>();
            if (fbxAnimator != null)
            {
                // Attempt to bind a generic locomotion controller if we have one
                string controllerPath = "Assets/Animations/EnemyAnimatorController.controller";
                var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
                if (controller != null) fbxAnimator.runtimeAnimatorController = controller;
            }

            if (customMat != null)
            {
                var renderers = meshRoot.GetComponentsInChildren<Renderer>();
                foreach (var r in renderers) r.sharedMaterial = customMat;
            }

            var agent = root.AddComponent<NavMeshAgent>();
            agent.speed = speed;
            agent.radius = radius;
            agent.height = height;
            agent.avoidancePriority = archetype == CatKeeper.EnemyAI.EnemyArchetype.Titan ? 25 : (archetype == CatKeeper.EnemyAI.EnemyArchetype.Wolf ? 40 : 50);

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.radius = radius;
            col.height = height;

            var ai = root.AddComponent<CatKeeper.EnemyAI>();
            var so = ScriptableObject.CreateInstance<CatKeeper.EnemyDataSO>();
            so.archetype = archetype;
            so.baseHealth = maxHealth;
            so.moveSpeed = speed;
            so.attackDamage = archetype == CatKeeper.EnemyAI.EnemyArchetype.Titan ? 25 : 10;
            
            string soPath = $"Assets/Data/Enemies/EnemyData_{archetype}.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder("Assets/Data/Enemies")) AssetDatabase.CreateFolder("Assets/Data", "Enemies");
            
            var existingSo = AssetDatabase.LoadAssetAtPath<CatKeeper.EnemyDataSO>(soPath);
            if (existingSo != null) so = existingSo;
            else AssetDatabase.CreateAsset(so, soPath);

            SetPrivate(ai, "enemyData", so);
            SetPrivate(ai, "chaseCatSpeed", speed);
            SetPrivate(ai, "escapeBoundary", 25f);

            GameObject carriedCat = GetOrCreateCarriedCatVisual(root.transform);
            if (carriedCat != null) SetPrivate(ai, "carriedCatVisual", carriedCat);

            root.AddComponent<CatKeeper.EnemyHealth>();
            root.AddComponent<CatKeeper.PooledObject>();

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
            string prefabPath = $"Assets/Prefabs/{prefabName}.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static GameObject BuildBossColossus(Material customMat)
        {
            string fbxPath = $"{BOSS_FOLDER}/{BOSS_FBX}";
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("Enemy_boss_colossus");
            root.layer = LayerMask.NameToLayer("Enemy");
            if (root.layer == 0) root.layer = 8;

            GameObject meshRoot = Object.Instantiate(fbx, root.transform);
            meshRoot.name = "MeshRenderer";
            meshRoot.transform.localScale = Vector3.one * 1.5f;

            if (customMat != null)
            {
                var renderers = meshRoot.GetComponentsInChildren<Renderer>();
                foreach (var r in renderers) r.sharedMaterial = customMat;
            }

            var agent = root.AddComponent<NavMeshAgent>();
            agent.speed = 3.5f;
            agent.radius = 1.2f;
            agent.height = 3.5f;
            agent.avoidancePriority = 10;

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.75f, 0f);
            col.radius = 1.2f;
            col.height = 3.5f;

            var boss = root.AddComponent<CatKeeper.BossSingularityColossus>();
            root.AddComponent<CatKeeper.PooledObject>();

            string prefabPath = "Assets/Prefabs/Enemy_boss_colossus.prefab";
            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static GameObject GetOrCreateCarriedCatVisual(Transform parent)
        {
            string catFbxPath = $"{CAT_FOLDER}/{CAT_FBX}";
            GameObject catFbx = AssetDatabase.LoadAssetAtPath<GameObject>(catFbxPath);
            if (catFbx == null) return null;

            GameObject carriedGo = Object.Instantiate(catFbx, parent);
            carriedGo.name = "CarriedCatVisual";
            carriedGo.transform.localPosition = new Vector3(0f, 1.1f, 0.4f);
            carriedGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            carriedGo.transform.localScale = Vector3.one * 0.45f;
            carriedGo.SetActive(false);
            return carriedGo;
        }

        private static void ConfigureScenePoolAndWave(GameObject voidPrefab, GameObject wolfPrefab, GameObject titanPrefab, GameObject bossPrefab)
        {
            var poolManager = Object.FindAnyObjectByType<CatKeeper.CatKeeperPoolManager>();
            if (poolManager != null)
            {
                var list = new System.Collections.Generic.List<CatKeeper.CatKeeperPoolManager.PoolConfig>();
                if (voidPrefab != null) list.Add(new CatKeeper.CatKeeperPoolManager.PoolConfig { key = "Enemy_void", prefab = voidPrefab, defaultCapacity = 15, maxSize = 100 });
                if (wolfPrefab != null) list.Add(new CatKeeper.CatKeeperPoolManager.PoolConfig { key = "Enemy_wolf", prefab = wolfPrefab, defaultCapacity = 10, maxSize = 100 });
                if (titanPrefab != null) list.Add(new CatKeeper.CatKeeperPoolManager.PoolConfig { key = "Enemy_titan", prefab = titanPrefab, defaultCapacity = 5, maxSize = 100 });
                if (bossPrefab != null) list.Add(new CatKeeper.CatKeeperPoolManager.PoolConfig { key = "Enemy_boss_colossus", prefab = bossPrefab, defaultCapacity = 1, maxSize = 100 });
                SetPrivate(poolManager, "poolConfigs", list);
            }

            var wave = Object.FindAnyObjectByType<CatKeeper.WaveManager>();
            if (wave != null)
            {
                SetPrivate(wave, "enemyPoolKeys", new string[] { "Enemy_void", "Enemy_wolf", "Enemy_titan" });
                SetPrivate(wave, "bossPrefab", bossPrefab);
            }
        }

        private static void SetPrivate(object obj, string fieldName, object value)
        {
            var prop = obj.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (prop != null) prop.SetValue(obj, value);
        }
    }
}




