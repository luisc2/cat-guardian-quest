using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatKeeper.Editor
{
    /// <summary>
    /// CatKeeperOrbitalGraveyardBuilder — Automated World Builder for Sector 04: Orbital Graveyard.
    /// Builds procedural space-station debris, metallic catwalks, the pressurized airlock (Z < 0),
    /// the outer vacuum zone (Z >= 0) with MicroGravityZone trigger, audio low-pass filtering,
    /// and fulfills the Multi-Map Scalability contract (Pedestal, SpawnPoints, LimboRescue, NavMeshSurface).
    /// </summary>
    public static class CatKeeperOrbitalGraveyardBuilder
    {
        private const string TexPath = "Assets/Textures/Graveyard/";
        private const string MatPath = "Assets/Materials/Graveyard/";
        private const string ScenePath = "Assets/Scenes/Map04_OrbitalGraveyard.unity";

        [MenuItem("Tools/CatKeeper/Build Orbital Graveyard Scene (Map 4)", priority = 13)]
        [MenuItem("CatKeeper/Build Orbital Graveyard Scene (Map 4)", priority = 13)]
        public static void BuildOrbitalGraveyardMap()
        {
            CatKeeperDataCathedralBuilder.EnsureTagsExist("Pedestal", "SpawnPoint", "ArenaLimboRescue", "Player", "Cat");
            EnsureDirectories();
            GenerateTextures();
            CreateMaterials();
            AssembleGraveyardScene();
            RegisterSceneInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Debug.Log("<color=cyan>[CatKeeperOrbitalGraveyardBuilder]</color> 🛰️ Setor 04: Cemitério Orbital construído com sucesso em " + ScenePath + "!");
        }

        private static void EnsureDirectories()
        {
            string[] dirs = {
                "Assets/Textures",
                "Assets/Textures/Graveyard",
                "Assets/Materials",
                "Assets/Materials/Graveyard",
                "Assets/Scenes"
            };

            foreach (var d in dirs)
            {
                if (!Directory.Exists(d))
                {
                    Directory.CreateDirectory(d);
                }
            }
            AssetDatabase.Refresh();
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 1. PROCEDURAL TEXTURES
        // ══════════════════════════════════════════════════════════════════════════
        private static void GenerateTextures()
        {
            int size = 512;

            // 1. Pressurized Metallic Station Deck (Z < 0)
            Texture2D stationTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isSeam = (x % 128 < 3) || (y % 128 < 3);
                    bool isBolt = ((x % 64 < 4) && (y % 64 < 4));
                    float metal = 0.22f + Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.08f;

                    if (isBolt)
                        stationTex.SetPixel(x, y, new Color(0.6f, 0.65f, 0.72f, 1f));
                    else if (isSeam)
                        stationTex.SetPixel(x, y, new Color(0.06f, 0.07f, 0.09f, 1f));
                    else
                        stationTex.SetPixel(x, y, new Color(metal * 0.85f, metal * 0.9f, metal * 1.05f, 1f));
                }
            }
            stationTex.Apply();
            SaveTexturePng(stationTex, TexPath + "T_Graveyard_StationHull_Albedo.png");

            // 2. Open Space Catwalk Grate (Z >= 0)
            Texture2D grateTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isHole = (x % 32 > 8 && x % 32 < 24) && (y % 32 > 8 && y % 32 < 24);
                    if (isHole)
                        grateTex.SetPixel(x, y, new Color(0.01f, 0.015f, 0.03f, 1f)); // void space background
                    else
                        grateTex.SetPixel(x, y, new Color(0.35f, 0.42f, 0.48f, 1f));
                }
            }
            grateTex.Apply();
            SaveTexturePng(grateTex, TexPath + "T_Graveyard_Grate_Albedo.png");

            // 3. Airlock Depressurization Caution Stripe (Z = 0 threshold)
            Texture2D stripeTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isYellow = ((x + y) / 32) % 2 == 0;
                    if (isYellow)
                        stripeTex.SetPixel(x, y, new Color(1.0f, 0.75f, 0.05f, 1f));
                    else
                        stripeTex.SetPixel(x, y, new Color(0.08f, 0.08f, 0.1f, 1f));
                }
            }
            stripeTex.Apply();
            SaveTexturePng(stripeTex, TexPath + "T_Graveyard_HazardStripe_Albedo.png");

            // 4. Shattered Solar Panel
            Texture2D solarTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool grid = (x % 32 < 2) || (y % 32 < 2);
                    if (grid)
                        solarTex.SetPixel(x, y, new Color(0.7f, 0.75f, 0.85f, 1f));
                    else
                        solarTex.SetPixel(x, y, new Color(0.05f, 0.12f, 0.35f, 1f));
                }
            }
            solarTex.Apply();
            SaveTexturePng(solarTex, TexPath + "T_Graveyard_SolarPanel_Albedo.png");

            AssetDatabase.Refresh();
        }

        private static void SaveTexturePng(Texture2D tex, string path)
        {
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 2. MATERIALS (URP Lit)
        // ══════════════════════════════════════════════════════════════════════════
        private static void CreateMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");

            // 1. Station Hull Material (Pressurized Z < 0)
            Material matStation = new Material(urpLit);
            matStation.name = "M_Graveyard_StationHull";
            Texture2D stationTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Graveyard_StationHull_Albedo.png");
            if (stationTex != null) matStation.SetTexture("_BaseMap", stationTex);
            matStation.SetFloat("_Smoothness", 0.65f);
            matStation.SetFloat("_Metallic", 0.75f);
            AssetDatabase.CreateAsset(matStation, MatPath + "M_Graveyard_StationHull.mat");

            // 2. Catwalk Grate Material (Vacuum Z >= 0)
            Material matGrate = new Material(urpLit);
            matGrate.name = "M_Graveyard_Grate";
            Texture2D grateTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Graveyard_Grate_Albedo.png");
            if (grateTex != null) matGrate.SetTexture("_BaseMap", grateTex);
            matGrate.SetFloat("_Smoothness", 0.40f);
            matGrate.SetFloat("_Metallic", 0.85f);
            AssetDatabase.CreateAsset(matGrate, MatPath + "M_Graveyard_Grate.mat");

            // 3. Airlock Hazard Line Material
            Material matHazard = new Material(urpLit);
            matHazard.name = "M_Graveyard_HazardLine";
            Texture2D stripeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Graveyard_HazardStripe_Albedo.png");
            if (stripeTex != null)
            {
                matHazard.SetTexture("_BaseMap", stripeTex);
                matHazard.SetTexture("_EmissionMap", stripeTex);
                matHazard.EnableKeyword("_EMISSION");
                matHazard.SetColor("_EmissionColor", new Color(1.0f, 0.7f, 0.1f) * 1.5f);
            }
            matHazard.SetFloat("_Smoothness", 0.7f);
            matHazard.SetFloat("_Metallic", 0.3f);
            AssetDatabase.CreateAsset(matHazard, MatPath + "M_Graveyard_HazardLine.mat");

            // 4. Solar Panel Debris Material
            Material matSolar = new Material(urpLit);
            matSolar.name = "M_Graveyard_SolarPanel";
            Texture2D solarTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Graveyard_SolarPanel_Albedo.png");
            if (solarTex != null) matSolar.SetTexture("_BaseMap", solarTex);
            matSolar.SetFloat("_Smoothness", 0.92f);
            matSolar.SetFloat("_Metallic", 0.90f);
            AssetDatabase.CreateAsset(matSolar, MatPath + "M_Graveyard_SolarPanel.mat");
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 3. ASSEMBLE SCENE GEOMETRY
        // ══════════════════════════════════════════════════════════════════════════
        private static void AssembleGraveyardScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material matStation = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Graveyard_StationHull.mat");
            Material matGrate = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Graveyard_Grate.mat");
            Material matHazard = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Graveyard_HazardLine.mat");
            Material matSolar = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Graveyard_SolarPanel.mat");

            GameObject root = new GameObject("Graveyard_Environment");

            // ── 1. Pressurized Airlock Station (Z < 0) ────────────────────────
            GameObject stationFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stationFloor.name = "Pressurized_StationFloor_Z_Negative";
            stationFloor.transform.SetParent(root.transform);
            stationFloor.transform.position = new Vector3(0f, -0.5f, -11f);
            stationFloor.transform.localScale = new Vector3(26f, 1f, 22f);
            if (matStation != null) stationFloor.GetComponent<Renderer>().sharedMaterial = matStation;

            // Station Airlock Bulkhead Walls
            CreateWall(root.transform, "Station_Wall_Back", new Vector3(0f, 4f, -22f), new Vector3(26f, 8f, 1.2f), matStation);
            CreateWall(root.transform, "Station_Wall_Left", new Vector3(-13f, 4f, -11f), new Vector3(1.2f, 8f, 22f), matStation);
            CreateWall(root.transform, "Station_Wall_Right", new Vector3(13f, 4f, -11f), new Vector3(1.2f, 8f, 22f), matStation);

            // ── 2. Airlock Hazard Line (Threshold at Z = 0) ───────────────────
            GameObject hazardThreshold = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hazardThreshold.name = "Airlock_Depressurization_Threshold_Z0";
            hazardThreshold.transform.SetParent(root.transform);
            hazardThreshold.transform.position = new Vector3(0f, 0.02f, 0f);
            hazardThreshold.transform.localScale = new Vector3(26f, 0.05f, 1.2f);
            if (matHazard != null) hazardThreshold.GetComponent<Renderer>().sharedMaterial = matHazard;

            // ── 3. Open Space Catwalks & Platforms (Z >= 0) ───────────────────
            // Central main spine catwalk
            GameObject centralCatwalk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            centralCatwalk.name = "Vacuum_CentralCatwalk";
            centralCatwalk.transform.SetParent(root.transform);
            centralCatwalk.transform.position = new Vector3(0f, -0.5f, 12f);
            centralCatwalk.transform.localScale = new Vector3(8f, 1f, 24f);
            if (matGrate != null) centralCatwalk.GetComponent<Renderer>().sharedMaterial = matGrate;

            // Left orbital platform
            GameObject leftPlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftPlatform.name = "Vacuum_Platform_Left";
            leftPlatform.transform.SetParent(root.transform);
            leftPlatform.transform.position = new Vector3(-12f, -0.5f, 16f);
            leftPlatform.transform.localScale = new Vector3(12f, 1f, 12f);
            if (matGrate != null) leftPlatform.GetComponent<Renderer>().sharedMaterial = matGrate;

            // Right orbital platform
            GameObject rightPlatform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightPlatform.name = "Vacuum_Platform_Right";
            rightPlatform.transform.SetParent(root.transform);
            rightPlatform.transform.position = new Vector3(12f, -0.5f, 16f);
            rightPlatform.transform.localScale = new Vector3(12f, 1f, 12f);
            if (matGrate != null) rightPlatform.GetComponent<Renderer>().sharedMaterial = matGrate;

            // Left connector bridge
            GameObject leftBridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftBridge.name = "Bridge_Left";
            leftBridge.transform.SetParent(root.transform);
            leftBridge.transform.position = new Vector3(-5f, -0.5f, 14f);
            leftBridge.transform.localScale = new Vector3(6f, 1f, 4f);
            if (matGrate != null) leftBridge.GetComponent<Renderer>().sharedMaterial = matGrate;

            // Right connector bridge
            GameObject rightBridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightBridge.name = "Bridge_Right";
            rightBridge.transform.SetParent(root.transform);
            rightBridge.transform.position = new Vector3(5f, -0.5f, 14f);
            rightBridge.transform.localScale = new Vector3(6f, 1f, 4f);
            if (matGrate != null) rightBridge.GetComponent<Renderer>().sharedMaterial = matGrate;

            // ── 4. Floating Space Debris (Scenery) ─────────────────────────────
            CreateFloatingDebris(root.transform, "Debris_SolarPanel_1", new Vector3(-16f, 3.5f, 24f), new Vector3(8f, 0.2f, 4f), Quaternion.Euler(25f, 40f, -15f), matSolar);
            CreateFloatingDebris(root.transform, "Debris_SolarPanel_2", new Vector3(17f, 4.2f, 22f), new Vector3(7f, 0.2f, 4.5f), Quaternion.Euler(-30f, 65f, 20f), matSolar);
            CreateFloatingDebris(root.transform, "Debris_Girder_1", new Vector3(0f, 5.0f, 26f), new Vector3(1.2f, 1.2f, 14f), Quaternion.Euler(15f, -25f, 10f), matStation);

            // ── 5. MicroGravityZone Trigger (Z >= 0) ──────────────────────────
            GameObject microGravityZoneObj = new GameObject("[Vacuum_MicroGravityZone]");
            microGravityZoneObj.transform.SetParent(root.transform);
            microGravityZoneObj.transform.position = new Vector3(0f, 4f, 14f);
            var zoneCol = microGravityZoneObj.AddComponent<BoxCollider>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector3(45f, 12f, 28f);
            microGravityZoneObj.AddComponent<MicroGravityZone>();

            // ── 6. Pedestal & Quantum Cat Altar in Pressurized Base (Z = -12) ──
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.tag = "Pedestal";
            pedestal.transform.position = new Vector3(0f, 0.5f, -12f);
            pedestal.transform.localScale = new Vector3(2.2f, 0.5f, 2.2f);
            if (matStation != null) pedestal.GetComponent<Renderer>().sharedMaterial = matStation;

            // ── 7. Spawn Points ───────────────────────────────────────────────
            GameObject spawnsParent = new GameObject("[SpawnPoints]");
            CreateSpawnPoint(spawnsParent.transform, "Spawn_Vacuum_North_End", new Vector3(0f, 0.5f, 23f));
            CreateSpawnPoint(spawnsParent.transform, "Spawn_Vacuum_Left_Deck", new Vector3(-13f, 0.5f, 18f));
            CreateSpawnPoint(spawnsParent.transform, "Spawn_Vacuum_Right_Deck", new Vector3(13f, 0.5f, 18f));
            CreateSpawnPoint(spawnsParent.transform, "Spawn_Station_EmergencyHatch", new Vector3(0f, 0.5f, -20f));

            // ── 8. Limbo Rescue ───────────────────────────────────────────────
            GameObject limboObj = new GameObject("[[SafetyNet_LimboRescue]]");
            limboObj.tag = "ArenaLimboRescue";
            limboObj.transform.position = new Vector3(0f, -6f, 0f);
            var limbo = limboObj.AddComponent<ArenaLimboRescue>();
            var limboCol = limboObj.AddComponent<BoxCollider>();
            limboCol.isTrigger = true;
            limboCol.size = new Vector3(100f, 6f, 100f);

            // ── 9. Distant Star Lighting & Cosmic Deep Atmosphere ─────────────
            GameObject dirLightGo = new GameObject("Directional Light");
            Light dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.72f, 0.85f, 1.0f);
            dirLight.intensity = 0.95f;
            dirLight.transform.rotation = Quaternion.Euler(60f, -45f, 0f);
            dirLight.shadows = LightShadows.Hard;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.03f, 0.04f, 0.07f);

            // ── 10. Instantiate Gameplay & Core Managers ──────────────────────
            InstantiateCoreGameplayObjects(pedestal.transform);

            // ── 11. NavMeshSurface (Unity 6 Navigation) ───────────────────────
            var navSurface = root.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navSurface.BuildNavMesh();

            // ── 12. Save Scene ────────────────────────────────────────────────
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            if (mat != null) wall.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateFloatingDebris(Transform parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject deb = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deb.name = name;
            deb.transform.SetParent(parent);
            deb.transform.position = pos;
            deb.transform.localScale = scale;
            deb.transform.rotation = rot;
            if (mat != null) deb.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateSpawnPoint(Transform parent, string name, Vector3 pos)
        {
            GameObject sp = new GameObject(name);
            sp.tag = "SpawnPoint";
            sp.transform.SetParent(parent);
            sp.transform.position = pos;
        }

        private static void InstantiateCoreGameplayObjects(Transform pedestalAnchor)
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            if (playerPrefab != null)
            {
                var player = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
                player.transform.position = new Vector3(0f, 0.1f, -6f);
                player.transform.rotation = Quaternion.identity;
                player.tag = "Player";
            }

            GameObject catPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cat.prefab");
            if (catPrefab == null) catPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/TempCatBody.prefab");
            if (catPrefab != null)
            {
                var cat = PrefabUtility.InstantiatePrefab(catPrefab) as GameObject;
                cat.transform.position = pedestalAnchor.position + Vector3.up * 0.7f;
                cat.transform.rotation = Quaternion.identity;
                cat.tag = "Cat";
            }

            GameObject gmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GameManager.prefab");
            if (gmPrefab != null)
            {
                var gm = PrefabUtility.InstantiatePrefab(gmPrefab) as GameObject;
                var catSys = gm.GetComponent<CatSystem>();
                if (catSys != null)
                {
                    var soCat = new SerializedObject(catSys);
                    soCat.Update();
                    var anchorProp = soCat.FindProperty("pedestalAnchor");
                    if (anchorProp != null) anchorProp.objectReferenceValue = pedestalAnchor;
                    soCat.ApplyModifiedProperties();
                }
            }

            GameObject canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GameplayCanvas.prefab");
            if (canvasPrefab != null) PrefabUtility.InstantiatePrefab(canvasPrefab);

            GameObject shopPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ShopManager.prefab");
            if (shopPrefab != null) PrefabUtility.InstantiatePrefab(shopPrefab);

            GameObject audioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/AudioManager.prefab");
            if (audioPrefab != null) PrefabUtility.InstantiatePrefab(audioPrefab);

            // GameContext + Managers
            GameObject contextGo = new GameObject("[GameContext]");
            var gameCtx = contextGo.AddComponent<GameContext>();
            var scope = contextGo.AddComponent<CatKeeper.Core.DI.CatKeeperLifetimeScope>();
            contextGo.AddComponent<CatKeeperPoolManager>();
            contextGo.AddComponent<GameStateMachine>();
            contextGo.AddComponent<RecordManager>();

            // WaveManager
            GameObject waveGo = GameObject.Find("WaveManager");
            if (waveGo == null) waveGo = new GameObject("WaveManager");
            var waveMgr = waveGo.GetComponent<WaveManager>();
            if (waveMgr == null) waveMgr = waveGo.AddComponent<WaveManager>();

            var curve = AssetDatabase.LoadAssetAtPath<InfiniteDifficultyCurveSO>("Assets/Settings/InfiniteDifficultyCurve_Default.asset");
            if (curve != null)
            {
                var soWave = new SerializedObject(waveMgr);
                soWave.Update();
                var curveProp = soWave.FindProperty("difficultyCurve");
                if (curveProp != null) curveProp.objectReferenceValue = curve;
                var endlessProp = soWave.FindProperty("endlessMode");
                if (endlessProp != null) endlessProp.boolValue = true;
                soWave.ApplyModifiedProperties();
            }

            // Camera with AudioLowPassFilter
            GameObject camGo = GameObject.FindGameObjectWithTag("MainCamera");
            if (camGo == null)
            {
                camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                camGo.AddComponent<CameraFeedbackController>();
                camGo.AddComponent<CameraFollow>();
                camGo.AddComponent<AudioLowPassFilter>();
            }
            camGo.transform.position = new Vector3(0f, 18f, -14f);
            camGo.transform.rotation = Quaternion.Euler(55f, 0f, 0f);

            gameCtx.ResolveMapAnchors();
        }

        private static void RegisterSceneInBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
            {
                if (s.path == ScenePath) return;
            }

            var newScenes = new EditorBuildSettingsScene[scenes.Length + 1];
            System.Array.Copy(scenes, newScenes, scenes.Length);
            newScenes[newScenes.Length - 1] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = newScenes;
        }
    }
}

