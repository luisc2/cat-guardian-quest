using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.UI
{
    public class SkinSelectorUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerSkinDatabase skinDatabase;
        [SerializeField] private Transform skinsContainer;

        [Header("Colors")]
        private static readonly Color ColorEquipped = new Color(0.10f, 0.90f, 0.45f, 1f); // Verde
        private static readonly Color ColorEquip = new Color(0.00f, 0.85f, 1f, 1f);       // Ciano

        private readonly List<Button> _equipButtons = new List<Button>();
        private readonly List<string> _buttonSkinIds = new List<string>();

        private void Awake()
        {
            if (skinDatabase == null)
            {
                skinDatabase = Resources.Load<PlayerSkinDatabase>("PlayerSkinDatabase");
            }
        }

        private void OnEnable()
        {
            RefreshUI();
        }

        public void RefreshUI()
        {
            if (skinDatabase == null || skinsContainer == null) return;

            string currentSkinId = skinDatabase.GetCurrentSkin() != null 
                ? skinDatabase.GetCurrentSkin().skinId 
                : PlayerSkinDatabase.DEFAULT_SKIN_ID;

            for (int i = 0; i < _equipButtons.Count; i++)
            {
                var btn = _equipButtons[i];
                var sId = _buttonSkinIds[i];

                if (btn == null) continue;

                var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
                var img = btn.GetComponent<Image>();

                bool isSelected = (sId == currentSkinId);

                if (txt != null)
                {
                    txt.text = isSelected ? "EQUIPADO" : "EQUIPAR";
                }

                if (img != null)
                {
                    img.color = isSelected ? ColorEquipped : ColorEquip;
                }

                btn.interactable = !isSelected;
            }
        }

        public void RegisterSkinButton(Button btn, string skinId)
        {
            if (btn == null || string.IsNullOrEmpty(skinId)) return;

            _equipButtons.Add(btn);
            _buttonSkinIds.Add(skinId);

            btn.onClick.AddListener(() =>
            {
                SelectSkin(skinId);
            });
        }

        public void SelectSkin(string skinId)
        {
            if (skinDatabase != null)
            {
                skinDatabase.SetSelectedSkin(skinId);
            }

            // Notifica o Player em cena caso ativo
            var skinMgr = FindFirstObjectByType<PlayerSkinManager>();
            if (skinMgr != null)
            {
                skinMgr.ApplySkin(skinId);
            }

            RefreshUI();
        }
    }
}
