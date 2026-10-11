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
    /// Sector04OrbitalGraveyardBuilder — Construtor modular do Setor 04: Orbital Graveyard.
    /// Simula o vácuo orbital e microgravidade com OrbitalMicrogravityModifier (+30% knockback, arco ampliado),
    /// plataformas de detritos espaciais, âncoras IMapAnchors e volume ArenaLimboRescue.
    /// </summary>
    public static class Sector04OrbitalGraveyardBuilder
    {
#if UNITY_EDITOR
        [MenuItem("Tools/CatKeeper/Build Sector 04 Orbital Graveyard", priority = 14)]
        [MenuItem("CatKeeper/Build/Sector 04 Orbital Graveyard", priority = 14)]
        public static void BuildFromMenu()
        {
            BuildSector04(null);
        }
#endif

        public static GameObject BuildSector04(Transform parent = null)
        {
            string rootName = "--- SECTOR_04_ORBITAL_GRAVEYARD ---";
            GameObject existing = GameObject.Find(rootName);
#if UNITY_EDITOR
            if (existing != null) Undo.DestroyObjectImmediate(existing);
#else
            if (existing != null) Object.Destroy(existing);
#endif

            GameObject root = new GameObject(rootName);
            if (parent != null) root.transform.SetParent(parent);

#if UNITY_EDITOR
            Undo.RegisterCreatedObjectUndo(root, "Build Sector 04");
#endif

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Materiais Espaciais
            Material hullFloorMat = new Material(litShader) { color = new Color(0.03f, 0.04f, 0.06f) };
            hullFloorMat.SetFloat("_Smoothness", 0.7f);

            Material debrisMat = new Material(litShader) { color = new Color(0.08f, 0.10f, 0.14f) };
            debrisMat.SetFloat("_Metallic", 0.8f);

            Material cosmicVioletMat = new Material(litShader);
            cosmicVioletMat.color = new Color(0.74f, 0f, 1f);
            cosmicVioletMat.EnableKeyword("_EMISSION");
            cosmicVioletMat.SetColor("_EmissionColor", new Color(0.74f, 0f, 1f) * 2.6f);

            Material coldWhiteMat = new Material(litShader);
            coldWhiteMat.color = new Color(0.85f, 0.95f, 1f);
            coldWhiteMat.EnableKeyword("_EMISSION");
            coldWhiteMat.SetColor("_EmissionColor", new Color(0.85f, 0.95f, 1f) * 2.2f);

            // 1. MODIFICADOR AMBIENTAL DE MICROGRAVIDADE (+30% Repulsão / Lançamento Amplo)
            root.AddComponent<OrbitalMicrogravityModifier>();

            // 2. CASCO DA PLATAFORMA ORBITAL
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor_OrbitalHull";
            floor.transform.SetParent(root.transform);
            floor.transform.position = new Vector3(0, -0.5f, 0);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = hullFloorMat;

            var navSurface = root.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;

            // 3. DETRITOS ORBITAIS E MATRIZES SOLARES FLUTUANTES
            GameObject debrisGroup = new GameObject("Orbital_Debris_Field");
            debrisGroup.transform.SetParent(root.transform);

            Vector3[] debrisPositions = new Vector3[]
            {
                new Vector3(-12f, 1.5f, 10f),
                new Vector3(12f, 1.5f, 10f),
                new Vector3(-12f, 1.5f, -10f),
                new Vector3(12f, 1.5f, -10f),
                new Vector3(0f, 2.5f, 16f),
                new Vector3(0f, 2.5f, -16f)
            };

            for (int i = 0; i < debrisPositions.Length; i++)
            {
                GameObject debris = GameObject.CreatePrimitive(PrimitiveType.Cube);
                debris.name = $"Orbital_Debris_{i + 1}";
                debris.transform.SetParent(debrisGroup.transform);
                debris.transform.position = debrisPositions[i];
                debris.transform.localScale = new Vector3(4f, 0.8f, 2.5f);
                debris.transform.rotation = Quaternion.Euler(15f * Mathf.Sin(i), i * 35f, 10f * Mathf.Cos(i));
                debris.GetComponent<MeshRenderer>().sharedMaterial = debrisMat;
            }

            // 4. PEDESTAL QUÂNTICO (Âncora de Relíquia)
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal_Orbital";
            pedestal.tag = "Pedestal";
            pedestal.transform.SetParent(root.transform);
            pedestal.transform.position = new Vector3(0, 0.4f, 0);
            pedestal.transform.localScale = new Vector3(2.5f, 0.4f, 2.5f);
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = cosmicVioletMat;

            // 5. SPAWN POINTS DE INFILTRAÇÃO
            GameObject spawnGroup = new GameObject("Enemy_Spawn_Points");
            spawnGroup.transform.SetParent(root.transform);
            List<Transform> spawns = new List<Transform>();

            Vector3[] spawnCoords = new Vector3[]
            {
                new Vector3(-16f, 0.5f, 16f),
                new Vector3(16f, 0.5f, 16f),
                new Vector3(-16f, 0.5f, -16f),
                new Vector3(16f, 0.5f, -16f)
            };

            for (int i = 0; i < spawnCoords.Length; i++)
            {
                GameObject sp = new GameObject($"SpawnPoint_Orbital_{i + 1}");
                sp.tag = "SpawnPoint";
                sp.transform.SetParent(spawnGroup.transform);
                sp.transform.position = spawnCoords[i];
                spawns.Add(sp.transform);
            }

            // 6. ARENA LIMBO RESCUE (Resgate do Vácuo Profundo)
            GameObject limboObj = new GameObject("ArenaLimboRescue");
            limboObj.tag = "ArenaLimboRescue";
            limboObj.transform.SetParent(root.transform);
            limboObj.transform.position = new Vector3(0, -6f, 0);
            var limboCol = limboObj.AddComponent<BoxCollider>();
            limboCol.isTrigger = true;
            limboCol.size = new Vector3(85f, 2f, 85f);
            limboObj.AddComponent<ArenaLimboRescue>();

            // 7. CONFIGURAÇÃO DE ÂNCORAS
            var anchors = root.AddComponent<SectorMapAnchors>();
            anchors.Configure(null, pedestal.transform, Camera.main, spawns);

            Debug.Log("<color=magenta>[Sector04OrbitalGraveyardBuilder]</color> 🌌 Setor 04: Orbital Graveyard construído com sucesso!");
            return root;
        }
    }
}
