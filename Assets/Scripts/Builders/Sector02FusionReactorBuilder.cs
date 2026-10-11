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
    /// Sector02FusionReactorBuilder — Construtor procedural e modular do Setor 02: Reator de Fusão.
    /// Gera piso de contenção magnética, núcleo central de plasma pulsante, passarelas seguras,
    /// zonas de perigo com PlasmaHazardZone, âncoras IMapAnchors e rede ArenaLimboRescue.
    /// </summary>
    public static class Sector02FusionReactorBuilder
    {
#if UNITY_EDITOR
        [MenuItem("Tools/CatKeeper/Build Sector 02 Fusion Reactor", priority = 12)]
        [MenuItem("CatKeeper/Build/Sector 02 Fusion Reactor", priority = 12)]
        public static void BuildFromMenu()
        {
            BuildSector02(null);
        }
#endif

        public static GameObject BuildSector02(Transform parent = null)
        {
            string rootName = "--- SECTOR_02_FUSION_REACTOR ---";
            GameObject existing = GameObject.Find(rootName);
#if UNITY_EDITOR
            if (existing != null) Undo.DestroyObjectImmediate(existing);
#else
            if (existing != null) Object.Destroy(existing);
#endif

            GameObject root = new GameObject(rootName);
            if (parent != null) root.transform.SetParent(parent);

#if UNITY_EDITOR
            Undo.RegisterCreatedObjectUndo(root, "Build Sector 02");
#endif

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Materiais Industriais / Quânticos
            Material reactorFloorMat = new Material(litShader) { color = new Color(0.04f, 0.06f, 0.10f) };
            reactorFloorMat.SetFloat("_Smoothness", 0.85f);

            Material walkwayMat = new Material(litShader) { color = new Color(0.12f, 0.15f, 0.22f) };
            walkwayMat.SetFloat("_Smoothness", 0.6f);

            Material coreEmissionMat = new Material(litShader);
            coreEmissionMat.color = new Color(1f, 0.3f, 0f);
            coreEmissionMat.EnableKeyword("_EMISSION");
            coreEmissionMat.SetColor("_EmissionColor", new Color(1f, 0.35f, 0f) * 3f);

            Material plasmaHazardMat = new Material(litShader);
            plasmaHazardMat.color = new Color(0.9f, 0.15f, 0f, 0.75f);
            plasmaHazardMat.EnableKeyword("_EMISSION");
            plasmaHazardMat.SetColor("_EmissionColor", new Color(1f, 0.2f, 0f) * 2f);

            Material cyanNeonMat = new Material(litShader);
            cyanNeonMat.color = new Color(0f, 0.9f, 1f);
            cyanNeonMat.EnableKeyword("_EMISSION");
            cyanNeonMat.SetColor("_EmissionColor", new Color(0f, 0.9f, 1f) * 2.5f);

            // 1. CHÃO DE CONTENÇÃO MAGNÉTICA
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor_MagneticContainment";
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0, -0.5f, 0);
            floor.transform.localScale = new Vector3(42f, 1f, 42f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = reactorFloorMat;

            // NavMeshSurface para IA
            var navSurface = root.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;

            // 2. PASSARELAS SEGURAS (Walkways)
            GameObject walkwayX = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walkwayX.name = "Walkway_Axis_X";
            walkwayX.transform.SetParent(root.transform);
            walkwayX.transform.position = new Vector3(0, 0.05f, 0);
            walkwayX.transform.localScale = new Vector3(38f, 0.1f, 6f);
            walkwayX.GetComponent<MeshRenderer>().sharedMaterial = walkwayMat;

            GameObject walkwayZ = GameObject.CreatePrimitive(PrimitiveType.Cube);
            walkwayZ.name = "Walkway_Axis_Z";
            walkwayZ.transform.SetParent(root.transform);
            walkwayZ.transform.position = new Vector3(0, 0.05f, 0);
            walkwayZ.transform.localScale = new Vector3(6f, 0.1f, 38f);
            walkwayZ.GetComponent<MeshRenderer>().sharedMaterial = walkwayMat;

            // 3. NÚCLEO CENTRAL PULSANTE DE FUSÃO
            GameObject corePillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            corePillar.name = "FusionReactor_Core";
            corePillar.transform.SetParent(root.transform);
            corePillar.transform.position = new Vector3(0, 3.5f, 0);
            corePillar.transform.localScale = new Vector3(4f, 4f, 4f);
            corePillar.GetComponent<MeshRenderer>().sharedMaterial = coreEmissionMat;

            var coreLight = corePillar.AddComponent<Light>();
            coreLight.type = LightType.Point;
            coreLight.color = new Color(1f, 0.4f, 0.1f);
            coreLight.range = 18f;
            coreLight.intensity = 3.5f;

            // 4. ZONAS DE PERIGO DE PLASMA (Fora das passarelas)
            GameObject hazardsGroup = new GameObject("Plasma_Danger_Zones");
            hazardsGroup.transform.SetParent(root.transform);

            Vector3[] hazardPositions = new Vector3[]
            {
                new Vector3(-11f, 0.1f, 11f),
                new Vector3(11f, 0.1f, 11f),
                new Vector3(-11f, 0.1f, -11f),
                new Vector3(11f, 0.1f, -11f)
            };

            for (int i = 0; i < hazardPositions.Length; i++)
            {
                GameObject hazardZone = GameObject.CreatePrimitive(PrimitiveType.Cube);
                hazardZone.name = $"HazardZone_Plasma_{i + 1}";
                hazardZone.transform.SetParent(hazardsGroup.transform);
                hazardZone.transform.position = hazardPositions[i];
                hazardZone.transform.localScale = new Vector3(12f, 0.2f, 12f);
                hazardZone.GetComponent<MeshRenderer>().sharedMaterial = plasmaHazardMat;

                var col = hazardZone.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;

                hazardZone.AddComponent<PlasmaHazardZone>();
            }

            // 5. PEDESTAL QUÂNTICO (Âncora de Relíquia)
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal_Reactor";
            pedestal.tag = "Pedestal";
            pedestal.transform.SetParent(root.transform);
            pedestal.transform.position = new Vector3(0, 0.4f, 0);
            pedestal.transform.localScale = new Vector3(2.5f, 0.4f, 2.5f);
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = cyanNeonMat;

            // 6. SPAWN POINTS DE INFILTRAÇÃO (Tag SpawnPoint)
            GameObject spawnGroup = new GameObject("Enemy_Spawn_Points");
            spawnGroup.transform.SetParent(root.transform);
            List<Transform> spawns = new List<Transform>();

            Vector3[] spawnCoords = new Vector3[]
            {
                new Vector3(-17f, 0.5f, 0f),
                new Vector3(17f, 0.5f, 0f),
                new Vector3(0f, 0.5f, 17f),
                new Vector3(0f, 0.5f, -17f)
            };

            for (int i = 0; i < spawnCoords.Length; i++)
            {
                GameObject sp = new GameObject($"SpawnPoint_Sector02_{i + 1}");
                sp.tag = "SpawnPoint";
                sp.transform.SetParent(spawnGroup.transform);
                sp.transform.position = spawnCoords[i];
                spawns.Add(sp.transform);
            }

            // 7. ARENA LIMBO RESCUE (Rede de Segurança abaixo do piso)
            GameObject limboObj = new GameObject("ArenaLimboRescue");
            limboObj.tag = "ArenaLimboRescue";
            limboObj.transform.SetParent(root.transform);
            limboObj.transform.position = new Vector3(0, -6f, 0);
            var limboCol = limboObj.AddComponent<BoxCollider>();
            limboCol.isTrigger = true;
            limboCol.size = new Vector3(80f, 2f, 80f);
            limboObj.AddComponent<ArenaLimboRescue>();

            // 8. CONFIGURAÇÃO DO MAP ANCHORS
            var anchors = root.AddComponent<SectorMapAnchors>();
            anchors.Configure(null, pedestal.transform, Camera.main, spawns);

            Debug.Log("<color=orange>[Sector02FusionReactorBuilder]</color> ⚡ Setor 02: Reator de Fusão construído com sucesso!");
            return root;
        }
    }
}
