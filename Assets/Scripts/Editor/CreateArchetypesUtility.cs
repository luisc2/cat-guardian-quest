using UnityEngine;
using UnityEditor;
using CatKeeper;

namespace CatKeeper.Editor
{
    public static class CreateArchetypesUtility
    {
        [MenuItem("CatKeeper/Create Default Archetypes")]
        public static void CreateDefaultArchetypes()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings/Archetypes"))
            {
                AssetDatabase.CreateFolder("Assets/Settings", "Archetypes");
            }

            // 1. TAURIEL-01
            var taurielPulse = AssetDatabase.LoadAssetAtPath<TaurielPulseBehaviorSO>("Assets/Settings/Archetypes/TaurielPulseBehavior.asset");
            if (taurielPulse == null)
            {
                taurielPulse = ScriptableObject.CreateInstance<TaurielPulseBehaviorSO>();
                AssetDatabase.CreateAsset(taurielPulse, "Assets/Settings/Archetypes/TaurielPulseBehavior.asset");
            }

            var taurielArch = AssetDatabase.LoadAssetAtPath<CatArchetypeSO>("Assets/Settings/Archetypes/TAURIEL01_Archetype.asset");
            if (taurielArch == null)
            {
                taurielArch = ScriptableObject.CreateInstance<CatArchetypeSO>();
                AssetDatabase.CreateAsset(taurielArch, "Assets/Settings/Archetypes/TAURIEL01_Archetype.asset");
            }

            var soTauriel = new SerializedObject(taurielArch);
            soTauriel.FindProperty("archetypeName").stringValue = "TAURIEL-01";
            soTauriel.FindProperty("description").stringValue = "O Simbiótico Instável — emite ondas de choque de ressonância a cada 5 eliminações em seus braços, atordoando ameaças e restaurando estabilidade.";
            soTauriel.FindProperty("themeColor").colorValue = new Color(0.1f, 0.9f, 1f, 1f);
            soTauriel.FindProperty("passiveBehavior").objectReferenceValue = taurielPulse;
            soTauriel.FindProperty("maxContainmentLinks").intValue = 3;
            soTauriel.FindProperty("damagePerContainmentLink").floatValue = 15f;
            soTauriel.FindProperty("linkRegenDelay").floatValue = 4.0f;
            soTauriel.FindProperty("linkRegenRate").floatValue = 3.0f;
            soTauriel.FindProperty("stabilityDrainPerSecond").floatValue = 0.5f;
            soTauriel.ApplyModifiedProperties();

            // 2. BASTET-V
            var bastetShield = AssetDatabase.LoadAssetAtPath<BastetShieldBehaviorSO>("Assets/Settings/Archetypes/BastetShieldBehavior.asset");
            if (bastetShield == null)
            {
                bastetShield = ScriptableObject.CreateInstance<BastetShieldBehaviorSO>();
                AssetDatabase.CreateAsset(bastetShield, "Assets/Settings/Archetypes/BastetShieldBehavior.asset");
            }

            var bastetArch = AssetDatabase.LoadAssetAtPath<CatArchetypeSO>("Assets/Settings/Archetypes/BASTETV_Archetype.asset");
            if (bastetArch == null)
            {
                bastetArch = ScriptableObject.CreateInstance<CatArchetypeSO>();
                AssetDatabase.CreateAsset(bastetArch, "Assets/Settings/Archetypes/BASTETV_Archetype.asset");
            }

            var soBastet = new SerializedObject(bastetArch);
            soBastet.FindProperty("archetypeName").stringValue = "BASTET-V";
            soBastet.FindProperty("description").stringValue = "O Pacto do Guardião — projeta barreira cinética que absorve 40% do dano recebido em um pool de 80 HP, convertendo impacto em dreno de estabilidade.";
            soBastet.FindProperty("themeColor").colorValue = new Color(1.0f, 0.75f, 0.1f, 1f);
            soBastet.FindProperty("passiveBehavior").objectReferenceValue = bastetShield;
            soBastet.FindProperty("maxContainmentLinks").intValue = 3;
            soBastet.FindProperty("damagePerContainmentLink").floatValue = 15f;
            soBastet.FindProperty("linkRegenDelay").floatValue = 4.0f;
            soBastet.FindProperty("linkRegenRate").floatValue = 3.0f;
            soBastet.FindProperty("stabilityDrainPerSecond").floatValue = 0.5f;
            soBastet.ApplyModifiedProperties();

            // 3. NIKOLA-X
            var nikolaArsenal = AssetDatabase.LoadAssetAtPath<NikolaArsenalBehaviorSO>("Assets/Settings/Archetypes/NikolaArsenalBehavior.asset");
            if (nikolaArsenal == null)
            {
                nikolaArsenal = ScriptableObject.CreateInstance<NikolaArsenalBehaviorSO>();
                AssetDatabase.CreateAsset(nikolaArsenal, "Assets/Settings/Archetypes/NikolaArsenalBehavior.asset");
            }

            var nikolaArch = AssetDatabase.LoadAssetAtPath<CatArchetypeSO>("Assets/Settings/Archetypes/NIKOLAX_Archetype.asset");
            if (nikolaArch == null)
            {
                nikolaArch = ScriptableObject.CreateInstance<CatArchetypeSO>();
                AssetDatabase.CreateAsset(nikolaArch, "Assets/Settings/Archetypes/NIKOLAX_Archetype.asset");
            }

            var soNikola = new SerializedObject(nikolaArch);
            soNikola.FindProperty("archetypeName").stringValue = "NIKOLA-X";
            soNikola.FindProperty("description").stringValue = "Arsenal Infundido — sincroniza o núcleo quântico com as armas e capacitores de esquiva (-25% recarga, -20% cooldown do dash, +20% dano).";
            soNikola.FindProperty("themeColor").colorValue = new Color(0.85f, 0.2f, 1.0f, 1f);
            soNikola.FindProperty("passiveBehavior").objectReferenceValue = nikolaArsenal;
            soNikola.FindProperty("maxContainmentLinks").intValue = 3;
            soNikola.FindProperty("damagePerContainmentLink").floatValue = 15f;
            soNikola.FindProperty("linkRegenDelay").floatValue = 4.0f;
            soNikola.FindProperty("linkRegenRate").floatValue = 3.0f;
            soNikola.FindProperty("stabilityDrainPerSecond").floatValue = 0.5f;
            soNikola.ApplyModifiedProperties();

            AssetDatabase.SaveAssets();

            // Wire default archetype to CatSystem on active scene
            var catSys = Object.FindAnyObjectByType<CatSystem>();
            if (catSys != null)
            {
                var soCat = new SerializedObject(catSys);
                var prop = soCat.FindProperty("currentArchetype");
                if (prop != null)
                {
                    prop.objectReferenceValue = taurielArch;
                    soCat.ApplyModifiedProperties();
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(catSys.gameObject.scene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(catSys.gameObject.scene);
                    Debug.Log("<color=green>[CreateArchetypesUtility]</color> Successfully configured and assigned TAURIEL-01 default archetype to CatSystem!");
                }
            }
        }
    }
}
