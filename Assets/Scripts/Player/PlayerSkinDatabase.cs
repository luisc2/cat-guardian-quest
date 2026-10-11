using System;
using UnityEngine;

namespace CatKeeper
{
    [Serializable]
    public class PlayerSkinEntry
    {
        public string skinId;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public GameObject skinPrefab;
        public Vector3 catHoldOffset = new Vector3(0.19f, 0.08f, -0.16f);
        public Vector3 catHoldRotation = new Vector3(17f, 314f, 186f);
        public string unlockCondition = "Livre para todos os agentes";
    }

    [CreateAssetMenu(fileName = "PlayerSkinDatabase", menuName = "CatKeeper/Player Skin Database")]
    public class PlayerSkinDatabase : ScriptableObject
    {
        public const string PREF_KEY_SELECTED_SKIN = "CK_SELECTED_PLAYER_SKIN";
        public const string DEFAULT_SKIN_ID = "nomad_default";

        [SerializeField] private PlayerSkinEntry[] skins = new PlayerSkinEntry[0];

        public PlayerSkinEntry[] Skins => skins;

        public PlayerSkinEntry GetSkin(string id)
        {
            if (skins == null || skins.Length == 0) return null;
            for (int i = 0; i < skins.Length; i++)
            {
                if (skins[i] != null && skins[i].skinId == id)
                    return skins[i];
            }
            return skins[0];
        }

        public PlayerSkinEntry GetCurrentSkin()
        {
            string id = PlayerPrefs.GetString(PREF_KEY_SELECTED_SKIN, DEFAULT_SKIN_ID);
            return GetSkin(id);
        }

        public void SetSelectedSkin(string id)
        {
            PlayerPrefs.SetString(PREF_KEY_SELECTED_SKIN, id);
            PlayerPrefs.Save();
        }
    }
}
