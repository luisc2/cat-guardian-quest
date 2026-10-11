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
    /// CatKeeperReactorEnvironmentBuilder — Automated World Builder for Sector 02: The Quantum Reactor Core.
    /// Builds procedural PBR textures, industrial URP materials, scene geometry, and wires
    /// the Multi-Map Scalability plug-and-play contract (Pedestal, SpawnPoints, LimboRescue, NavMeshSurface).
    /// </summary>
    public static class CatKeeperReactorEnvironmentBuilder
    {
        private const string TexPath = "Assets/Textures/Reactor/";
        private const string MatPath = "Assets/Materials/Reactor/";
        private const string ScenePath = "Assets/Scenes/Map02_ReactorCore.unity";

        [MenuItem("Tools/CatKeeper/Build Reactor Core Scene (Map 2)", priority = 11)]
        [MenuItem("CatKeeper/Build Reactor Core Scene (Map 2)", priority = 11)]
        public static void BuildFullReactorMap()
        {
            EnsureDirectories();
            GenerateTextures();
            CreateMaterials();
            AssembleReactorScene();
            RegisterSceneInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Debug.Log("<color=orange>[CatKeeperReactorEnvironmentBuilder]</color> ⚡ Setor 02: Reator de Fusão Quântica construído com sucesso em " + ScenePath + "!");
        }

        private static void EnsureDirectories()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
            if (!AssetDatabase.IsValidFolder("Assets/Textures/Reactor")) AssetDatabase.CreateFolder("Assets/Textures", "Reactor");
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Reactor")) AssetDatabase.CreateFolder("Assets/Materials", "Reactor");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 1. TEXTURE GENERATION (Procedural Industrial PBR Maps)
        // ══════════════════════════════════════════════════════════════════════════
        public static void GenerateTextures()
        {
            GenerateFloorTextures();
            GenerateWallTextures();
            GenerateCoreEmissionTexture();
            GenerateHazardStripeTexture();
            AssetDatabase.Refresh();
        }

        private static void GenerateFloorTextures()
        {
            int size = 512;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D mask = new Texture2D(size, size, TextureFormat.RGBA32, true);

            int tileSize = size / 4;
            int seamWidth = 10;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int localX = x % tileSize;
                    int localY = y % tileSize;
                    bool isSeam = localX < seamWidth || localY < seamWidth || localX >= tileSize - seamWidth || localY >= tileSize - seamWidth;

                    // Diamond plate / grate pattern
                    bool isTread = ((localX / 8 + localY / 8) % 2 == 0) && (localX % 8 > 2 && localY % 8 > 2);

                    Color col = new Color(0.12f, 0.13f, 0.15f);
                    float metallic = 0.75f;
                    float smoothness = 0.42f;

                    if (isSeam)
                    {
                        col = new Color(0.04f, 0.04f, 0.05f);
                        metallic = 0.2f;
                        smoothness = 0.1f;
                    }
                    else if (isTread)
                    {
                        col = new Color(0.22f, 0.24f, 0.28f);
                        metallic = 0.90f;
                        smoothness = 0.65f;
                    }

                    albedo.SetPixel(x, y, col);
                    mask.SetPixel(x, y, new Color(metallic, 0.5f, 0f, smoothness));
                    normal.SetPixel(x, y, isSeam ? new Color(0.5f, 0.5f, 1f) : new Color(0.48f, 0.52f, 1f));
                }
            }

            SaveTexture(albedo, TexPath + "T_Reactor_Floor_Albedo.png", false);
            SaveTexture(normal, TexPath + "T_Reactor_Floor_Normal.png", true);
            SaveTexture(mask, TexPath + "T_Reactor_Floor_Mask.png", false);
        }

        private static void GenerateWallTextures()
        {
            int size = 512;
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isRib = (x % 32 < 6);
                    Color col = isRib ? new Color(0.08f, 0.09f, 0.11f) : new Color(0.15f, 0.16f, 0.18f);

                    // Lower orange warning strip
                    if (y < 45)
                    {
                        col = new Color(0.85f, 0.35f, 0.05f);
                    }

                    albedo.SetPixel(x, y, col);
                    normal.SetPixel(x, y, isRib ? new Color(0.6f, 0.5f, 1f) : new Color(0.5f, 0.5f, 1f));
                }
            }

            SaveTexture(albedo, TexPath + "T_Reactor_Wall_Albedo.png", false);
            SaveTexture(normal, TexPath + "T_Reactor_Wall_Normal.png", true);
        }

        private static void GenerateCoreEmissionTexture()
        {
            int size = 256;
            Texture2D emit = new Texture2D(size, size, TextureFormat.RGBA32, true);

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float ring1 = Mathf.Abs(dist - maxR * 0.7f);
                    float ring2 = Mathf.Abs(dist - maxR * 0.35f);

                    Color col = Color.black;
                    if (dist < maxR)
                    {
                        float intensity = 1.0f - (dist / maxR);
                        col = new Color(1.0f * intensity, 0.45f * intensity, 0.05f * intensity, 1.0f);

                        if (ring1 < 6.0f) col = new Color(1.5f, 0.8f, 0.2f, 1.0f);
                        if (ring2 < 4.0f) col = new Color(1.8f, 0.95f, 0.4f, 1.0f);
                    }

                    emit.SetPixel(x, y, col);
                }
            }

            SaveTexture(emit, TexPath + "T_Reactor_Core_Emission.png", false);
        }

        private static void GenerateHazardStripeTexture()
        {
            int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int diag = (x + y) / 20;
                    Color c = (diag % 2 == 0) ? new Color(0.95f, 0.45f, 0.05f) : new Color(0.08f, 0.08f, 0.09f);
                    tex.SetPixel(x, y, c);
                }
            }

            SaveTexture(tex, TexPath + "T_Reactor_Hazard_Stripe.png", false);
        }

        private static void SaveTexture(Texture2D tex, string path, bool isNormal)
        {
            tex.Apply();
            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !isNormal;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 2. MATERIALS GENERATION
        // ══════════════════════════════════════════════════════════════════════════
        public static void CreateMaterials()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            // 1. Floor
            Material matFloor = GetOrCreateMaterial(MatPath + "M_Reactor_Floor.mat", litShader);
            matFloor.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Reactor_Floor_Albedo.png"));
            matFloor.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Reactor_Floor_Normal.png"));
            matFloor.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Reactor_Floor_Mask.png"));
            matFloor.EnableKeyword("_NORMALMAP");
            matFloor.EnableKeyword("_METALLICSPECGLOSSMAP");
            matFloor.SetTextureScale("_BaseMap", new Vector2(8f, 8f));
            matFloor.SetTextureScale("_BumpMap", new Vector2(8f, 8f));
            matFloor.SetTextureScale("_MetallicGlossMap", new Vector2(8f, 8f));
            EditorUtility.SetDirty(matFloor);

            // 2. Walls
            Material matWall = GetOrCreateMaterial(MatPath + "M_Reactor_Wall.mat", litShader);
            matWall.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Reactor_Wall_Albedo.png"));
            matWall.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Reactor_Wall_Normal.png"));
            matWall.EnableKeyword("_NORMALMAP");
            matWall.SetFloat("_Metallic", 0.65f);
            matWall.SetFloat("_Smoothness", 0.40f);
            matWall.SetTextureScale("_BaseMap", new Vector2(6f, 1f));
            matWall.SetTextureScale("_BumpMap", new Vector2(6f, 1f));
            EditorUtility.SetDirty(matWall);

            // 3. Reactor Core Altar
            Material matCore = GetOrCreateMaterial(MatPath + "M_Reactor_Core.mat", litShader);
            matCore.SetColor("_BaseColor", new Color(0.1f, 0.1f, 0.12f));
            matCore.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Reactor_Core_Emission.png"));
            matCore.SetColor("_EmissionColor", new Color(1.8f, 0.75f, 0.1f, 1f));
            matCore.EnableKeyword("_EMISSION");
            matCore.SetFloat("_Metallic", 0.85f);
            matCore.SetFloat("_Smoothness", 0.75f);
            EditorUtility.SetDirty(matCore);

            // 4. Molten Conduit
            Material matConduit = GetOrCreateMaterial(MatPath + "M_Reactor_Conduit.mat", litShader);
            matConduit.SetColor("_BaseColor", new Color(1f, 0.45f, 0.05f));
            matConduit.SetColor("_EmissionColor", new Color(2.5f, 0.95f, 0.15f, 1f));
            matConduit.EnableKeyword("_EMISSION");
            matConduit.SetFloat("_Metallic", 0.2f);
            matConduit.SetFloat("_Smoothness", 0.9f);
            EditorUtility.SetDirty(matConduit);

            // 5. Hazard Stripe
            Material matHazard = GetOrCreateMaterial(MatPath + "M_Reactor_Hazard.mat", litShader);
            matHazard.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath + "T_Reactor_Hazard_Stripe.png"));
            matHazard.SetFloat("_Metallic", 0.4f);
            matHazard.SetFloat("_Smoothness", 0.35f);
            matHazard.SetTextureScale("_BaseMap", new Vector2(6f, 1f));
            EditorUtility.SetDirty(matHazard);

            // 6. Amber Warning Light
            Material matAmber = GetOrCreateMaterial(MatPath + "M_Reactor_AmberLight.mat", litShader);
            matAmber.SetColor("_BaseColor", new Color(0.9f, 0.5f, 0.05f));
            matAmber.SetColor("_EmissionColor", new Color(3.5f, 1.6f, 0.2f, 1f));
            matAmber.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(matAmber);
        }

        private static Material GetOrCreateMaterial(string path, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        // ══════════════════════════════════════════════════════════════════════════
        // 3. SCENE ASSEMBLY (Map02_ReactorCore)
        // ══════════════════════════════════════════════════════════════════════════
        public static void AssembleReactorScene()
        {
            // Open Map02_ReactorCore scene
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Remove legacy Map_SilentCity if present
            GameObject oldMap = GameObject.Find("Map_SilentCity");
            if (oldMap != null) Object.DestroyImmediate(oldMap);

            GameObject existingReactor = GameObject.Find("Map_ReactorCore");
            if (existingReactor != null) Object.DestroyImmediate(existingReactor);

            Material matFloor = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Reactor_Floor.mat");
            Material matWall = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Reactor_Wall.mat");
            Material matCore = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Reactor_Core.mat");
            Material matConduit = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Reactor_Conduit.mat");
            Material matHazard = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Reactor_Hazard.mat");
            Material matAmber = AssetDatabase.LoadAssetAtPath<Material>(MatPath + "M_Reactor_AmberLight.mat");

            GameObject root = new GameObject("Map_ReactorCore");

            // 1. Arena Floor (32m x 32m)
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ReactorFloor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(32f, 1f, 32f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = matFloor;

            // 2. Perimeter Containment Walls
            // North (5m)
            CreateWall(root.transform, "Wall_North", new Vector3(0f, 2.5f, 16f), new Vector3(32f, 5f, 1f), matWall, matHazard);
            // East (5m)
            CreateWall(root.transform, "Wall_East", new Vector3(16f, 2.5f, 0f), new Vector3(1f, 5f, 32f), matWall, matHazard);
            // West (5m)
            CreateWall(root.transform, "Wall_West", new Vector3(-16f, 2.5f, 0f), new Vector3(1f, 5f, 32f), matWall, matHazard);
            // South (1.8m — Low wall preserving camera sightline)
            CreateWall(root.transform, "Wall_South", new Vector3(0f, 0.9f, -16f), new Vector3(32f, 1.8f, 1f), matWall, matHazard);

            // 3. Central Reactor Core Dais (The Pedestal Altar)
            GameObject pedestal = BuildReactorCorePedestal(root.transform, matCore, matConduit, matHazard);

            // 4. Molten Plasma Conduits converging to center
            BuildPlasmaConduits(root.transform, matConduit, matHazard);

            // 5. 4 High-Voltage Transformer Obstacles (Cover Blocks)
            BuildTransformerObstacles(root.transform, matWall, matHazard, matAmber);

            // 6. 4 Infiltration Spawn Anchors (Tag: SpawnPoint)
            Transform[] spawnAnchors = BuildSpawnPoints(root.transform);

            // 7. Lighting & Strobe Atmosphere
            SetupReactorLighting(root.transform, matAmber);

            // 8. ArenaLimboRescue Safety Net
            SetupLimboRescue(root.transform, pedestal.transform);

            // 9. NavMeshSurface
            NavMeshSurface navMesh = root.AddComponent<NavMeshSurface>();
            navMesh.collectObjects = CollectObjects.All;
            navMesh.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            navMesh.BuildNavMesh();

            // 10. Wire Gameplay Managers
            WireManagers(spawnAnchors, pedestal.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector3 scale, Material wallMat, Material hazardMat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent, false);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            // Base hazard trim
            GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trim.name = "Trim";
            trim.transform.SetParent(wall.transform, false);
            trim.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            trim.transform.localScale = new Vector3(1.01f, 0.2f, 1.05f);
            trim.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;
        }

        private static GameObject BuildReactorCorePedestal(Transform parent, Material coreMat, Material conduitMat, Material hazardMat)
        {
            GameObject pedestal = new GameObject("Pedestal");
            pedestal.tag = "Pedestal";
            pedestal.transform.SetParent(parent, false);
            pedestal.transform.position = new Vector3(0f, 0.5f, 0f);

            // Raised platform base
            GameObject baseDais = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDais.name = "CoreDais";
            baseDais.transform.SetParent(pedestal.transform, false);
            baseDais.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            baseDais.transform.localScale = new Vector3(4.8f, 0.35f, 4.8f);
            baseDais.GetComponent<MeshRenderer>().sharedMaterial = coreMat;

            // Glowing reactor core center
            GameObject coreRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coreRing.name = "CoreRing";
            coreRing.transform.SetParent(pedestal.transform, false);
            coreRing.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            coreRing.transform.localScale = new Vector3(2.4f, 0.25f, 2.4f);
            coreRing.GetComponent<MeshRenderer>().sharedMaterial = conduitMat;

            // Altar pedestal pillar
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "CatRestPillar";
            pillar.transform.SetParent(pedestal.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            pillar.transform.localScale = new Vector3(0.9f, 0.6f, 0.9f);
            pillar.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;

            // Core Light
            GameObject lightObj = new GameObject("ReactorCoreLight");
            lightObj.transform.SetParent(pedestal.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.1f);
            l.intensity = 4.5f;
            l.range = 8.0f;
            l.shadows = LightShadows.Soft;

            return pedestal;
        }

        private static void BuildPlasmaConduits(Transform parent, Material conduitMat, Material hazardMat)
        {
            GameObject conduitGroup = new GameObject("PlasmaConduits");
            conduitGroup.transform.SetParent(parent, false);

            Vector3[] conduitDirs = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };

            foreach (var dir in conduitDirs)
            {
                Vector3 center = dir * 8.5f;
                Vector3 scale = (dir.z != 0) ? new Vector3(1.2f, 0.08f, 12f) : new Vector3(12f, 0.08f, 1.2f);

                GameObject conduit = GameObject.CreatePrimitive(PrimitiveType.Cube);
                conduit.name = "Conduit_" + dir;
                conduit.transform.SetParent(conduitGroup.transform, false);
                conduit.transform.position = new Vector3(center.x, 0.04f, center.z);
                conduit.transform.localScale = scale;
                conduit.GetComponent<MeshRenderer>().sharedMaterial = conduitMat;

                // Borders
                GameObject borderA = GameObject.CreatePrimitive(PrimitiveType.Cube);
                borderA.transform.SetParent(conduit.transform, false);
                borderA.transform.localPosition = new Vector3(0.55f, 0.2f, 0f);
                borderA.transform.localScale = new Vector3(0.15f, 1.2f, 1f);
                borderA.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;

                GameObject borderB = GameObject.CreatePrimitive(PrimitiveType.Cube);
                borderB.transform.SetParent(conduit.transform, false);
                borderB.transform.localPosition = new Vector3(-0.55f, 0.2f, 0f);
                borderB.transform.localScale = new Vector3(0.15f, 1.2f, 1f);
                borderB.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;
            }
        }

        private static void BuildTransformerObstacles(Transform parent, Material wallMat, Material hazardMat, Material amberMat)
        {
            GameObject group = new GameObject("TransformerObstacles");
            group.transform.SetParent(parent, false);

            Vector2[] corners = { new Vector2(-7.5f, 7.5f), new Vector2(7.5f, 7.5f), new Vector2(-7.5f, -7.5f), new Vector2(7.5f, -7.5f) };

            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 pos = new Vector3(corners[i].x, 1.5f, corners[i].y);
                GameObject t = GameObject.CreatePrimitive(PrimitiveType.Cube);
                t.name = "Transformer_" + (i + 1);
                t.transform.SetParent(group.transform, false);
                t.transform.position = pos;
                t.transform.localScale = new Vector3(3.5f, 3.0f, 3.5f);
                t.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

                // Hazard belt
                GameObject belt = GameObject.CreatePrimitive(PrimitiveType.Cube);
                belt.transform.SetParent(t.transform, false);
                belt.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                belt.transform.localScale = new Vector3(1.02f, 0.25f, 1.02f);
                belt.GetComponent<MeshRenderer>().sharedMaterial = hazardMat;

                // Strobe indicator on top
                GameObject strobe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                strobe.transform.SetParent(t.transform, false);
                strobe.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                strobe.transform.localScale = new Vector3(0.25f, 0.15f, 0.25f);
                strobe.GetComponent<MeshRenderer>().sharedMaterial = amberMat;

                // Amber Light
                GameObject lightObj = new GameObject("StrobeLight");
                lightObj.transform.SetParent(t.transform, false);
                lightObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                Light l = lightObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.6f, 0.1f);
                l.intensity = 2.2f;
                l.range = 5.5f;
                lightObj.AddComponent<FlickeringLabLight>();
            }
        }

        private static Transform[] BuildSpawnPoints(Transform parent)
        {
            GameObject group = new GameObject("SpawnPoints");
            group.transform.SetParent(parent, false);

            (string name, Vector3 pos)[] spawns = {
                ("Spawn_North_Vent",    new Vector3(0f, 0f, 13.5f)),
                ("Spawn_South_Docks",   new Vector3(0f, 0f, -13.5f)),
                ("Spawn_East_Turbine",  new Vector3(13.5f, 0f, 0f)),
                ("Spawn_West_Conduit",  new Vector3(-13.5f, 0f, 0f))
            };

            Transform[] anchors = new Transform[spawns.Length];

            for (int i = 0; i < spawns.Length; i++)
            {
                GameObject sp = new GameObject(spawns[i].name);
                sp.tag = "SpawnPoint";
                sp.transform.SetParent(group.transform, false);
                sp.transform.position = spawns[i].pos;
                anchors[i] = sp.transform;
            }

            return anchors;
        }

        private static void SetupReactorLighting(Transform parent, Material amberMat)
        {
            GameObject lightsGroup = new GameObject("ReactorAtmosphere");
            lightsGroup.transform.SetParent(parent, false);

            // Overhead Industrial Floodlights
            Vector3[] floodlightPositions = { new Vector3(-8f, 5.5f, 0f), new Vector3(8f, 5.5f, 0f), new Vector3(0f, 5.5f, 8f), new Vector3(0f, 5.5f, -8f) };

            for (int i = 0; i < floodlightPositions.Length; i++)
            {
                GameObject flood = new GameObject("Floodlight_" + (i + 1));
                flood.transform.SetParent(lightsGroup.transform, false);
                flood.transform.position = floodlightPositions[i];
                flood.transform.rotation = Quaternion.Euler(65f, i * 90f, 0f);

                Light l = flood.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = new Color(1f, 0.85f, 0.7f);
                l.intensity = 5.0f;
                l.range = 14f;
                l.spotAngle = 60f;
                l.shadows = LightShadows.Soft;
            }
        }

        private static void SetupLimboRescue(Transform parent, Transform pedestalTrans)
        {
            GameObject limbo = GameObject.Find("ArenaLimboRescue");
            if (limbo == null)
            {
                limbo = new GameObject("ArenaLimboRescue");
            }

            limbo.transform.position = new Vector3(0f, -5.0f, 0f);
            BoxCollider col = limbo.GetComponent<BoxCollider>();
            if (col == null) col = limbo.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(50f, 4f, 50f);

            var rescue = limbo.GetComponent<ArenaLimboRescue>();
            if (rescue == null) rescue = limbo.AddComponent<ArenaLimboRescue>();

            // Set safe respawn anchors
            SetPrivateField(rescue, "_safePlayerPosition", new Vector3(0f, 1f, -6f));
            SetPrivateField(rescue, "_safeCatPosition", new Vector3(0f, 1f, 0f));
            SetPrivateField(rescue, "_catRespawnAnchor", pedestalTrans);
        }

        private static void WireManagers(Transform[] spawnPoints, Transform pedestalAnchor)
        {
            // Wire WaveManager
            var waveMgr = Object.FindAnyObjectByType<WaveManager>();
            if (waveMgr != null)
            {
                var so = new SerializedObject(waveMgr);
                so.Update();

                var spProp = so.FindProperty("spawnPoints");
                spProp.ClearArray();
                spProp.arraySize = spawnPoints.Length;
                for (int i = 0; i < spawnPoints.Length; i++)
                {
                    spProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
                }

                so.ApplyModifiedProperties();
                Debug.Log($"<color=orange>[CatKeeperReactorEnvironmentBuilder]</color> WaveManager wired with {spawnPoints.Length} spawn points.");
            }

            // Wire CatSystem
            var catSys = Object.FindAnyObjectByType<CatSystem>();
            if (catSys != null)
            {
                var so = new SerializedObject(catSys);
                so.Update();

                var anchorProp = so.FindProperty("pedestalAnchor");
                if (anchorProp != null)
                {
                    anchorProp.objectReferenceValue = pedestalAnchor;
                }

                var startingCatProp = so.FindProperty("startingCatInScene");
                if (startingCatProp != null && startingCatProp.objectReferenceValue != null)
                {
                    GameObject startingCat = startingCatProp.objectReferenceValue as GameObject;
                    if (startingCat != null)
                    {
                        startingCat.transform.position = pedestalAnchor.position + Vector3.up * 0.7f;
                        startingCat.transform.rotation = Quaternion.identity;
                    }
                }
                else
                {
                    GameObject catObj = GameObject.FindGameObjectWithTag("Cat");
                    if (catObj != null)
                    {
                        catObj.transform.position = pedestalAnchor.position + Vector3.up * 0.7f;
                        catObj.transform.rotation = Quaternion.identity;
                    }
                }

                so.ApplyModifiedProperties();
                Debug.Log("<color=orange>[CatKeeperReactorEnvironmentBuilder]</color> CatSystem pedestalAnchor connected.");
            }

            // Reposition Player to safe start
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                player.transform.position = new Vector3(0f, 1f, -6f);
                player.transform.rotation = Quaternion.identity;
            }
        }

        private static void RegisterSceneInBuildSettings()
        {
            var originalScenes = EditorBuildSettings.scenes;
            bool alreadyInBuild = false;

            foreach (var s in originalScenes)
            {
                if (s.path == ScenePath)
                {
                    alreadyInBuild = true;
                    break;
                }
            }

            if (!alreadyInBuild)
            {
                var newScenes = new EditorBuildSettingsScene[originalScenes.Length + 1];
                originalScenes.CopyTo(newScenes, 0);
                newScenes[newScenes.Length - 1] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = newScenes;
                Debug.Log("<color=orange>[CatKeeperReactorEnvironmentBuilder]</color> Scene registered in EditorBuildSettings: " + ScenePath);
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }
    }
}

