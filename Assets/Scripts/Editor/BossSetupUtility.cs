using UnityEngine;
using UnityEditor;
using UnityEngine.AI;

namespace CatKeeper.EditorScripts
{
    public static class BossSetupUtility
    {
        [MenuItem("Tools/CatKeeper/Build Boss and Minigun Prefabs")]
        public static void CreateBossAndMinigun()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // ==========================================
            // 1. PREFAB PROCEDURAL DA MINIGUN PICKUP
            // ==========================================
            GameObject minigun = new GameObject("TemporaryMinigun_Pickup");
            
            Material gunMat = new Material(litShader) { color = new Color(0.1f, 0.12f, 0.15f) };
            Material neonMat = new Material(litShader) { color = new Color(0f, 0.95f, 1f) };

            // Corpo da arma
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.SetParent(minigun.transform);
            body.transform.localScale = new Vector3(0.35f, 0.8f, 0.35f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.GetComponent<MeshRenderer>().sharedMaterial = gunMat;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            // Feixe de luz vertical
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Beacon_Light";
            beam.transform.SetParent(minigun.transform);
            beam.transform.localScale = new Vector3(0.08f, 4f, 0.08f);
            beam.transform.localPosition = new Vector3(0, 4f, 0);
            beam.GetComponent<MeshRenderer>().sharedMaterial = neonMat;
            Object.DestroyImmediate(beam.GetComponent<Collider>());

            // Collider Trigger
            SphereCollider sc = minigun.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 1.4f;

            // Script de Coleta Temporária
            minigun.AddComponent<TemporaryMinigunPickup>();

            // Salva Prefab
            System.IO.Directory.CreateDirectory("Assets/Prefabs/Weapons");
            PrefabUtility.SaveAsPrefabAsset(minigun, "Assets/Prefabs/Weapons/TemporaryMinigun_Pickup.prefab");
            Object.DestroyImmediate(minigun);

            // ==========================================
            // 2. PREFAB PROCEDURAL DO BOSS GÓRGONA-09
            // ==========================================
            GameObject boss = new GameObject("Boss_Gorgona09");
            Material bossMat = new Material(litShader) { color = new Color(0.2f, 0.05f, 0.3f) }; // Roxo escuro do Vazio
            Material telegMat = new Material(litShader) { color = new Color(1f, 0.1f, 0.2f, 0.5f) }; // Vermelho Telegrafia
            // Fix transparency issue if it's standard or lit: 
            telegMat.SetFloat("_Surface", 1); // Transparent in URP
            telegMat.SetOverrideTag("RenderType", "Transparent");
            telegMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            GameObject bossMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bossMesh.name = "VisualModel";
            bossMesh.transform.SetParent(boss.transform);
            bossMesh.transform.localScale = new Vector3(2.8f, 2.5f, 2.8f);
            bossMesh.transform.localPosition = new Vector3(0, 2.5f, 0);
            bossMesh.GetComponent<MeshRenderer>().sharedMaterial = bossMat;

            // Decal de Telegrafia no chão
            GameObject teleg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            teleg.name = "TelegraphDecal";
            teleg.transform.SetParent(boss.transform);
            teleg.transform.localPosition = new Vector3(0, 0.05f, 0);
            teleg.transform.localScale = new Vector3(10f, 0.05f, 10f);
            teleg.GetComponent<MeshRenderer>().sharedMaterial = telegMat;
            Object.DestroyImmediate(teleg.GetComponent<Collider>());
            teleg.SetActive(false);

            // Componentes do Boss
            NavMeshAgent nma = boss.AddComponent<NavMeshAgent>();
            nma.speed = 2.2f;
            nma.radius = 1.5f;
            nma.height = 5f;

            boss.AddComponent<BossLootDropper>();
            var bossAI = boss.AddComponent<BossGorgonaAI>();

            SerializedObject soBoss = new SerializedObject(bossAI);
            soBoss.FindProperty("telegraphDecal").objectReferenceValue = teleg.transform;
            soBoss.ApplyModifiedProperties();

            // Salva Prefab do Boss
            System.IO.Directory.CreateDirectory("Assets/Prefabs/Enemies");
            PrefabUtility.SaveAsPrefabAsset(boss, "Assets/Prefabs/Enemies/Boss_Gorgona09.prefab");
            Object.DestroyImmediate(boss);

            Debug.Log("[CatKeeper] Prefabs da Górgona-09 e da Minigun Temporária criados com sucesso!");
        }
    }
}
