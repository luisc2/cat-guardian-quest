using System;
using UnityEngine;

namespace CatKeeper
{
    public class LocalGuestAuthService : IAuthService
    {
        public bool IsAuthenticated { get; private set; }
        public string CurrentPlayerId { get; private set; }
        public string CurrentDisplayName { get; private set; }

        public void Authenticate(Action<bool> onComplete)
        {
            // Try to load from SaveManager
            string savedId = SaveManager.Instance.GuestId;
            string savedName = SaveManager.Instance.DisplayName;

            if (string.IsNullOrEmpty(savedId))
            {
                // Generate new guest ID
                savedId = "Guardião-" + Guid.NewGuid().ToString().Substring(0, 4).ToUpper();
                savedName = "Jogador Convidado";
                
                SaveManager.Instance.SaveGuestIdentity(savedId, savedName);
                Debug.Log($"[LocalGuestAuth] New Guest Created: {savedId}");
            }
            else
            {
                Debug.Log($"[LocalGuestAuth] Guest Loaded: {savedId}");
            }

            CurrentPlayerId = savedId;
            CurrentDisplayName = savedName;
            IsAuthenticated = true;
            
            onComplete?.Invoke(true);
        }

        public void LinkAccount(string accountId, Action<bool> onComplete)
        {
            // This is a placeholder for future cloud linking logic (e.g., Google Play, Apple, PlayFab)
            Debug.Log($"[LocalGuestAuth] Linking account: {accountId}");
            
            // For now, we simulate a successful linking
            // You'd update the DisplayName based on the linked profile if needed
            CurrentPlayerId = accountId;
            CurrentDisplayName = "Linked Player";
            
            SaveManager.Instance.SaveGuestIdentity(CurrentPlayerId, CurrentDisplayName);
            
            onComplete?.Invoke(true);
        }
    }
}

