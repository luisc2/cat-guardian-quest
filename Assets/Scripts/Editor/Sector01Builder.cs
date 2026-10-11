using UnityEngine;
using UnityEditor;
using Unity.AI.Navigation;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatKeeper.EditorScripts
{
    public static class Sector01Builder
    {
        [MenuItem("Tools/CatKeeper/Build Sector 01 Arena")]
        public static void BuildSector01()
        {
            GameObject existing = GameObject.Find("--- SECTOR_01_LABORATORY ---");
            if (existing != null) Undo.DestroyObjectImmediate(existing);

            GameObject sectorRoot = new GameObject("--- SECTOR_01_LABORATORY ---");
            Undo.RegisterCreatedObjectUndo(sectorRoot, "Build Sector 01");

            // Materiais Cyberpunk
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material floorMat = new Material(litShader) { color = new Color(0.05f, 0.08f, 0.12f) };
            floorMat.SetFloat("_Smoothness", 0.8f);

            Material wallMat = new Material(litShader) { color = new Color(0.1f, 0.12f, 0.18f) };
            
            Material pillarMat = new Material(litShader) { color = new Color(0.08f, 0.1f, 0.15f) };
            pillarMat.SetFloat("_Smoothness", 0.5f);

            Material neonCyan = new Material(litShader);
            neonCyan.color = new Color(0f, 0.95f, 1f);
            neonCyan.EnableKeyword("_EMISSION");
            neonCyan.SetColor("_EmissionColor", new Color(0f, 0.95f, 1f) * 2.5f);

            Material neonOrange = new Material(litShader);
            neonOrange.color = new Color(1f, 0.4f, 0f);
            neonOrange.EnableKeyword("_EMISSION");
            neonOrange.SetColor("_EmissionColor", new Color(1f, 0.4f, 0f) * 2f);

            // 1. CHÃO
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor_Arena";
            floor.transform.SetParent(sectorRoot.transform);
            floor.transform.position = new Vector3(0, -0.5f, 0);
            floor.transform.localScale = new Vector3(36f, 1f, 36f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;
            GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.ContributeGI);

            NavMeshSurface navSurface = sectorRoot.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;

            // 2. PAREDES DE CONTENÇÃO (Com detalhe Neon)
            GameObject wallsGroup = new GameObject("Environment_Walls");
            wallsGroup.transform.SetParent(sectorRoot.transform);

            CreateWall("Wall_North", new Vector3(0, 2f, 18.5f), new Vector3(38f, 5f, 1f), wallMat, wallsGroup);
            CreateWall("Wall_South", new Vector3(0, 2f, -18.5f), new Vector3(38f, 5f, 1f), wallMat, wallsGroup);
            CreateWall("Wall_East", new Vector3(18.5f, 2f, 0), new Vector3(1f, 5f, 38f), wallMat, wallsGroup);
            CreateWall("Wall_West", new Vector3(-18.5f, 2f, 0), new Vector3(1f, 5f, 38f), wallMat, wallsGroup);

            // 3. PILARES INTERNOS
            GameObject pillarsGroup = new GameObject("Environment_Pillars");
            pillarsGroup.transform.SetParent(sectorRoot.transform);

            CreatePillar("Pillar_NW", new Vector3(-8f, 2f, 8f), pillarMat, neonOrange, pillarsGroup);
            CreatePillar("Pillar_NE", new Vector3(8f, 2f, 8f), pillarMat, neonOrange, pillarsGroup);
            CreatePillar("Pillar_SW", new Vector3(-8f, 2f, -8f), pillarMat, neonOrange, pillarsGroup);
            CreatePillar("Pillar_SE", new Vector3(8f, 2f, -8f), pillarMat, neonOrange, pillarsGroup);

            // 4. PEDESTAIS QUÂNTICOS
            GameObject pedestalsGroup = new GameObject("Cat_Pedestals_Network");
            pedestalsGroup.transform.SetParent(sectorRoot.transform);

            CreatePedestal("Pedestal_Alpha_Center", new Vector3(0f, 0.4f, 0f), neonCyan, pedestalsGroup);
            CreatePedestal("Pedestal_Beta_West", new Vector3(-10f, 0.4f, 0f), neonCyan, pedestalsGroup);
            CreatePedestal("Pedestal_Gamma_East", new Vector3(10f, 0.4f, 0f), neonCyan, pedestalsGroup);

            // 5. ENEMY SPAWN POINTS
            GameObject spawnGroup = new GameObject("Enemy_Spawn_Points");
            spawnGroup.transform.SetParent(sectorRoot.transform);

            System.Collections.Generic.List<Transform> spawnTransforms = new System.Collections.Generic.List<Transform>();
            spawnTransforms.Add(CreateSpawnPoint("SpawnPoint_01_NW", new Vector3(-14f, 0.5f, 14f), spawnGroup));
            spawnTransforms.Add(CreateSpawnPoint("SpawnPoint_02_NE", new Vector3(14f, 0.5f, 14f), spawnGroup));
            spawnTransforms.Add(CreateSpawnPoint("SpawnPoint_03_SW", new Vector3(-14f, 0.5f, -14f), spawnGroup));
            spawnTransforms.Add(CreateSpawnPoint("SpawnPoint_04_SE", new Vector3(14f, 0.5f, -14f), spawnGroup));

            WaveManager waveMgr = Object.FindFirstObjectByType<WaveManager>();
            if (waveMgr != null)
            {
                SerializedObject soWave = new SerializedObject(waveMgr);
                SerializedProperty spawnPointsProp = soWave.FindProperty("spawnPoints");
                if (spawnPointsProp != null && spawnPointsProp.isArray)
                {
                    spawnPointsProp.arraySize = spawnTransforms.Count;
                    for (int i = 0; i < spawnTransforms.Count; i++)
                        spawnPointsProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnTransforms[i];
                    soWave.ApplyModifiedProperties();
                }
            }

            // 6. LUZES E POST-PROCESSING (O SUCO!)
            GameObject ppGroup = new GameObject("Lighting_and_PP");
            ppGroup.transform.SetParent(sectorRoot.transform);

            Light dirLight = new GameObject("Directional_Moonlight").AddComponent<Light>();
            dirLight.transform.SetParent(ppGroup.transform);
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.3f, 0.5f, 0.8f);
            dirLight.intensity = 0.5f;
            dirLight.transform.rotation = Quaternion.Euler(50, -30, 0);

            // Volume URP para Bloom
            GameObject volumeObj = new GameObject("Global_PostProcessing");
            volumeObj.transform.SetParent(ppGroup.transform);
            Volume vol = volumeObj.AddComponent<Volume>();
            vol.isGlobal = true;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Bloom bloom = profile.Add<Bloom>();
            bloom.active = true;
            bloom.intensity.Override(1.5f);
            bloom.threshold.Override(0.8f);
            bloom.scatter.Override(0.7f);
            vol.profile = profile;

            // 7. SETUP DO PLAYER REAL E CAMERA
            GameObject playerStart = new GameObject("PLAYER_START_POINT");
            playerStart.transform.SetParent(sectorRoot.transform);
            playerStart.transform.position = new Vector3(0f, 0.5f, -5f);
            
            GameObject catStart = new GameObject("CAT_START_POINT");
            catStart.transform.SetParent(sectorRoot.transform);
            catStart.transform.position = new Vector3(0f, 0.6f, 0f);

            SetupRealPlayerAndCamera(playerStart.transform.position);

            // 8. BAKE NAVMESH
            navSurface.BuildNavMesh();
            Debug.Log("<color=#00e5ff>[CatKeeper]</color> Setor 01 (Laboratório Cyberpunk) reconstruído com Bloom e Iluminação!");

            Selection.activeGameObject = sectorRoot;
        }

        private static void CreateWall(string name, Vector3 pos, Vector3 scale, Material mat, GameObject parent)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = name;
            wall.transform.SetParent(parent.transform);
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<MeshRenderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(wall, StaticEditorFlags.ContributeGI);
        }

        private static void CreatePillar(string name, Vector3 pos, Material mat, Material neonMat, GameObject parent)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = name;
            pillar.transform.SetParent(parent.transform);
            pillar.transform.position = pos;
            pillar.transform.localScale = new Vector3(2.5f, 3f, 2.5f);
            pillar.GetComponent<MeshRenderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(pillar, StaticEditorFlags.ContributeGI);

            // Detalhe Neon
            GameObject neonRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            neonRing.name = "Neon_Ring";
            neonRing.transform.SetParent(pillar.transform);
            neonRing.transform.localPosition = new Vector3(0, 0.8f, 0);
            neonRing.transform.localScale = new Vector3(1.05f, 0.1f, 1.05f);
            neonRing.GetComponent<MeshRenderer>().sharedMaterial = neonMat;
            GameObject.DestroyImmediate(neonRing.GetComponent<Collider>());
        }

        private static void CreatePedestal(string name, Vector3 pos, Material neonMat, GameObject parent)
        {
            GameObject ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = name;
            ped.transform.SetParent(parent.transform);
            ped.transform.position = pos;
            ped.transform.localScale = new Vector3(2f, 0.4f, 2f);
            
            Material baseMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            baseMat.color = new Color(0.1f, 0.1f, 0.15f);
            ped.GetComponent<MeshRenderer>().sharedMaterial = baseMat;

            // Centro do Pedestal (Emissivo)
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "Quantum_Core";
            core.transform.SetParent(ped.transform);
            core.transform.localPosition = new Vector3(0, 0.5f, 0);
            core.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
            core.GetComponent<MeshRenderer>().sharedMaterial = neonMat;
            GameObject.DestroyImmediate(core.GetComponent<Collider>());

            // Lightpoint
            Light l = core.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = neonMat.GetColor("_EmissionColor");
            l.range = 5f;
            l.intensity = 2f;

            SphereCollider trigger = ped.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.2f;

            System.Type pedestalType = System.Type.GetType("CatKeeper.CatPedestal, Assembly-CSharp");
            if (pedestalType != null) ped.AddComponent(pedestalType);
        }

        private static Transform CreateSpawnPoint(string name, Vector3 pos, GameObject parent)
        {
            GameObject sp = new GameObject(name);
            sp.transform.SetParent(parent.transform);
            sp.transform.position = pos;
            return sp.transform;
        }

        private static void SetupRealPlayerAndCamera(Vector3 startPos)
        {
            // 1. Remove Player Fake
            GameObject fake = GameObject.Find("Player_ScreenshotTest");
            if (fake != null) GameObject.DestroyImmediate(fake);

            // 2. Instancia Player Real
            GameObject playerInst = GameObject.FindWithTag("Player");
            if (playerInst == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
                if (prefab != null)
                {
                    playerInst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    Debug.Log("[CatKeeper] Player.prefab instanciado na cena!");
                }
            }

            if (playerInst != null)
            {
                var cc = playerInst.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                playerInst.transform.position = startPos;
                if (cc != null) cc.enabled = true;
            }

            // 3. Configura Câmera
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0, 16f, -12f);
                cam.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.02f, 0.02f, 0.05f);

                // Configura CameraFollow para o Player
                System.Type followType = System.Type.GetType("CatKeeper.CameraFollow, Assembly-CSharp");
                if (followType != null)
                {
                    var follow = cam.GetComponent(followType);
                    if (follow == null) follow = cam.gameObject.AddComponent(followType);
                    
                    SerializedObject so = new SerializedObject(follow);
                    so.FindProperty("target").objectReferenceValue = playerInst != null ? playerInst.transform : null;
                    so.ApplyModifiedProperties();
                }
            }

            // 4. Posiciona Gato (CatSystem) no 0,0,0
            var catSys = Object.FindFirstObjectByType<CatKeeper.CatSystem>();
            if (catSys != null) catSys.transform.position = new Vector3(0, 0.6f, 0);
        }
    }
}
