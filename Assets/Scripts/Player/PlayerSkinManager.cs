using System;
using UnityEngine;
using CatKeeper.Animation;

namespace CatKeeper
{
    [DisallowMultipleComponent]
    public class PlayerSkinManager : MonoBehaviour
    {
        [Header("Skin Database")]
        [SerializeField] private PlayerSkinDatabase skinDatabase;

        [Header("Universal Controller")]
        [SerializeField] private RuntimeAnimatorController universalAnimatorController;

        public event Action<string> OnSkinChanged;

        private GameObject _activeVisualInstance;
        private PlayerController _playerController;
        private CharacterAnimationBridge _animBridge;

        private void Awake()
        {
            _playerController = GetComponent<PlayerController>();
            _animBridge = GetComponentInChildren<CharacterAnimationBridge>();

            if (skinDatabase == null)
            {
                skinDatabase = Resources.Load<PlayerSkinDatabase>("PlayerSkinDatabase");
            }

            if (universalAnimatorController == null)
            {
                universalAnimatorController = Resources.Load<RuntimeAnimatorController>("Animations/AC_Player_Nomad");
            }

            ApplyCurrentSkin();
        }

        public void ApplyCurrentSkin()
        {
            if (skinDatabase == null) return;

            PlayerSkinEntry entry = skinDatabase.GetCurrentSkin();
            if (entry != null)
            {
                ApplySkin(entry);
            }
        }

        public void ApplySkin(string skinId)
        {
            if (skinDatabase == null) return;
            PlayerSkinEntry entry = skinDatabase.GetSkin(skinId);
            if (entry != null)
            {
                skinDatabase.SetSelectedSkin(skinId);
                ApplySkin(entry);
            }
        }

        private void ApplySkin(PlayerSkinEntry entry)
        {
            if (entry == null || entry.skinPrefab == null) return;

            // Encontra e preserva o CatHoldPivot, FirePoint e WeaponPivot
            Transform catHoldPivot = null;
            Transform firePoint = null;
            Transform weaponPivot = null;

            Transform[] children = GetComponentsInChildren<Transform>(true);
            foreach (var t in children)
            {
                if (t != null)
                {
                    if (t.name == "CatHoldPivot") catHoldPivot = t;
                    if (t.name == "FirePoint") firePoint = t;
                    if (t.name == "WeaponPivot") weaponPivot = t;
                }
            }

            if (catHoldPivot != null) catHoldPivot.SetParent(transform);
            if (firePoint != null) firePoint.SetParent(transform);
            if (weaponPivot != null) weaponPivot.SetParent(transform);

            // Remove o visual atual caso já exista
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child == null) continue;
                string cname = child.name;

                if (cname == "CatHoldPivot" || cname == "FirePoint" || cname == "WeaponPivot" || cname == "SuitWorklight" || cname == "GameObject")
                    continue;

                if (cname.Contains("Visual") || cname.Contains("Mesh") || cname.Contains("Nomad") || cname.StartsWith("PlayerVisual_") || child.GetComponent<Animator>() != null)
                {
                    if (Application.isPlaying)
                        Destroy(child.gameObject);
                    else
                        DestroyImmediate(child.gameObject);
                }
            }

            // Instancia a nova skin
            _activeVisualInstance = Instantiate(entry.skinPrefab, transform);
            _activeVisualInstance.name = "PlayerVisual_" + entry.skinId;
            _activeVisualInstance.transform.localPosition = Vector3.zero;
            _activeVisualInstance.transform.localRotation = Quaternion.identity;
            _activeVisualInstance.transform.localScale = Vector3.one;

            // Configura o Animator
            Animator animator = _activeVisualInstance.GetComponentInChildren<Animator>();
            if (animator == null)
            {
                animator = _activeVisualInstance.AddComponent<Animator>();
            }

            animator.applyRootMotion = false;

            if (universalAnimatorController != null)
            {
                animator.runtimeAnimatorController = universalAnimatorController;
            }

            // Encaixa o CatHoldPivot no braço esquerdo da nova skin
            if (catHoldPivot != null)
            {
                Transform leftArmBone = null;
                if (animator != null && animator.isHuman)
                {
                    leftArmBone = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm)
                               ?? animator.GetBoneTransform(HumanBodyBones.LeftHand);
                }

                if (leftArmBone == null)
                {
                    foreach (Transform t in _activeVisualInstance.GetComponentsInChildren<Transform>(true))
                    {
                        string n = t.name.ToLower();
                        if (n.Contains("leftforearm") || n.Contains("leftarm") || n.Contains("left_forearm") || n.Contains("forearm_l"))
                        {
                            leftArmBone = t;
                            break;
                        }
                    }
                }

                if (leftArmBone != null)
                {
                    catHoldPivot.SetParent(leftArmBone);
                    catHoldPivot.localPosition = entry.catHoldOffset;
                    catHoldPivot.localRotation = Quaternion.Euler(entry.catHoldRotation);
                }
                else
                {
                    catHoldPivot.SetParent(_activeVisualInstance.transform);
                    catHoldPivot.localPosition = new Vector3(-0.3f, 1.2f, 0.4f);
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
                    foreach (Transform t in _activeVisualInstance.GetComponentsInChildren<Transform>(true))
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
                        firePoint.localPosition = new Vector3(0.1f, 0.5f, 0.1f); // Default offset, adjust as needed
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

            // Atualiza PlayerController e Bridge
            if (_playerController != null)
            {
                // Via reflexão ou SerializedObject se no editor, ou campo caso acessível
                var field = typeof(PlayerController).GetField("animator", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null) field.SetValue(_playerController, animator);

                if (catHoldPivot != null)
                {
                    var catVisualField = typeof(PlayerController).GetField("catInHandVisual", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (catVisualField != null) catVisualField.SetValue(_playerController, catHoldPivot.gameObject);
                }
            }

            if (_animBridge != null)
            {
                var field = typeof(CharacterAnimationBridge).GetField("animator", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null) field.SetValue(_animBridge, animator);
            }

            OnSkinChanged?.Invoke(entry.skinId);
        }
    }
}
