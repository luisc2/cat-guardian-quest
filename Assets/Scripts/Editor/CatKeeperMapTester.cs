using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CatKeeper.Abilities;
using CatKeeper.Core;

namespace CatKeeper.Editor
{
    public static class CatKeeperMapTester
    {
        private const string Map02Path = "Assets/Scenes/Map02_ReactorCore.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string Map03Path = "Assets/Scenes/Map03_DataCathedral.unity";
        private const string Map04Path = "Assets/Scenes/Map04_OrbitalGraveyard.unity";

        [MenuItem("CatKeeper/Build All Sectors (1 to 4)", priority = 1)]
        public static void BuildAllSectors()
        {
            Debug.Log("<color=cyan>[CatKeeperMapTester]</color> Building all 4 sectors...");
            EnsureCorePrefabsExist();
            CatKeeperReactorEnvironmentBuilder.BuildFullReactorMap();
            CatKeeperDataCathedralBuilder.BuildDataCathedralMap();
            CatKeeperOrbitalGraveyardBuilder.BuildOrbitalGraveyardMap();
            SetupArchitectureAndValidate();
        }

        public static void EnsureCorePrefabsExist()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");

            bool playerMissing = !System.IO.File.Exists("Assets/Prefabs/Player.prefab");
            bool canvasMissing = !System.IO.File.Exists("Assets/Prefabs/GameplayCanvas.prefab");
            bool gmMissing = !System.IO.File.Exists("Assets/Prefabs/GameManager.prefab");

            if (playerMissing || canvasMissing || gmMissing)
            {
                Scene sampleScene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null && playerMissing)
                {
                    PrefabUtility.SaveAsPrefabAsset(player, "Assets/Prefabs/Player.prefab");
                    Debug.Log("<color=green>[CatKeeperMapTester]</color> Exported Player.prefab from SampleScene.");
                }

                var canvas = GameObject.Find("GameplayCanvas") ?? UnityEngine.Object.FindAnyObjectByType<Canvas>()?.gameObject;
                if (canvas != null && canvasMissing)
                {
                    PrefabUtility.SaveAsPrefabAsset(canvas, "Assets/Prefabs/GameplayCanvas.prefab");
                    Debug.Log("<color=green>[CatKeeperMapTester]</color> Exported GameplayCanvas.prefab from SampleScene.");
                }

                var gm = GameObject.Find("GameManager");
                if (gm != null && gmMissing)
                {
                    PrefabUtility.SaveAsPrefabAsset(gm, "Assets/Prefabs/GameManager.prefab");
                    Debug.Log("<color=green>[CatKeeperMapTester]</color> Exported GameManager.prefab from SampleScene.");
                }

                var shop = GameObject.Find("ShopManager") ?? GameObject.Find("[ShopManager]");
                if (shop != null && !System.IO.File.Exists("Assets/Prefabs/ShopManager.prefab"))
                {
                    PrefabUtility.SaveAsPrefabAsset(shop, "Assets/Prefabs/ShopManager.prefab");
                }

                var audio = GameObject.Find("AudioManager") ?? GameObject.Find("[[AudioManager]]");
                if (audio != null && !System.IO.File.Exists("Assets/Prefabs/AudioManager.prefab"))
                {
                    PrefabUtility.SaveAsPrefabAsset(audio, "Assets/Prefabs/AudioManager.prefab");
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }

        [MenuItem("CatKeeper/Setup Architecture And Validate", priority = 10)]
        public static void SetupArchitectureAndValidate()
        {
            Debug.Log("<color=cyan>[CatKeeperMapTester]</color> === STARTING ARCHITECTURE & PILLAR AUTOMATION ===");

            // Step 1: Create folders if needed
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");
            if (!AssetDatabase.IsValidFolder("Assets/Settings/Data"))
                AssetDatabase.CreateFolder("Assets/Settings", "Data");
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            // Step 2: Create or load InfiniteDifficultyCurveSO
            string curvePath = "Assets/Settings/InfiniteDifficultyCurve_Default.asset";
            var curveAsset = AssetDatabase.LoadAssetAtPath<InfiniteDifficultyCurveSO>(curvePath);
            if (curveAsset == null)
            {
                curveAsset = ScriptableObject.CreateInstance<InfiniteDifficultyCurveSO>();
                AssetDatabase.CreateAsset(curveAsset, curvePath);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Created InfiniteDifficultyCurveSO at {curvePath}");
            }

            // Also mirror to Resources/ for runtime fallback
            string resCurvePath = "Assets/Resources/InfiniteDifficultyCurve_Default.asset";
            var resCurveAsset = AssetDatabase.LoadAssetAtPath<InfiniteDifficultyCurveSO>(resCurvePath);
            if (resCurveAsset == null)
            {
                AssetDatabase.CopyAsset(curvePath, resCurvePath);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Mirrored InfiniteDifficultyCurveSO to {resCurvePath}");
            }

            // Step 3: Create default WeaponDataSO assets if not existing
            CreateWeaponAsset("Assets/Settings/Data/WeaponData_BinaryRifle.asset", "Binary Rifle", "LaserBolt", 25f, 5.5f, 1, 0f, 22f);
            CreateWeaponAsset("Assets/Settings/Data/WeaponData_PlasmaShotgun.asset", "Plasma Shotgun", "ScatterPellet", 14f, 1.8f, 5, 28f, 18f);
            CreateWeaponAsset("Assets/Settings/Data/WeaponData_ArcBeam.asset", "Arc Beam", "LaserBolt", 45f, 3.2f, 1, 0f, 28f);

            // Step 4: Create default EnemyDataSO assets if not existing
            CreateEnemyAsset("Assets/Settings/Data/EnemyData_Voidling.asset", EnemyAI.EnemyArchetype.Voidling, "Voidling", "Enemy_void", 3.8f, 3.6f, 40f, 10f, 100, 1);
            CreateEnemyAsset("Assets/Settings/Data/EnemyData_Wolf.asset", EnemyAI.EnemyArchetype.Wolf, "Void Wolf", "Enemy_wolf", 4.8f, 4.4f, 65f, 16f, 180, 2);
            CreateEnemyAsset("Assets/Settings/Data/EnemyData_Titan.asset", EnemyAI.EnemyArchetype.Titan, "Void Titan", "Enemy_titan", 2.2f, 2.0f, 220f, 30f, 400, 4);
            CreateEnemyAsset("Assets/Settings/Data/EnemyData_ShadowStrider.asset", EnemyAI.EnemyArchetype.ShadowStrider, "Shadow Strider", "Enemy_void", 4.2f, 4.0f, 55f, 15f, 250, 2);
            CreateEnemyAsset("Assets/Settings/Data/EnemyData_Snatcher.asset", EnemyAI.EnemyArchetype.Snatcher, "Snatcher", "Enemy_void", 5.2f, 5.0f, 30f, 8f, 150, 1);
            CreateEnemyAsset("Assets/Settings/Data/EnemyData_EchoShard.asset", EnemyAI.EnemyArchetype.EchoShard, "Echo Shard", "Enemy_void", 3.0f, 2.8f, 110f, 20f, 300, 3);

            // Step 4.2: Create default CatAbilitySO assets if not existing
            if (!AssetDatabase.IsValidFolder("Assets/Settings/Abilities"))
                AssetDatabase.CreateFolder("Assets/Settings", "Abilities");

            var empAsset = CreateEmpAbilityAsset("Assets/Settings/Abilities/Ability_EMPPulse.asset");
            var stasisAsset = CreateStasisAbilityAsset("Assets/Settings/Abilities/Ability_TemporalStasis.asset");
            var healAsset = CreateHealingAuraAsset("Assets/Settings/Abilities/Ability_HealingAura.asset");

            AssetDatabase.SaveAssets();

            // Step 4.5: Ensure Sector 03 and Sector 04 scenes exist
            if (!System.IO.File.Exists(Map03Path))
            {
                Debug.Log("<color=yellow>[CatKeeperMapTester]</color> Map03 not found, building Data Cathedral...");
                CatKeeperDataCathedralBuilder.BuildDataCathedralMap();
            }
            if (!System.IO.File.Exists(Map04Path))
            {
                Debug.Log("<color=yellow>[CatKeeperMapTester]</color> Map04 not found, building Orbital Graveyard...");
                CatKeeperOrbitalGraveyardBuilder.BuildOrbitalGraveyardMap();
            }

            // Step 5: Read pool definitions from SampleScene if available
            List<(string key, GameObject prefab, int size)> samplePools = new List<(string, GameObject, int)>();
            Scene sampleScene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            var samplePooler = UnityEngine.Object.FindAnyObjectByType<ObjectPooler>();
            if (samplePooler != null)
            {
                var soSample = new SerializedObject(samplePooler);
                var defs = soSample.FindProperty("poolDefinitions");
                if (defs != null)
                {
                    for (int i = 0; i < defs.arraySize; i++)
                    {
                        var elem = defs.GetArrayElementAtIndex(i);
                        string k = elem.FindPropertyRelative("key").stringValue;
                        GameObject p = elem.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                        int s = elem.FindPropertyRelative("initialSize").intValue;
                        samplePools.Add((k, p, s));
                    }
                }
            }

            // Step 6: Wire architecture components into all 4 scenes
            string[] scenes = { SampleScenePath, Map02Path, Map03Path, Map04Path };
            foreach (var scenePath in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                Debug.Log($"<color=cyan>[CatKeeperMapTester]</color> Wiring architecture components into {scene.name}...");

                // Ensure [GameContext] exists
                var contextGo = GameObject.Find("[GameContext]");
                if (contextGo == null)
                {
                    contextGo = new GameObject("[GameContext]");
                }

                var gameCtx = contextGo.GetComponent<GameContext>();
                if (gameCtx == null) gameCtx = contextGo.AddComponent<GameContext>();
                
                var scope = contextGo.GetComponent<CatKeeper.Core.DI.CatKeeperLifetimeScope>();
                if (scope == null) scope = contextGo.AddComponent<CatKeeper.Core.DI.CatKeeperLifetimeScope>();

                var poolMgr = contextGo.GetComponent<CatKeeperPoolManager>();
                if (poolMgr == null) poolMgr = contextGo.AddComponent<CatKeeperPoolManager>();

                var fsm = contextGo.GetComponent<GameStateMachine>();
                if (fsm == null) fsm = contextGo.AddComponent<GameStateMachine>();

                var recMgr = contextGo.GetComponent<RecordManager>();
                if (recMgr == null) recMgr = contextGo.AddComponent<RecordManager>();

                var lifecycleMgr = contextGo.GetComponent<SessionLifecycleManager>();
                if (lifecycleMgr == null) lifecycleMgr = contextGo.AddComponent<SessionLifecycleManager>();

                var perfScaler = contextGo.GetComponent<AdaptivePerformanceScaler>();
                if (perfScaler == null) perfScaler = contextGo.AddComponent<AdaptivePerformanceScaler>();

                // Ensure CatAbilityHandler is attached to Cat entity and equipped
                var catGo = GameObject.FindGameObjectWithTag("Cat");
                if (catGo == null)
                {
                    var catSys = UnityEngine.Object.FindAnyObjectByType<CatSystem>();
                    if (catSys != null) catGo = catSys.gameObject;
                }

                if (catGo != null)
                {
                    var abilityHandler = catGo.GetComponent<CatAbilityHandler>();
                    if (abilityHandler == null) abilityHandler = catGo.AddComponent<CatAbilityHandler>();

                    abilityHandler.EquipAbility(0, empAsset);
                    abilityHandler.EquipAbility(1, stasisAsset);
                    abilityHandler.EquipAbility(2, healAsset);
                    EditorUtility.SetDirty(catGo);
                }

                // Ensure Pedestal exists
                var pedestal = GameObject.FindGameObjectWithTag("Pedestal");
                if (pedestal == null)
                {
                    var catObj = GameObject.FindGameObjectWithTag("Cat");
                    Vector3 pedPos = catObj != null ? new Vector3(catObj.transform.position.x, 0.5f, catObj.transform.position.z) : new Vector3(0f, 0.5f, 0f);
                    pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    pedestal.name = "Pedestal";
                    pedestal.tag = "Pedestal";
                    pedestal.transform.position = pedPos;
                    pedestal.transform.localScale = new Vector3(2f, 0.5f, 2f);
                }

                // ObjectPooler synchronization
                var pooler = UnityEngine.Object.FindAnyObjectByType<ObjectPooler>();
                if (pooler == null)
                {
                    pooler = contextGo.GetComponent<ObjectPooler>();
                    if (pooler == null) pooler = contextGo.AddComponent<ObjectPooler>();
                }
                if (pooler != null && samplePools.Count > 0)
                {
                    var soPooler = new SerializedObject(pooler);
                    soPooler.Update();
                    var defsProp = soPooler.FindProperty("poolDefinitions");
                    if (defsProp.arraySize == 0)
                    {
                        defsProp.arraySize = samplePools.Count;
                        for (int i = 0; i < samplePools.Count; i++)
                        {
                            var elem = defsProp.GetArrayElementAtIndex(i);
                            elem.FindPropertyRelative("key").stringValue = samplePools[i].key;
                            elem.FindPropertyRelative("prefab").objectReferenceValue = samplePools[i].prefab;
                            elem.FindPropertyRelative("initialSize").intValue = samplePools[i].size;
                        }
                        soPooler.ApplyModifiedProperties();
                    }
                }

                // Wire WaveManager
                var waveMgr = UnityEngine.Object.FindAnyObjectByType<WaveManager>();
                if (waveMgr != null)
                {
                    var soWave = new SerializedObject(waveMgr);
                    soWave.Update();
                    var curveProp = soWave.FindProperty("difficultyCurve");
                    if (curveProp != null) curveProp.objectReferenceValue = curveAsset;

                    var endlessProp = soWave.FindProperty("endlessMode");
                    if (endlessProp != null) endlessProp.boolValue = true;

                    var keysProp = soWave.FindProperty("enemyPoolKeys");
                    if (keysProp != null && keysProp.arraySize == 0)
                    {
                        keysProp.arraySize = 3;
                        keysProp.GetArrayElementAtIndex(0).stringValue = "Enemy_void";
                        keysProp.GetArrayElementAtIndex(1).stringValue = "Enemy_wolf";
                        keysProp.GetArrayElementAtIndex(2).stringValue = "Enemy_titan";
                    }

                    var dataFragKeyProp = soWave.FindProperty("dataFragmentPoolKey");
                    if (dataFragKeyProp != null && string.IsNullOrEmpty(dataFragKeyProp.stringValue))
                    {
                        dataFragKeyProp.stringValue = "DataFragment";
                    }

                    var dataFragPrefabProp = soWave.FindProperty("dataFragmentPrefab");
                    if (dataFragPrefabProp != null && dataFragPrefabProp.objectReferenceValue == null)
                    {
                        var fragAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/DataFragmentPickup.prefab");
                        if (fragAsset != null) dataFragPrefabProp.objectReferenceValue = fragAsset;
                    }

                    soWave.ApplyModifiedProperties();

                    if (waveMgr.SpawnPoints != null)
                    {
                        foreach (var sp in waveMgr.SpawnPoints)
                        {
                            if (sp != null && !sp.gameObject.CompareTag("SpawnPoint"))
                            {
                                sp.gameObject.tag = "SpawnPoint";
                                EditorUtility.SetDirty(sp.gameObject);
                            }
                        }
                    }
                }

                // Resolve anchors on GameContext
                gameCtx.ResolveMapAnchors();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> {scene.name} wired with GameContext, CatKeeperPoolManager, GameStateMachine, RecordManager, and InfiniteDifficultyCurveSO!");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("<color=green>[CatKeeperMapTester]</color> === ARCHITECTURE SETUP & VALIDATION COMPLETE! ===");
        }

        [MenuItem("CatKeeper/Diagnose All Sectors (1 to 4)", priority = 14)]
        public static void DiagnoseAllSectors()
        {
            string[] scenes = { SampleScenePath, Map02Path, Map03Path, Map04Path };
            var sb = new StringBuilder();
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine("🔍 DIAGNOSTIC REPORT: ALL 4 SECTORS ARCHITECTURE & INTEGRATION");
            sb.AppendLine("═══════════════════════════════════════════════════════════════");

            foreach (var scPath in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(scPath, OpenSceneMode.Single);
                sb.AppendLine($"\n-------------------------------------------------------------");
                sb.AppendLine($"📍 SCENE: {scene.name} ({scPath})");
                sb.AppendLine($"-------------------------------------------------------------");

                var player = GameObject.FindGameObjectWithTag("Player");
                sb.AppendLine($"[1] Player: {(player != null ? "FOUND: " + player.name + " at " + player.transform.position : "MISSING ❌")}");

                var cat = GameObject.FindGameObjectWithTag("Cat");
                sb.AppendLine($"[2] Cat: {(cat != null ? "FOUND: " + cat.name : "MISSING ❌")}");

                var pedestal = GameObject.FindGameObjectWithTag("Pedestal");
                sb.AppendLine($"[3] Pedestal: {(pedestal != null ? "FOUND: " + pedestal.name + " at " + pedestal.transform.position : "MISSING ❌")}");

                var spawns = GameObject.FindGameObjectsWithTag("SpawnPoint");
                sb.AppendLine($"[4] SpawnPoints: {spawns.Length} found {(spawns.Length >= 4 ? "✅" : "WARNING ⚠️")}");

                var gameCtx = UnityEngine.Object.FindAnyObjectByType<GameContext>();
                sb.AppendLine($"[5] GameContext: {(gameCtx != null ? "FOUND ✅" : "MISSING ❌")}");

                var waveMgr = UnityEngine.Object.FindAnyObjectByType<WaveManager>();
                sb.AppendLine($"[6] WaveManager: {(waveMgr != null ? "FOUND (Endless: " + waveMgr.EndlessMode + ") ✅" : "MISSING ❌")}");

                var poolMgr = UnityEngine.Object.FindAnyObjectByType<CatKeeperPoolManager>();
                sb.AppendLine($"[7] PoolManager: {(poolMgr != null ? "FOUND ✅" : "MISSING ❌")}");

                var fsm = UnityEngine.Object.FindAnyObjectByType<GameStateMachine>();
                sb.AppendLine($"[8] GameStateMachine: {(fsm != null ? "FOUND ✅" : "MISSING ❌")}");

                var recMgr = UnityEngine.Object.FindAnyObjectByType<RecordManager>();
                sb.AppendLine($"[9] RecordManager: {(recMgr != null ? "FOUND ✅" : "MISSING ❌")}");

                var navSurface = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
                bool navValid = NavMesh.SamplePosition(Vector3.zero, out NavMeshHit hit, 10f, NavMesh.AllAreas);
                sb.AppendLine($"[10] NavMesh: {(navSurface != null ? "Surface FOUND" : "No Surface")} | Sample near center: {(navValid ? "VALID at " + hit.position + " ✅" : "INVALID ❌")}");

                var lifecycle = UnityEngine.Object.FindAnyObjectByType<SessionLifecycleManager>();
                sb.AppendLine($"[11] SessionLifecycleManager: {(lifecycle != null ? "FOUND ✅" : "MISSING ❌")}");

                var perfScaler = UnityEngine.Object.FindAnyObjectByType<AdaptivePerformanceScaler>();
                sb.AppendLine($"[12] AdaptivePerformanceScaler: {(perfScaler != null ? "FOUND ✅" : "MISSING ❌")}");

                var abilityHandler = UnityEngine.Object.FindAnyObjectByType<CatAbilityHandler>();
                sb.AppendLine($"[13] CatAbilityHandler: {(abilityHandler != null ? "FOUND (Slots: " + abilityHandler.SlotCount + ") ✅" : "MISSING ❌")}");

                var microZone = UnityEngine.Object.FindAnyObjectByType<MicroGravityZone>();
                if (microZone != null)
                {
                    sb.AppendLine($"[SPECIAL] MicroGravityZone: FOUND on {microZone.gameObject.name} (Orbital Vacuum Active! 🌌)");
                }

                var probe = UnityEngine.Object.FindAnyObjectByType<ReflectionProbe>();
                if (probe != null)
                {
                    sb.AppendLine($"[SPECIAL] ReflectionProbe: FOUND ({probe.mode} / {probe.refreshMode} / Box: {probe.size}) (Obsidian Mirror Active! ⛪)");
                }
            }

            Debug.Log(sb.ToString());
        }

        private static void CreateWeaponAsset(string path, string name, string poolKey, float dmg, float fireRate, int pellets, float spread, float speed)
        {
            var existing = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path);
            if (existing == null)
            {
                var asset = ScriptableObject.CreateInstance<WeaponDataSO>();
                asset.weaponName = name;
                asset.poolKey = poolKey;
                asset.damage = dmg;
                asset.fireRate = fireRate;
                asset.projectilesPerShot = pellets;
                asset.spreadAngle = spread;
                asset.projectileSpeed = speed;
                AssetDatabase.CreateAsset(asset, path);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Created WeaponDataSO: {name} at {path}");
            }
        }

        private static void CreateEnemyAsset(string path, EnemyAI.EnemyArchetype archetype, string name, string poolKey, float speed, float escSpeed, float hp, float dmg, int score, int frags)
        {
            var existing = AssetDatabase.LoadAssetAtPath<EnemyDataSO>(path);
            if (existing == null)
            {
                var asset = ScriptableObject.CreateInstance<EnemyDataSO>();
                asset.archetype = archetype;
                asset.displayName = name;
                asset.poolKey = poolKey;
                asset.moveSpeed = speed;
                asset.escapeSpeed = escSpeed;
                asset.baseHealth = hp;
                asset.attackDamage = dmg;
                asset.scoreValue = score;
                asset.fragmentDropCount = frags;
                AssetDatabase.CreateAsset(asset, path);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Created EnemyDataSO: {name} at {path}");
            }
        }

        private static Ability_EMPPulseSO CreateEmpAbilityAsset(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Ability_EMPPulseSO>(path);
            if (existing == null)
            {
                var asset = ScriptableObject.CreateInstance<Ability_EMPPulseSO>();
                asset.AbilityID = "EMP_Pulse";
                asset.DisplayName = "Pulso EMP Quântico";
                asset.CooldownDuration = 8.0f;
                asset.StabilityCost = 20.0f;

                var so = new SerializedObject(asset);
                so.Update();
                var vfxProp = so.FindProperty("vfxPrefab");
                if (vfxProp != null)
                    vfxProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX_EMP_Shockwave.prefab");
                var sfxProp = so.FindProperty("sfxClip");
                if (sfxProp != null)
                    sfxProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_emp_blast.wav");
                so.ApplyModifiedProperties();

                AssetDatabase.CreateAsset(asset, path);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Created Ability_EMPPulseSO at {path}");
                return asset;
            }
            return existing;
        }

        private static Ability_TemporalStasisSO CreateStasisAbilityAsset(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Ability_TemporalStasisSO>(path);
            if (existing == null)
            {
                var asset = ScriptableObject.CreateInstance<Ability_TemporalStasisSO>();
                asset.AbilityID = "Temporal_Stasis";
                asset.DisplayName = "Estase Temporal";
                asset.CooldownDuration = 9.0f;
                asset.StabilityCost = 15.0f;

                var so = new SerializedObject(asset);
                so.Update();
                var vfxProp = so.FindProperty("stasisDomePrefab");
                if (vfxProp != null)
                    vfxProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VFX_QuantumSlowField.prefab");
                var sfxProp = so.FindProperty("activateSFX");
                if (sfxProp != null)
                    sfxProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_slow_field.wav");
                so.ApplyModifiedProperties();

                AssetDatabase.CreateAsset(asset, path);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Created Ability_TemporalStasisSO at {path}");
                return asset;
            }
            return existing;
        }

        private static Ability_HealingAuraSO CreateHealingAuraAsset(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Ability_HealingAuraSO>(path);
            if (existing == null)
            {
                var asset = ScriptableObject.CreateInstance<Ability_HealingAuraSO>();
                asset.AbilityID = "Healing_Aura";
                asset.DisplayName = "Aura de Regeneração";
                asset.CooldownDuration = 0.0f;
                asset.StabilityCost = 0.0f;

                var so = new SerializedObject(asset);
                so.Update();
                var sfxProp = so.FindProperty("healPulseSFX");
                if (sfxProp != null)
                    sfxProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_cat_meow_happy.wav");
                so.ApplyModifiedProperties();

                AssetDatabase.CreateAsset(asset, path);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Created Ability_HealingAuraSO at {path}");
                return asset;
            }
            return existing;
        }

        [MenuItem("CatKeeper/Synchronize and Polish Map 2", priority = 12)]
        public static void SyncAndPolishMap02()
        {
            Debug.Log("<color=orange>[CatKeeperMapTester]</color> Starting synchronization and polish for Map 02 (Reactor Core)...");

            // Step 1: Read pool definitions from SampleScene
            List<(string key, GameObject prefab, int size)> samplePools = new List<(string, GameObject, int)>();
            Scene sampleScene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            var samplePooler = UnityEngine.Object.FindAnyObjectByType<ObjectPooler>();
            if (samplePooler != null)
            {
                var soSample = new SerializedObject(samplePooler);
                var defs = soSample.FindProperty("poolDefinitions");
                if (defs != null)
                {
                    for (int i = 0; i < defs.arraySize; i++)
                    {
                        var elem = defs.GetArrayElementAtIndex(i);
                        string k = elem.FindPropertyRelative("key").stringValue;
                        GameObject p = elem.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                        int s = elem.FindPropertyRelative("initialSize").intValue;
                        samplePools.Add((k, p, s));
                    }
                }
            }
            Debug.Log($"<color=orange>[CatKeeperMapTester]</color> Captured {samplePools.Count} pool definitions from SampleScene.");

            // Step 2: Open Map02_ReactorCore
            Scene map02 = EditorSceneManager.OpenScene(Map02Path, OpenSceneMode.Single);

            // Step 3: Remove conflicting legacy objects
            string[] obsoleteNames = { "[Lighting_Lab]", "[[SafetyNet_LimboRescue]]", "Map_SilentCity" };
            foreach (var obName in obsoleteNames)
            {
                GameObject ob = GameObject.Find(obName);
                if (ob != null)
                {
                    UnityEngine.Object.DestroyImmediate(ob);
                    Debug.Log($"<color=yellow>[CatKeeperMapTester]</color> Removed obsolete object: {obName}");
                }
            }

            // Step 4: Configure ObjectPooler on Map02
            var pooler = UnityEngine.Object.FindAnyObjectByType<ObjectPooler>();
            if (pooler != null)
            {
                var soPooler = new SerializedObject(pooler);
                soPooler.Update();
                var defsProp = soPooler.FindProperty("poolDefinitions");
                defsProp.ClearArray();
                defsProp.arraySize = samplePools.Count;

                for (int i = 0; i < samplePools.Count; i++)
                {
                    var elem = defsProp.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("key").stringValue = samplePools[i].key;
                    elem.FindPropertyRelative("prefab").objectReferenceValue = samplePools[i].prefab;
                    elem.FindPropertyRelative("initialSize").intValue = samplePools[i].size;
                }
                soPooler.ApplyModifiedProperties();
                Debug.Log($"<color=orange>[CatKeeperMapTester]</color> Synchronized {samplePools.Count} pools onto Map02 ObjectPooler.");
            }

            // Step 5: Wire Pedestal & Cat
            var pedestal = GameObject.FindGameObjectWithTag("Pedestal");
            var catSys = UnityEngine.Object.FindAnyObjectByType<CatSystem>();
            if (catSys != null && pedestal != null)
            {
                var soCat = new SerializedObject(catSys);
                soCat.Update();
                var anchorProp = soCat.FindProperty("pedestalAnchor");
                if (anchorProp != null) anchorProp.objectReferenceValue = pedestal.transform;

                var startingCatProp = soCat.FindProperty("startingCatInScene");
                GameObject catObj = GameObject.FindGameObjectWithTag("Cat");
                if (catObj != null)
                {
                    catObj.transform.position = pedestal.transform.position + Vector3.up * 0.7f;
                    catObj.transform.rotation = Quaternion.identity;
                    if (startingCatProp != null) startingCatProp.objectReferenceValue = catObj;
                }

                soCat.ApplyModifiedProperties();
                Debug.Log("<color=orange>[CatKeeperMapTester]</color> CatSystem wired to Pedestal and Cat positioned on altar.");
            }

            // Step 6: Wire WaveManager & SpawnPoints
            var waveMgr = UnityEngine.Object.FindAnyObjectByType<WaveManager>();
            GameObject[] spawnGOs = GameObject.FindGameObjectsWithTag("SpawnPoint");
            if (waveMgr != null && spawnGOs.Length > 0)
            {
                var soWave = new SerializedObject(waveMgr);
                soWave.Update();

                var spProp = soWave.FindProperty("spawnPoints");
                spProp.ClearArray();
                spProp.arraySize = spawnGOs.Length;
                for (int i = 0; i < spawnGOs.Length; i++)
                {
                    spProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnGOs[i].transform;
                }

                var keysProp = soWave.FindProperty("enemyPoolKeys");
                keysProp.ClearArray();
                keysProp.arraySize = 3;
                keysProp.GetArrayElementAtIndex(0).stringValue = "Enemy_void";
                keysProp.GetArrayElementAtIndex(1).stringValue = "Enemy_wolf";
                keysProp.GetArrayElementAtIndex(2).stringValue = "Enemy_titan";

                var endlessProp = soWave.FindProperty("endlessMode");
                if (endlessProp != null) endlessProp.boolValue = true;

                var dataFragKeyProp = soWave.FindProperty("dataFragmentPoolKey");
                if (dataFragKeyProp != null) dataFragKeyProp.stringValue = "DataFragment";

                var dataFragPrefabProp = soWave.FindProperty("dataFragmentPrefab");
                if (dataFragPrefabProp != null)
                {
                    var fragAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/DataFragmentPickup.prefab");
                    if (fragAsset != null) dataFragPrefabProp.objectReferenceValue = fragAsset;
                }

                soWave.ApplyModifiedProperties();
                Debug.Log($"<color=orange>[CatKeeperMapTester]</color> WaveManager wired with {spawnGOs.Length} spawn points and endlessMode=true.");
            }

            // Step 7: Player position & health
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                player.transform.position = new Vector3(0f, 0.5f, -6f);
                player.transform.rotation = Quaternion.identity;
            }

            // Step 8: Directional Light & Industrial Sci-Fi Lighting
            var dirLight = UnityEngine.Object.FindAnyObjectByType<Light>();
            if (dirLight != null && dirLight.type == LightType.Directional)
            {
                dirLight.color = new Color(1.0f, 0.88f, 0.72f);
                dirLight.intensity = 1.35f;
                dirLight.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.09f, 0.13f);

            // Step 9: Rebuild NavMesh on Map_ReactorCore
            var navSurface = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
            {
                navSurface.collectObjects = CollectObjects.All;
                navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                navSurface.BuildNavMesh();
                Debug.Log("<color=orange>[CatKeeperMapTester]</color> NavMeshSurface baked successfully on Map 02!");
            }

            // Step 10: Save Map02
            EditorSceneManager.MarkSceneDirty(map02);
            EditorSceneManager.SaveScene(map02);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=green>[CatKeeperMapTester]</color> Map 02 (Reactor Core) fully synchronized and saved!");

            // Run diagnostic report
            DiagnoseMap02();
        }

        [MenuItem("CatKeeper/Diagnose Map 2", priority = 13)]
        public static void DiagnoseMap02()
        {
            var sb = new StringBuilder();
            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            sb.AppendLine("🔍 DIAGNOSTIC REPORT: MAP 02 — QUANTUM REACTOR CORE");
            sb.AppendLine("═══════════════════════════════════════════════════════════════");

            Scene scene = EditorSceneManager.OpenScene(Map02Path, OpenSceneMode.Single);
            sb.AppendLine($"Scene: {scene.name} (Valid: {scene.IsValid()}, Path: {scene.path})");

            GameObject[] roots = scene.GetRootGameObjects();
            sb.AppendLine($"Total Root GameObjects: {roots.Length}");
            foreach (var r in roots)
            {
                sb.AppendLine($"  - [{r.name}] (Tag: {r.tag}, Active: {r.activeSelf}, Children: {r.transform.childCount})");
            }

            var player = GameObject.FindGameObjectWithTag("Player");
            sb.AppendLine($"\n[1] Player: {(player != null ? "FOUND: " + player.name : "MISSING ❌")}");
            if (player != null)
            {
                sb.AppendLine($"    - Position: {player.transform.position}");
                sb.AppendLine($"    - CharacterController: {player.GetComponent<CharacterController>() != null}");
                sb.AppendLine($"    - PlayerController: {player.GetComponent<PlayerController>() != null}");
                sb.AppendLine($"    - PlayerCombat: {player.GetComponent<PlayerCombat>() != null}");
            }

            var cat = GameObject.FindGameObjectWithTag("Cat");
            sb.AppendLine($"\n[2] Cat: {(cat != null ? "FOUND: " + cat.name : "MISSING ❌")}");
            var catSys = UnityEngine.Object.FindAnyObjectByType<CatSystem>();
            sb.AppendLine($"    - CatSystem: {(catSys != null ? "FOUND on " + catSys.gameObject.name : "MISSING ❌")}");
            if (catSys != null)
            {
                var so = new SerializedObject(catSys);
                var anchorProp = so.FindProperty("pedestalAnchor");
                sb.AppendLine($"    - Pedestal Anchor: {(anchorProp != null && anchorProp.objectReferenceValue != null ? anchorProp.objectReferenceValue.name : "NULL ❌")}");
            }

            var pedestal = GameObject.FindGameObjectWithTag("Pedestal");
            sb.AppendLine($"\n[3] Pedestal: {(pedestal != null ? "FOUND: " + pedestal.name + " at " + pedestal.transform.position : "MISSING ❌")}");

            var spawnPoints = GameObject.FindGameObjectsWithTag("SpawnPoint");
            sb.AppendLine($"\n[4] SpawnPoints: {spawnPoints.Length} found {(spawnPoints.Length > 0 ? "✅" : "MISSING ❌")}");
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                sb.AppendLine($"    - Point {i}: {spawnPoints[i].name} at {spawnPoints[i].transform.position}");
            }

            var mainCam = Camera.main;
            sb.AppendLine($"\n[5] Main Camera: {(mainCam != null ? "FOUND: " + mainCam.name : "MISSING ❌")}");
            var camFollow = UnityEngine.Object.FindAnyObjectByType<CameraFollow>();
            sb.AppendLine($"    - CameraFollow: {(camFollow != null ? "FOUND" : "MISSING ❌")}");

            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            sb.AppendLine($"\n[6] Canvas: {(canvas != null ? "FOUND: " + canvas.name : "MISSING ❌")}");
            var uiMgr = UnityEngine.Object.FindAnyObjectByType<UIManager>();
            sb.AppendLine($"    - UIManager: {(uiMgr != null ? "FOUND" : "MISSING ❌")}");

            var waveMgr = UnityEngine.Object.FindAnyObjectByType<WaveManager>();
            sb.AppendLine($"\n[7] WaveManager: {(waveMgr != null ? "FOUND" : "MISSING ❌")}");
            if (waveMgr != null)
            {
                sb.AppendLine($"    - EndlessMode: {waveMgr.EndlessMode}");
            }
            var pooler = UnityEngine.Object.FindAnyObjectByType<ObjectPooler>();
            sb.AppendLine($"    - ObjectPooler: {(pooler != null ? "FOUND" : "MISSING ❌")}");
            var audioMgr = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            sb.AppendLine($"    - AudioManager: {(audioMgr != null ? "FOUND" : "MISSING ❌")}");
            var sessionMgr = UnityEngine.Object.FindAnyObjectByType<SessionManager>();
            sb.AppendLine($"    - SessionManager: {(sessionMgr != null ? "FOUND" : "MISSING ❌")}");
            var shop = UnityEngine.Object.FindAnyObjectByType<UpgradeShop>();
            sb.AppendLine($"    - UpgradeShop: {(shop != null ? "FOUND" : "MISSING ❌")}");
            var rescue = UnityEngine.Object.FindAnyObjectByType<ArenaLimboRescue>();
            sb.AppendLine($"    - ArenaLimboRescue: {(rescue != null ? "FOUND" : "MISSING ❌")}");

            var navSurface = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
            sb.AppendLine($"\n[8] NavMeshSurface: {(navSurface != null ? "FOUND on " + navSurface.gameObject.name : "MISSING ❌")}");
            if (NavMesh.SamplePosition(Vector3.zero, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                sb.AppendLine($"    - NavMesh Query near center: VALID at {hit.position} ✅");
            }
            else
            {
                sb.AppendLine("    - NavMesh Query near center: FAILED (NavMesh needs baking) ❌");
            }

            sb.AppendLine("═══════════════════════════════════════════════════════════════");
            Debug.Log(sb.ToString());
            System.IO.File.WriteAllText("diag_map02.log", sb.ToString());
        }

        [MenuItem("CatKeeper/Verify and Build Shop On Both Maps", priority = 14)]
        public static void VerifyAndBuildShopOnBothMaps()
        {
            Debug.Log("<color=orange>[CatKeeperMapTester]</color> Verifying and building Shop UI across all scenes...");

            string[] scenes = { SampleScenePath, Map02Path };
            foreach (string scenePath in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                Debug.Log($"<color=cyan>[CatKeeperMapTester]</color> Processing scene: {scene.name}");

                CatKeeperUIBuilder.BuildUI();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Scene {scene.name} UI & Shop rebuilt and saved successfully!");
            }

            DiagnoseMap02();
        }

        [MenuItem("CatKeeper/Generate SFX and Polish Audio and VFX", priority = 15)]
        public static void GenerateSFXAndPolishAudioAndVFX()
        {
            Debug.Log("<color=orange>[CatKeeperMapTester]</color> Generating all procedural SFX...");
            CatKeeperAudioSynthesizer.GenerateAllSFX();

            string[] scenes = { SampleScenePath, Map02Path };
            foreach (string scenePath in scenes)
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                Debug.Log($"<color=cyan>[CatKeeperMapTester]</color> Updating AudioManager and VFX on scene: {scene.name}");

                var audioMgr = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
                if (audioMgr != null)
                {
                    audioMgr.AutoAssignClips();
                    EditorUtility.SetDirty(audioMgr);
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"<color=green>[CatKeeperMapTester]</color> Scene {scene.name} audio and VFX wired and saved successfully!");
            }

            DiagnoseMap02();
        }
    }
}
