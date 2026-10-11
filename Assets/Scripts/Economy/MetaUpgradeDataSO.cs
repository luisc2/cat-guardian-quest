using UnityEngine;

namespace CatKeeper
{
    [CreateAssetMenu(menuName = "CatKeeper/Meta/Upgrade Data", fileName = "NewMetaUpgrade")]
    public class MetaUpgradeDataSO : ScriptableObject
    {
        public string upgradeId;
        public string displayName;
        [TextArea] public string description;
        public Sprite icon;
        
        [Header("Levels (Index 0 = Lvl 1, Index 1 = Lvl 2, Index 2 = Lvl 3)")]
        public int[] levelCosts = { 80, 120, 180 };
        public float[] levelValues = { 0.1f, 0.2f, 0.3f };

        public int MaxLevel => levelCosts.Length;
    }
}
