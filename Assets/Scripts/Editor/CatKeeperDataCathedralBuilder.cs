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
    /// CatKeeperDataCathedralBuilder — Automated World Builder for Sector 03: The Data Cathedral.
    /// Builds procedural cyber-gothic PBR textures, obsidian mirror materials, holographic data pillars,
    /// a mobile-optimized real-time Reflection Probe (enabling Shadow Strider reflection detection),
    /// and fulfills the Multi-Map Scalability contract (Pedestal, SpawnPoints, LimboRescue, NavMeshSurface).
    /// </summary>
    public static class CatKeeperDataCathedralBuilder
    {
        private const string TexPath = "Assets/Textures/Cathedral/";
        private const string MatPath = "Assets/Materials/Cathedral/";
        private const string ScenePath = "Assets/Scenes/Map03_DataCathedral.unity";

        [MenuItem("Tools/CatKeeper/Build Data Cathedral Scene (Map 3)", priority = 12)]
        [MenuItem("CatKeeper/Build Data Cathedral Scene (Map 3)", priority = 12)]
        public static void BuildDataCathedralMap()
        {
            EnsureTagsExist("Pedestal", "SpawnPoint", "ArenaLimboRescue", "Player", "Cat");
            EnsureDirectories();
            GenerateTextures();
            CreateMaterials();
            AssembleCathedralScene();
            RegisterSceneInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Debug.Log("<color=cyan>[CatKeeperDataCathedralBuilder]</color> ⛪ Setor 03: Catedral de Dados construído com sucesso em " + ScenePath + "!");
        }

        public static void EnsureTagsExist(params string[] tags)
        {
            var tagManagerObj = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerObj == null || tagManagerObj.Length == 0) return;

            var tagManager = new SerializedObject(tagManagerObj[0]);
            var tagsProp = tagManager.FindProperty("tags");
            if (tagsProp == null) return;

            bool modified = false;
            foreach (var tag in tags)
            {
                bool exists = false;
                for (int i = 0; i < tagsProp.arraySize; i++)
                {
                    if (tagsProp.GetArrayElementAtIndex(i).stringValue.Equals(tag))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                    tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
                    modified = true;
                    Debug.Log($"<color=yellow>[TagManager]</color> Programmatically registered tag: '{tag}'");
                }
            }

            if (modified)
            {
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }
        }

        private static void EnsureDirectories()
        {
            string[] dirs = {
                "Assets/Textures",
                "Assets/Textures/Cathedral",
                "Assets/Materials",
                "Assets/Materials/Cathedral",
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

            // 1. Mirrored Obsidian Floor with Neon Data Grid
            Texture2D floorTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isGrid = (x % 64 < 2) || (y % 64 < 2);
                    bool isSubGrid = (x % 16 < 1) || (y % 16 < 1);
                    float baseTone = 0.035f + Random.Range(0f, 0.015f);

                    if (isGrid)
                        floorTex.SetPixel(x, y, new Color(0.1f, 0.75f, 0.95f, 1f));
                    else if (isSubGrid)
                        floorTex.SetPixel(x, y, new Color(0.04f, 0.15f, 0.22f, 1f));
                    else
                        floorTex.SetPixel(x, y, new Color(baseTone, baseTone * 1.1f, baseTone * 1.35f, 1f));
                }
            }
            floorTex.Apply();
            SaveTexturePng(floorTex, TexPath + "T_Cathedral_Floor_Albedo.png");

            // 2. Gothic Pillar Cyber Code Texture
            Texture2D pillarTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float noise = Mathf.PerlinNoise(x * 0.08f, y * 0.18f);
                    bool isConduit = (x > 230 && x < 282);
                    if (isConduit)
                    {
                        float pulse = Mathf.Sin(y * 0.1f) * 0.5f + 0.5f;
                        pillarTex.SetPixel(x, y, new Color(0.1f * pulse, 0.85f * pulse, 1.0f * pulse, 1f));
                    }
                    else
                    {
                        float stone = 0.08f + noise * 0.05f;
                        pillarTex.SetPixel(x, y, new Color(stone, stone, stone * 1.1f, 1f));
                    }
                }
            }
            pillarTex.Apply();
            SaveTexturePng(pillarTex, TexPath + "T_Cathedral_Pillar_Albedo.png");

            // 3. Stained Glass Hologram Window
            Texture2D windowTex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                    float angle = Mathf.Atan2(y - center.y, x - center.x);
                    float petals = Mathf.Sin(angle * 8f);

                    if (dist < 0.95f)
                    {
                        Color c = Color.Lerp(new Color(0.1f, 0.9f, 1f, 0.85f), new Color(0.95f, 0.15f, 0.85f, 0.9f), Mathf.Abs(petals));
                        if (dist > 0.88f || Mathf.Abs(petals) < 0.08f) c = new Color(1f, 0.9f, 0.3f, 1f);
                        windowTex.SetPixel(x, y, c);
                    }
                    else
                    {
                        windowTex.SetPixel(x, y, new Color(0.02f, 0.02f, 0.04f, 1f));
                    }
                }
            }
            windowTex.Apply();
            SaveTexturePng(windowTex, TexPath + "T_Cathedral_HoloWindow.png");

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

            // 1. Mirror Floor Material (Obsidian / Black Marble)
            Material matFloor = new Material(urpLit);
            matFloor.name = "M_Cathedral_MirrorFloor";
            Texture2D floorAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Cathedral_Floor_Albedo.png");
            if (floorAlbedo != null) matFloor.SetTexture("_BaseMap", floorAlbedo);
            matFloor.SetFloat("_Smoothness", 0.96f);
            matFloor.SetFloat("_Metallic", 0.18f);
            matFloor.SetColor("_BaseColor", new Color(0.9f, 0.95f, 1f, 1f));
            AssetDatabase.CreateAsset(matFloor, MatPath + "M_Cathedral_MirrorFloor.mat");

            // 2. Pillar Material (Dark Cyber-Stone with Emission)
            Material matPillar = new Material(urpLit);
            matPillar.name = "M_Cathedral_Pillar";
            Texture2D pillarAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Cathedral_Pillar_Albedo.png");
            if (pillarAlbedo != null)
            {
                matPillar.SetTexture("_BaseMap", pillarAlbedo);
                matPillar.SetTexture("_EmissionMap", pillarAlbedo);
                matPillar.EnableKeyword("_EMISSION");
                matPillar.SetColor("_EmissionColor", new Color(0.1f, 0.7f, 1.2f) * 1.5f);
            }
            matPillar.SetFloat("_Smoothness", 0.45f);
            matPillar.SetFloat("_Metallic", 0.65f);
            AssetDatabase.CreateAsset(matPillar, MatPath + "M_Cathedral_Pillar.mat");

            // 3. Holographic Stained Glass
            Material matWindow = new Material(urpLit);
            matWindow.name = "M_Cathedral_HoloWindow";
            Texture2D windowAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Cathedral_HoloWindow.png");
            if (windowAlbedo != null)
            {
                matWindow.SetTexture("_BaseMap", windowAlbedo);
                matWindow.SetTexture("_EmissionMap", windowAlbedo);
                matWindow.EnableKeyword("_EMISSION");
                matWindow.SetColor("_EmissionColor", new Color(0.8f, 0.2f, 1.4f) * 2.2f);
            }
            matWindow.SetFloat("_Smoothness", 0.90f);
            matWindow.SetFloat("_Metallic", 0.1f);
            AssetDatabase.CreateAsset(matWindow, MatPath + "M_Cathedral_HoloWindow.mat");

            // 4. Altar Pedestal Trim
            Material matAltar = new Material(urpLit);
            matAltar.name = "M_Cathedral_Altar";
            matAltar.SetColor("_BaseColor", new Color(0.04f, 0.05f, 0.08f, 1f));
            matAltar.EnableKeyword("_EMISSION");
            matAltar.SetColor("_EmissionColor", new Color(0.2f, 0.95f, 1f) * 2.0f);
            matAltar.SetFloat("_Smoothness", 0.85f);
            matAltar.SetFloat("_Metallic", 0.85f);
            AssetDatabase.CreateAsset(matAltar, MatPath + "M_Cathedral_Altar.mat");
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 3. ASSEMBLE SCENE GEOMETRY & ARCHITECTURE
        // ══════════════════════════════════════════════════════════════════════════
        private static void AssembleCathedralScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Material matFloor = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Cathedral_MirrorFloor.mat");
            Material matPillar = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Cathedral_Pillar.mat");
            Material matWindow = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Cathedral_HoloWindow.mat");
            Material matAltar = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Cathedral_Altar.mat");

            GameObject root = new GameObject("Cathedral_Environment");

            // ── Floor (Grand Mirrored Nave) ──────────────────────────────────
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Cathedral_MirrorFloor";
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(32f, 1f, 44f);
            if (matFloor != null) floor.GetComponent<Renderer>().sharedMaterial = matFloor;

            // ── Mobile Reflection Probe ───────────────────────────────────────
            GameObject probeObj = new GameObject("Cathedral_MobileReflectionProbe");
            probeObj.transform.SetParent(root.transform);
            probeObj.transform.position = new Vector3(0f, 0.6f, 0f);
            ReflectionProbe probe = probeObj.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = new Vector3(34f, 16f, 46f);
            probe.boxProjection = true;
            probe.intensity = 1.15f;

            // ── Outer Walls ──────────────────────────────────────────────────
            CreateWall(root.transform, "Wall_North", new Vector3(0f, 6f, 22f), new Vector3(32f, 12f, 1.2f), matPillar);
            CreateWall(root.transform, "Wall_South", new Vector3(0f, 6f, -22f), new Vector3(32f, 12f, 1.2f), matPillar);
            CreateWall(root.transform, "Wall_East", new Vector3(16f, 6f, 0f), new Vector3(1.2f, 12f, 44f), matPillar);
            CreateWall(root.transform, "Wall_West", new Vector3(-16f, 6f, 0f), new Vector3(1.2f, 12f, 44f), matPillar);

            // ── Colossal Stained Glass Hologram Window ───────────────────────
            GameObject roseWindow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            roseWindow.name = "Hologram_RoseWindow_North";
            roseWindow.transform.SetParent(root.transform);
            roseWindow.transform.position = new Vector3(0f, 7.5f, 21.2f);
            roseWindow.transform.localScale = new Vector3(14f, 14f, 1f);
            roseWindow.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            if (matWindow != null) roseWindow.GetComponent<Renderer>().sharedMaterial = matWindow;

            // ── Gothic Data Pillars (Aisle arcade) ───────────────────────────
            float[] pillarZ = { -14f, -7f, 0f, 7f, 14f };
            foreach (float z in pillarZ)
            {
                CreatePillar(root.transform, $"Pillar_Left_{z}", new Vector3(-8.5f, 5.5f, z), matPillar);
                CreatePillar(root.transform, $"Pillar_Right_{z}", new Vector3(8.5f, 5.5f, z), matPillar);
            }

            // ── Raised Altar for Pedestal ────────────────────────────────────
            GameObject altarBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
            altarBase.name = "Cathedral_AltarDais";
            altarBase.transform.SetParent(root.transform);
            altarBase.transform.position = new Vector3(0f, 0.25f, 12f);
            altarBase.transform.localScale = new Vector3(9f, 0.5f, 9f);
            if (matAltar != null) altarBase.GetComponent<Renderer>().sharedMaterial = matAltar;

            // ── Pedestal & Altar Altar ───────────────────────────────────────
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.tag = "Pedestal";
            pedestal.transform.position = new Vector3(0f, 1.0f, 12f);
            pedestal.transform.localScale = new Vector3(2.4f, 0.6f, 2.4f);
            if (matAltar != null) pedestal.GetComponent<Renderer>().sharedMaterial = matAltar;

            // ── Spawn Points (Infiltration Gates) ─────────────────────────────
            GameObject spawnsParent = new GameObject("[SpawnPoints]");
            CreateSpawnPoint(spawnsParent.transform, "Spawn_North_Apse", new Vector3(0f, 0.5f, 19.5f));
            CreateSpawnPoint(spawnsParent.transform, "Spawn_South_Narthex", new Vector3(0f, 0.5f, -19.5f));
            CreateSpawnPoint(spawnsParent.transform, "Spawn_East_Transept", new Vector3(13.5f, 0.5f, 0f));
            CreateSpawnPoint(spawnsParent.transform, "Spawn_West_Transept", new Vector3(-13.5f, 0.5f, 0f));

            // ── Limbo Rescue ─────────────────────────────────────────────────
            GameObject limboObj = new GameObject("[[SafetyNet_LimboRescue]]");
            limboObj.tag = "ArenaLimboRescue";
            limboObj.transform.position = new Vector3(0f, -4f, 0f);
            var limbo = limboObj.AddComponent<ArenaLimboRescue>();
            var limboCol = limboObj.AddComponent<BoxCollider>();
            limboCol.isTrigger = true;
            limboCol.size = new Vector3(80f, 4f, 80f);

            // ── Mobile Lighting Budget ───────────────────────────────────────
            GameObject dirLightGo = new GameObject("Directional Light");
            Light dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.85f, 0.92f, 1.0f);
            dirLight.intensity = 1.15f;
            dirLight.transform.rotation = Quaternion.Euler(54f, -28f, 0f);
            dirLight.shadows = LightShadows.Hard;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.08f, 0.12f);

            // ── Instantiate Player, Cat & Core Prefabs from SampleScene ──────
            InstantiateCoreGameplayObjects(pedestal.transform);

            // ── NavMeshSurface (Unity 6 Navigation) ───────────────────────────
            var navSurface = root.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navSurface.BuildNavMesh();

            // ── Save Scene ───────────────────────────────────────────────────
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

        private static void CreatePillar(Transform parent, string name, Vector3 pos, Material mat)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = name;
            pillar.transform.SetParent(parent);
            pillar.transform.position = pos;
            pillar.transform.localScale = new Vector3(1.8f, 5.5f, 1.8f);
            if (mat != null) pillar.GetComponent<Renderer>().sharedMaterial = mat;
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
            // Try loading prefabs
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

            // GameContext + Core Managers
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

            // Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraFeedbackController>();
            camGo.AddComponent<CameraFollow>();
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

