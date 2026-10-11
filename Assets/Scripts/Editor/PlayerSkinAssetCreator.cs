#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using CatKeeper;

namespace CatKeeper.Editor
{
    public static class PlayerSkinAssetCreator
    {
        [MenuItem("Tools/CatKeeper/Rebuild Skin Database", false, 105)]
        public static void CreateOrUpdateDatabase()
        {
            string dbPath = "Assets/Resources/PlayerSkinDatabase.asset";
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }

            var db = AssetDatabase.LoadAssetAtPath<PlayerSkinDatabase>(dbPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<PlayerSkinDatabase>();
                AssetDatabase.CreateAsset(db, dbPath);
            }

            var nomadFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Materials/Meshy_AI_Nebula_Nomad_0516005000_texture_fbx@Breathing Idle (1).fbx");
            var suitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Personagens/Character_Using_The_Suit.prefab");
            var enforcerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Personagens/Character_Cybernetic_Enforcer.prefab");
            var nightwatchPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Personagens/Character_Neon_Nightwatch.prefab");
            var operatorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Personagens/Character_NPC_Operator.prefab");

            var entries = new PlayerSkinEntry[]
            {
                new PlayerSkinEntry {
                    skinId = "nomad_default",
                    displayName = "Nebula Nomad",
                    description = "Explorador espacial padrão com capa pressurizada e sensores táticos.",
                    skinPrefab = nomadFbx,
                    catHoldOffset = new Vector3(0.19f, 0.08f, -0.16f),
                    catHoldRotation = new Vector3(17f, 314f, 186f),
                    unlockCondition = "Disponível"
                },
                new PlayerSkinEntry {
                    skinId = "suit_heavy",
                    displayName = "Exo-Combat Suit",
                    description = "Traje exoesqueleto pressurizado para combate orbital pesado.",
                    skinPrefab = suitPrefab,
                    catHoldOffset = new Vector3(0.18f, 0.06f, -0.14f),
                    catHoldRotation = new Vector3(15f, 310f, 185f),
                    unlockCondition = "Disponível"
                },
                new PlayerSkinEntry {
                    skinId = "enforcer_cyber",
                    displayName = "Cybernetic Enforcer",
                    description = "Androide tático com reforço balístico e fibra de carbono.",
                    skinPrefab = enforcerPrefab,
                    catHoldOffset = new Vector3(0.18f, 0.06f, -0.14f),
                    catHoldRotation = new Vector3(15f, 310f, 185f),
                    unlockCondition = "Disponível"
                },
                new PlayerSkinEntry {
                    skinId = "nightwatch_neon",
                    displayName = "Neon Nightwatch",
                    description = "Agente de operações noturnas com iluminação bioluminescente.",
                    skinPrefab = nightwatchPrefab,
                    catHoldOffset = new Vector3(0.18f, 0.06f, -0.14f),
                    catHoldRotation = new Vector3(15f, 310f, 185f),
                    unlockCondition = "Disponível"
                },
                new PlayerSkinEntry {
                    skinId = "npc_operator",
                    displayName = "Tactical Operator",
                    description = "Operador de campo veterano da resistência da Silent City.",
                    skinPrefab = operatorPrefab,
                    catHoldOffset = new Vector3(0.18f, 0.06f, -0.14f),
                    catHoldRotation = new Vector3(15f, 310f, 185f),
                    unlockCondition = "Disponível"
                }
            };

            var so = new SerializedObject(db);
            so.Update();
            var skinsProp = so.FindProperty("skins");
            skinsProp.arraySize = entries.Length;

            for (int i = 0; i < entries.Length; i++)
            {
                var elem = skinsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("skinId").stringValue = entries[i].skinId;
                elem.FindPropertyRelative("displayName").stringValue = entries[i].displayName;
                elem.FindPropertyRelative("description").stringValue = entries[i].description;
                elem.FindPropertyRelative("skinPrefab").objectReferenceValue = entries[i].skinPrefab;
                elem.FindPropertyRelative("catHoldOffset").vector3Value = entries[i].catHoldOffset;
                elem.FindPropertyRelative("catHoldRotation").vector3Value = entries[i].catHoldRotation;
                elem.FindPropertyRelative("unlockCondition").stringValue = entries[i].unlockCondition;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayerSkinAssetCreator] PlayerSkinDatabase successfully built at: " + dbPath);
        }
    }
}
#endif
