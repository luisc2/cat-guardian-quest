#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using CatKeeper;
using CatKeeper.Animation;

namespace CatKeeper.Editor
{
    public class CatKeeperSkinSwapper : EditorWindow
    {
        private GameObject _targetSkin;
        private Vector2 _scrollPos;

        private struct SkinOption
        {
            public string DisplayName;
            public string AssetPath;
            public string Description;
        }

        private readonly SkinOption[] _availableSkins = new SkinOption[]
        {
            new SkinOption {
                DisplayName = "Nebula Nomad (Padrão)",
                AssetPath = "Assets/Materials/Meshy_AI_Nebula_Nomad_0516005000_texture_fbx@Breathing Idle (1).fbx",
                Description = "Explorador estelar original com traje pressurizado e capa tática."
            },
            new SkinOption {
                DisplayName = "Character Using The Suit",
                AssetPath = "Assets/Prefabs/Personagens/Character_Using_The_Suit.prefab",
                Description = "Exoesqueleto de combate pesado com armadura completa."
            },
            new SkinOption {
                DisplayName = "Cybernetic Enforcer",
                AssetPath = "Assets/Prefabs/Personagens/Character_Cybernetic_Enforcer.prefab",
                Description = "Androide militar tático de contenção urbana."
            },
            new SkinOption {
                DisplayName = "Neon Nightwatch",
                AssetPath = "Assets/Prefabs/Personagens/Character_Neon_Nightwatch.prefab",
                Description = "Agente furtivo de patrulha com iluminação neon ciano/magenta."
            },
            new SkinOption {
                DisplayName = "NPC Operator",
                AssetPath = "Assets/Prefabs/Personagens/Character_NPC_Operator.prefab",
                Description = "Operador de campo tático da resistência espacial."
            }
        };

        [MenuItem("Tools/CatKeeper/Swap Player Skin", false, 110)]
        public static void ShowWindow()
        {
            var win = GetWindow<CatKeeperSkinSwapper>("Swap Player Skin");
            win.minSize = new Vector2(480, 520);
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8);
            GUILayout.Label("🎮 Troca Rápida de Skins do Personagem", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Como todas as skins e as animações do jogador usam o sistema Humanoid do Mecanim, qualquer personagem compartilha 100% das animações (Idle, Run, Strafing lateral e Morte) perfeitamente!",
                MessageType.Info);

            EditorGUILayout.Space(6);
            GUILayout.Label("Skins Rápidas Prontas:", EditorStyles.boldLabel);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.Height(260));
            foreach (var skin in _availableSkins)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(skin.DisplayName, EditorStyles.boldLabel);
                    if (GUILayout.Button("Equipar Esta Skin", GUILayout.Width(130), GUILayout.Height(24)))
                    {
                        var obj = AssetDatabase.LoadAssetAtPath<GameObject>(skin.AssetPath);
                        if (obj != null)
                        {
                            ApplySkin(obj);
                        }
                        else
                        {
                            EditorUtility.DisplayDialog("Erro", $"Não foi possível encontrar o asset em: {skin.AssetPath}", "OK");
                        }
                    }
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.LabelField(skin.Description, EditorStyles.wordWrappedMiniLabel);
                }
                EditorGUILayout.Space(2);
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(10);
            GUILayout.Label("Ou escolha qualquer Prefab / FBX personalizado:", EditorStyles.boldLabel);
            _targetSkin = (GameObject)EditorGUILayout.ObjectField("Custom Skin:", _targetSkin, typeof(GameObject), false);

            if (GUILayout.Button("Aplicar Skin Customizada", GUILayout.Height(32)))
            {
                if (_targetSkin == null)
                {
                    EditorUtility.DisplayDialog("Aviso", "Por favor selecione ou arraste um Prefab/FBX para o campo acima.", "OK");
                    return;
                }
                ApplySkin(_targetSkin);
            }
        }

        public static void ApplySkin(GameObject skinAsset, bool showDialog = true)
        {
            if (skinAsset == null) return;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                if (showDialog) EditorUtility.DisplayDialog("Erro", "Não foi encontrado nenhum GameObject com a tag 'Player' na cena ativa.", "OK");
                return;
            }

            // Localizar ou preservar o CatHoldPivot, FirePoint e WeaponPivot antes de remover a malha antiga
            Transform oldCatHoldPivot = null;
            Transform firePoint = null;
            Transform weaponPivot = null;
            Transform[] allChildren = player.GetComponentsInChildren<Transform>(true);
            foreach (var t in allChildren)
            {
                if (t != null)
                {
                    if (t.name == "CatHoldPivot") oldCatHoldPivot = t;
                    if (t.name == "FirePoint") firePoint = t;
                    if (t.name == "WeaponPivot") weaponPivot = t;
                }
            }

            if (oldCatHoldPivot != null) oldCatHoldPivot.SetParent(player.transform);
            if (firePoint != null) firePoint.SetParent(player.transform);
            if (weaponPivot != null) weaponPivot.SetParent(player.transform);

            // Remover o visual antigo
            for (int i = player.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = player.transform.GetChild(i);
                if (child == null) continue;
                string cname = child.name;

                // Não deletar elementos essenciais de gameplay
                if (cname == "CatHoldPivot" || cname == "FirePoint" || cname == "WeaponPivot" || cname == "SuitWorklight" || cname == "GameObject")
                    continue;

                if (cname.Contains("Visual") || cname.Contains("Mesh") || cname.Contains("Nomad") || cname.StartsWith("PlayerVisual_") || child.GetComponent<Animator>() != null)
                {
                    DestroyImmediate(child.gameObject);
                }
            }

            // Instanciar novo visual
            GameObject newVisual = (GameObject)PrefabUtility.InstantiatePrefab(skinAsset);
            newVisual.transform.SetParent(player.transform);
            newVisual.name = "PlayerVisual_" + skinAsset.name;
            newVisual.transform.localPosition = Vector3.zero;
            newVisual.transform.localRotation = Quaternion.identity;
            newVisual.transform.localScale = Vector3.one;

            // Encontrar ou configurar o Animator
            Animator animator = newVisual.GetComponentInChildren<Animator>();
            if (animator == null)
            {
                animator = newVisual.AddComponent<Animator>();
            }

            animator.applyRootMotion = false;

            // Carregar o Universal Controller
            UnityEditor.Animations.AnimatorController controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Animations/AC_Player_Nomad.controller");
            animator.runtimeAnimatorController = controller;

            // Religar CatHoldPivot na mão ou antebraço esquerdo do novo modelo se disponível
            if (oldCatHoldPivot != null)
            {
                Transform targetArmBone = null;
                if (animator != null && animator.isHuman)
                {
                    targetArmBone = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm) 
                                 ?? animator.GetBoneTransform(HumanBodyBones.LeftHand);
                }

                if (targetArmBone == null)
                {
                    // Busca por heurística de nomes de ossos
                    foreach (Transform t in newVisual.GetComponentsInChildren<Transform>(true))
                    {
                        string n = t.name.ToLower();
                        if (n.Contains("leftforearm") || n.Contains("leftarm") || n.Contains("left_forearm") || n.Contains("left_arm") || n.Contains("forearm_l"))
                        {
                            targetArmBone = t;
                            break;
                        }
                    }
                }

                if (targetArmBone != null)
                {
                    oldCatHoldPivot.SetParent(targetArmBone);
                    oldCatHoldPivot.localPosition = new Vector3(0.19f, 0.08f, -0.16f);
                    oldCatHoldPivot.localRotation = Quaternion.Euler(17f, 314f, 186f);
                }
                else
                {
                    oldCatHoldPivot.SetParent(newVisual.transform);
                    oldCatHoldPivot.localPosition = new Vector3(-0.3f, 1.2f, 0.4f);
                }
            }

            // Encaixa FirePoint e WeaponPivot no braço direito
            if (firePoint != null || weaponPivot != null)
            {
                Transform rightArmBone = null;
                if (animator != null && animator.isHuman)
                {
                    rightArmBone = animator.GetBoneTransform(HumanBodyBones.RightLowerArm)
                                ?? animator.GetBoneTransform(HumanBodyBones.RightHand);
                }

                if (rightArmBone == null)
                {
                    foreach (Transform t in newVisual.GetComponentsInChildren<Transform>(true))
                    {
                        string n = t.name.ToLower();
                        if (n.Contains("rightforearm") || n.Contains("rightarm") || n.Contains("right_forearm") || n.Contains("forearm_r"))
                        {
                            rightArmBone = t;
                            break;
                        }
                    }
                }

                if (rightArmBone != null)
                {
                    if (firePoint != null)
                    {
                        firePoint.SetParent(rightArmBone);
                        firePoint.localPosition = new Vector3(0.1f, 0.5f, 0.1f);
                        firePoint.localRotation = Quaternion.identity;
                    }
                    if (weaponPivot != null)
                    {
                        weaponPivot.SetParent(rightArmBone);
                        weaponPivot.localPosition = Vector3.zero;
                        weaponPivot.localRotation = Quaternion.identity;
                    }
                }
            }

            // Atualizar PlayerController
            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc != null)
            {
                SerializedObject so = new SerializedObject(pc);
                so.Update();
                so.FindProperty("animator").objectReferenceValue = animator;
                if (oldCatHoldPivot != null)
                {
                    var catVisualProp = so.FindProperty("catInHandVisual");
                    if (catVisualProp != null)
                    {
                        catVisualProp.objectReferenceValue = oldCatHoldPivot.gameObject;
                    }
                }
                so.ApplyModifiedProperties();
            }

            // Atualizar CharacterAnimationBridge
            CharacterAnimationBridge bridge = player.GetComponentInChildren<CharacterAnimationBridge>();
            if (bridge != null)
            {
                SerializedObject so = new SerializedObject(bridge);
                so.Update();
                so.FindProperty("animator").objectReferenceValue = animator;
                so.ApplyModifiedProperties();
            }

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            if (showDialog)
            {
                EditorUtility.DisplayDialog("Sucesso", $"Skin alterada para {skinAsset.name} com sucesso!\nO modelo herdou 100% das animações de movimento, corrida, strafing e morte.", "Excelente!");
            }
        }
    }
}
#endif
