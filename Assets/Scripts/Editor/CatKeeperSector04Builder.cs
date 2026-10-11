#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace CatKeeper.Editor
{
    public static class CatKeeperSector04Builder
    {
        [MenuItem("Tools/CatKeeper/Build Sector 04 (Orbital Graveyard)", false, 104)]
        public static void BuildSector04Scene()
        {
            // Root da Cena
            GameObject sectorRoot = new GameObject("Sector04_OrbitalGraveyard");
            Undo.RegisterCreatedObjectUndo(sectorRoot, "Build Sector 04");

            // Materiais Padrão
            Material metalMat = CreateOrGetMaterial("M_OrbitalMetal", new Color(0.15f, 0.16f, 0.2f), 0.7f);
            Material bridgeMat = CreateOrGetMaterial("M_HardLightBridge", new Color(0.1f, 0.8f, 1f, 0.4f), 0.2f, true);
            Material vacuumMat = CreateOrGetMaterial("M_VacuumBoundary", new Color(1f, 0.4f, 0.1f, 0.15f), 0f, true);

            // 1. As 3 Ilhas de Sucata
            Vector3[] islandCenters = new Vector3[]
            {
                new Vector3(0f, 0f, 0f),       // Ilha Central (Alpha)
                new Vector3(-24f, 0f, 16f),    // Ilha Oeste (Beta)
                new Vector3(24f, 0f, 16f)      // Ilha Leste (Gamma)
            };

            PedestalAnchor[] pedestals = new PedestalAnchor[3];

            for (int i = 0; i < islandCenters.Length; i++)
            {
                string islandName = i switch { 0 => "Island_Alpha_Center", 1 => "Island_Beta_West", _ => "Island_Gamma_East" };
                GameObject island = CreateIsland(islandName, islandCenters[i], metalMat, sectorRoot.transform);

                // Pedestal no centro da ilha
                GameObject pedestalObj = CreatePedestal($"Pedestal_{i + 1}", islandCenters[i] + Vector3.up * 0.5f, island.transform);
                pedestals[i] = pedestalObj.GetComponent<PedestalAnchor>();
            }

            // 2. Pontes de Energia entre as Ilhas
            CreateEnergyBridge("Bridge_Alpha_Beta", islandCenters[0], islandCenters[1], bridgeMat, sectorRoot.transform);
            CreateEnergyBridge("Bridge_Alpha_Gamma", islandCenters[0], islandCenters[2], bridgeMat, sectorRoot.transform);

            // 3. Rede de Pedestais (CatPedestalNetwork)
            GameObject networkObj = new GameObject("CatPedestalNetwork");
            networkObj.transform.SetParent(sectorRoot.transform);
            CatPedestalNetwork network = networkObj.AddComponent<CatPedestalNetwork>();
            
            // Atribui os pedestais via SerializedObject
            SerializedObject soNetwork = new SerializedObject(network);
            SerializedProperty pedestalsProp = soNetwork.FindProperty("_pedestals");
            pedestalsProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                pedestalsProp.GetArrayElementAtIndex(i).objectReferenceValue = pedestals[i];
            }
            soNetwork.ApplyModifiedProperties();

            // 4. Zona de Vácuo (Sector04VacuumZone)
            GameObject vacuumObj = new GameObject("Global_Vacuum_Zone");
            vacuumObj.transform.SetParent(sectorRoot.transform);
            BoxCollider vacuumCol = vacuumObj.AddComponent<BoxCollider>();
            vacuumCol.isTrigger = true;
            vacuumCol.size = new Vector3(90f, 20f, 90f);
            vacuumCol.center = new Vector3(0f, 5f, 10f);
            vacuumObj.AddComponent<Sector04VacuumZone>();

            // 5. Rede de Segurança (ArenaLimboRescue em Y = -5m)
            GameObject limboObj = new GameObject("ArenaLimboRescue");
            limboObj.transform.SetParent(sectorRoot.transform);
            limboObj.transform.position = new Vector3(0f, -5f, 0f);
            BoxCollider limboCol = limboObj.AddComponent<BoxCollider>();
            limboCol.isTrigger = true;
            limboCol.size = new Vector3(150f, 2f, 150f);
            limboObj.AddComponent<ArenaLimboRescue>();

            // 6. Configuração de Luz Ambiente Espacial (Preto & Âmbar)
            GameObject dirLight = new GameObject("Sun_OrbitalAmber");
            dirLight.transform.SetParent(sectorRoot.transform);
            Light lightComp = dirLight.AddComponent<Light>();
            lightComp.type = LightType.Directional;
            lightComp.color = new Color(1f, 0.75f, 0.45f);
            lightComp.intensity = 1.3f;
            dirLight.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            Selection.activeGameObject = sectorRoot;
            Debug.Log("<color=#00FFAA><b>[CatKeeper]</b> Setor 04 (Cemitério Orbital) construído com sucesso!</color>");
        }

        private static GameObject CreateIsland(string name, Vector3 pos, Material mat, Transform parent)
        {
            GameObject islandRoot = new GameObject(name);
            islandRoot.transform.SetParent(parent);
            islandRoot.transform.position = pos;

            // Chão Principal da Ilha (20x20m)
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor_Plaza";
            floor.transform.SetParent(islandRoot.transform);
            floor.transform.localPosition = Vector3.zero;
            floor.transform.localScale = new Vector3(18f, 1f, 18f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // NavMeshSurface para inimigos terrestres
            NavMeshSurface navMesh = islandRoot.AddComponent<NavMeshSurface>();
            navMesh.collectObjects = CollectObjects.Children;

            return islandRoot;
        }

        private static GameObject CreatePedestal(string name, Vector3 pos, Transform parent)
        {
            GameObject ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = name;
            ped.transform.SetParent(parent);
            ped.transform.position = pos;
            ped.transform.localScale = new Vector3(2.5f, 0.5f, 2.5f);

            PedestalAnchor anchor = ped.AddComponent<PedestalAnchor>();

            // Ponto de encaixe do Gato
            GameObject snap = new GameObject("CatSnapPoint");
            snap.transform.SetParent(ped.transform);
            snap.transform.localPosition = new Vector3(0f, 1.2f, 0f);

            return ped;
        }

        private static void CreateEnergyBridge(string name, Vector3 from, Vector3 to, Material mat, Transform parent)
        {
            GameObject bridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bridge.name = name;
            bridge.transform.SetParent(parent);

            Vector3 center = (from + to) * 0.5f;
            bridge.transform.position = center + Vector3.down * 0.2f;
            float dist = Vector3.Distance(from, to) - 14f; // Deixa o vão do abismo
            bridge.transform.localScale = new Vector3(3.5f, 0.2f, dist);
            bridge.transform.LookAt(to);
            bridge.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static Material CreateOrGetMaterial(string name, Color col, float smoothness, bool transparent = false)
        {
            string shaderName = transparent ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit";
            Shader shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
            Material mat = new Material(shader) { name = name, color = col };
            mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }
    }
}
#endif

