using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    public class MetaShopManager : MonoBehaviour
    {
        private static MetaShopManager _instance;
        public static MetaShopManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindFirstObjectByType<MetaShopManager>();
                return _instance;
            }
        }

        [Header("Databases")]
        [SerializeField] private CatRegistrySO _catRegistry;
        [SerializeField] private List<MetaUpgradeDataSO> _availableUpgrades;

        public event Action OnShopStateChanged;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        public IReadOnlyList<CatArchetypeSO> GetAllCats() => _catRegistry?.AllCats;
        public IReadOnlyList<MetaUpgradeDataSO> GetAllUpgrades() => _availableUpgrades;

        public bool TryBuyCat(string catId, int cost)
        {
            if (SaveManager.Instance.IsCatUnlocked(catId)) return false;
            if (SaveManager.Instance.TrySpendResonanceData(cost))
            {
                SaveManager.Instance.UnlockCat(catId);
                OnShopStateChanged?.Invoke();
                return true;
            }
            return false;
        }

        public void EquipCat(string catId)
        {
            if (!SaveManager.Instance.IsCatUnlocked(catId)) return;
            SaveManager.Instance.SetSelectedCat(catId);
            OnShopStateChanged?.Invoke();
        }

        public bool TryBuyUpgrade(MetaUpgradeDataSO upgrade)
        {
            int currentLevel = SaveManager.Instance.GetUpgradeLevel(upgrade.upgradeId);
            if (currentLevel >= upgrade.MaxLevel) return false;

            int cost = upgrade.levelCosts[currentLevel];
            if (SaveManager.Instance.TrySpendResonanceData(cost))
            {
                SaveManager.Instance.SetUpgradeLevel(upgrade.upgradeId, currentLevel + 1);
                OnShopStateChanged?.Invoke();
                return true;
            }
            return false;
        }
    }
}
