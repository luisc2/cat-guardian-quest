using UnityEngine;
using TMPro;
using System.Text;

namespace CatKeeper
{
    public class QuantumHangarUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _resonanceDataText;
        private StringBuilder _sb = new StringBuilder(32);

        private void OnEnable()
        {
            if (MetaShopManager.Instance != null)
                MetaShopManager.Instance.OnShopStateChanged += RefreshUI;
                
            RefreshUI();
        }

        private void OnDisable()
        {
            if (MetaShopManager.Instance != null)
                MetaShopManager.Instance.OnShopStateChanged -= RefreshUI;
        }

        private void RefreshUI()
        {
            if (_resonanceDataText != null && SaveManager.Instance != null)
            {
                _sb.Clear();
                _sb.Append(SaveManager.Instance.TotalResonanceData).Append(" <color=#00FFFF>ORBS</color>");
                _resonanceDataText.text = _sb.ToString();
            }
            
            // Re-render item buttons here (placeholder for actual UI binding)
            // e.g. foreach button in catList: update Lock/Equip states
        }
        
        // Example button callback
        public void OnEquipCatClicked(string catId)
        {
            MetaShopManager.Instance.EquipCat(catId);
        }
    }
}
