using UnityEngine;
using TMPro;

namespace CatKeeper
{
    public class PlayerProfileUI : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _playerIdText;
        [SerializeField] private TextMeshProUGUI _displayNameText;
        
        [Header("Account Linking")]
        [SerializeField] private GameObject _linkAccountButton;
        [SerializeField] private GameObject _linkedBadge;

        private void OnEnable()
        {
            UpdateUI();
        }

        private void UpdateUI()
        {
            if (AuthManager.Instance != null && AuthManager.Instance.IsAuthenticated)
            {
                if (_playerIdText != null)
                {
                    _playerIdText.text = $"ID: {AuthManager.Instance.PlayerId}";
                }

                if (_displayNameText != null)
                {
                    _displayNameText.text = AuthManager.Instance.DisplayName;
                }
                
                // Show link button if not claimed yet, else show badge
                bool isLinked = SaveManager.Instance.LinkedRewardClaimed;
                if (_linkAccountButton != null) _linkAccountButton.SetActive(!isLinked);
                if (_linkedBadge != null) _linkedBadge.SetActive(isLinked);
            }
            else
            {
                if (_playerIdText != null) _playerIdText.text = "ID: Unknown";
                if (_displayNameText != null) _displayNameText.text = "Guest";
            }
        }

        // Called via UI Button
        public void OnLinkAccountPressed()
        {
            // Simulate OAuth / native login process callback
            string simulatedExternalId = "CloudUser_" + System.Guid.NewGuid().ToString().Substring(0, 6);
            AuthManager.Instance.LinkAccount(simulatedExternalId);
            
            // Refresh UI after linking
            UpdateUI();
        }
    }
}
