using System.Collections.Generic;
using UnityEngine;
using Unity.AI.Navigation;
using CatKeeper.Environment;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace CatKeeper.Builders
{
    /// <summary>
    /// Sector03DataCathedralBuilder — Construtor modular do Setor 03: Data Cathedral.
    /// Gera pilares de dados hexagonais neon com interferência quântica (QuantumInterferencePillar),
    /// piso de matriz de dados, rede de âncoras IMapAnchors e volume ArenaLimboRescue.
    /// </summary>
    public static class Sector03DataCathedralBuilder
    {
#if UNITY_EDITOR
        [MenuItem("Tools/CatKeeper/Build Sector 03 Data Cathedral", priority = 13)]
        [MenuItem("CatKeeper/Build/Sector 03 Data Cathedral", priority = 13)]
        public static void BuildFromMenu()
        {
            BuildSector03(null);
        }
#endif

        public static GameObject BuildSector03(Transform parent = null)
        {
            string rootName = "--- SECTOR_03_DATA_CATHEDRAL ---";
            GameObject existing = GameObject.Find(rootName);
#if UNITY_EDITOR
            if (existing != null) Undo.DestroyObjectImmediate(existing);
#else
            if (existing != null) Object.Destroy(existing);
#endif

            GameObject root = new GameObject(rootName);
            if (parent != null) root.transform.SetParent(parent);

#if UNITY_EDITOR
            Undo.RegisterCreatedObjectUndo(root, "Build Sector 03");
#endif

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Materiais Neon Cyberpunk
            Material cathedralFloorMat = new Material(litShader) { color = new Color(0.02f, 0.04f, 0.08f) };
            cathedralFloorMat.SetFloat("_Smoothness", 0.9f);

            Material pillarDataMat = new Material(litShader) { color = new Color(0.05f, 0.08f, 0.15f) };
            pillarDataMat.SetFloat("_Smoothness", 0.7f);

            Material cyanNeonMat = new Material(litShader);
            cyanNeonMat.color = new Color(0f, 0.95f, 1f);
            cyanNeonMat.EnableKeyword("_EMISSION");
            cyanNeonMat.SetColor("_EmissionColor", new Color(0f, 0.95f, 1f) * 2.8f);

            Material magentaNeonMat = new Material(litShader);
            magentaNeonMat.color = new Color(0.95f, 0f, 1f);
            magentaNeonMat.EnableKeyword("_EMISSION");
            magentaNeonMat.SetColor("_EmissionColor", new Color(0.95f, 0f, 1f) * 2.5f);

            // 1. CHÃO DE MATRIZ DE DADOS
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor_DataMatrix";
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0, -0.5f, 0);
            floor.transform.localScale = new Vector3(44f, 1f, 44f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = cathedralFloorMat;

            var navSurface = root.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;

            // 2. PILARES HEXAGONAIS DE DADOS COM INTERFERÊNCIA QUÂNTICA
            GameObject pillarsGroup = new GameObject("Quantum_Data_Pillars");
            pillarsGroup.transform.SetParent(root.transform);

            Vector3[] pillarPositions = new Vector3[]
            {
                new Vector3(-9f, 2.5f, 9f),
                new Vector3(9f, 2.5f, 9f),
                new Vector3(-9f, 2.5f, -9f),
                new Vector3(9f, 2.5f, -9f),
                new Vector3(-13f, 2.5f, 0f),
                new Vector3(13f, 2.5f, 0f)
            };

            for (int i = 0; i < pillarPositions.Length; i++)
            {
                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = $"DataPillar_Hex_{i + 1}";
                pillar.transform.SetParent(pillarsGroup.transform);
                pillar.transform.position = pillarPositions[i];
                pillar.transform.localScale = new Vector3(2.5f, 3.5f, 2.5f);
                pillar.GetComponent<MeshRenderer>().sharedMaterial = (i % 2 == 0) ? cyanNeonMat : magentaNeonMat;

                // Componente de interferência quântica (reduz cooldown do EMP e habilidades)
                pillar.AddComponent<QuantumInterferencePillar>();
            }

            // 3. PEDESTAL QUÂNTICO (Âncora de Relíquia)
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal_DataCathedral";
            pedestal.tag = "Pedestal";
            pedestal.transform.SetParent(root.transform);
            pedestal.transform.position = new Vector3(0, 0.4f, 0);
            pedestal.transform.localScale = new Vector3(2.6f, 0.4f, 2.6f);
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = cyanNeonMat;

            // Pedestal também emite interferência quântica
            pedestal.AddComponent<QuantumInterferencePillar>();

            // 4. SPAWN POINTS DE INFILTRAÇÃO
            GameObject spawnGroup = new GameObject("Enemy_Spawn_Points");
            spawnGroup.transform.SetParent(root.transform);
            List<Transform> spawns = new List<Transform>();

            Vector3[] spawnCoords = new Vector3[]
            {
                new Vector3(-18f, 0.5f, 18f),
                new Vector3(18f, 0.5f, 18f),
                new Vector3(-18f, 0.5f, -18f),
                new Vector3(18f, 0.5f, -18f)
            };

            for (int i = 0; i < spawnCoords.Length; i++)
            {
                GameObject sp = new GameObject($"SpawnPoint_Cathedral_{i + 1}");
                sp.tag = "SpawnPoint";
                sp.transform.SetParent(spawnGroup.transform);
                sp.transform.position = spawnCoords[i];
                spawns.Add(sp.transform);
            }

            // 5. ARENA LIMBO RESCUE
            GameObject limboObj = new GameObject("ArenaLimboRescue");
            limboObj.tag = "ArenaLimboRescue";
            limboObj.transform.SetParent(root.transform);
            limboObj.transform.position = new Vector3(0, -6f, 0);
            var limboCol = limboObj.AddComponent<BoxCollider>();
            limboCol.isTrigger = true;
            limboCol.size = new Vector3(85f, 2f, 85f);
            limboObj.AddComponent<ArenaLimboRescue>();

            // 6. CONFIGURAÇÃO DE ÂNCORAS
            var anchors = root.AddComponent<SectorMapAnchors>();
            anchors.Configure(null, pedestal.transform, Camera.main, spawns);

            Debug.Log("<color=cyan>[Sector03DataCathedralBuilder]</color> 🌐 Setor 03: Data Cathedral construída com sucesso!");
            return root;
        }
    }
}
