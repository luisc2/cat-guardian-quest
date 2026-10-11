using System;
using UnityEngine;

namespace CatKeeper
{
    [DisallowMultipleComponent]
    public class AuthManager : MonoBehaviour
    {
        private static AuthManager _instance;
        public static AuthManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<AuthManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("AuthManager", typeof(AuthManager));
                        _instance = go.GetComponent<AuthManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        private IAuthService _authService;
        
        public bool IsAuthenticated => _authService != null && _authService.IsAuthenticated;
        public string PlayerId => _authService?.CurrentPlayerId;
        public string DisplayName => _authService?.CurrentDisplayName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (FindFirstObjectByType<AuthManager>() == null)
            {
                GameObject go = new GameObject("AuthManager", typeof(AuthManager));
                DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            _authService = new LocalGuestAuthService();
        }

        private void Start()
        {
            // Auto authenticate on boot
            AuthenticateSilent();
        }

        public void AuthenticateSilent()
        {
            if (IsAuthenticated) return;

            _authService.Authenticate(success =>
            {
                if (success)
                {
                    Debug.Log($"[AuthManager] Silent Authentication Successful! ID: {PlayerId}");
                }
                else
                {
                    Debug.LogError("[AuthManager] Silent Authentication Failed.");
                }
            });
        }

        public void LinkAccount(string accountId)
        {
            _authService.LinkAccount(accountId, success =>
            {
                if (success)
                {
                    Debug.Log($"[AuthManager] Account Linked Successfully: {PlayerId}");
                    GrantLinkRewardIfNeeded();
                }
                else
                {
                    Debug.LogError("[AuthManager] Account Link Failed.");
                }
            });
        }

        private void GrantLinkRewardIfNeeded()
        {
            if (!SaveManager.Instance.LinkedRewardClaimed)
            {
                SaveManager.Instance.AddResonanceData(150);
                SaveManager.Instance.SaveLinkedAccountRewardClaimed();
                Debug.Log("<color=green>[AuthManager]</color> One-time account link reward granted: +150 Resonance Data!");
            }
        }
    }
}
