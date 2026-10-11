using System;

namespace CatKeeper
{
    public interface IAuthService
    {
        bool IsAuthenticated { get; }
        string CurrentPlayerId { get; }
        string CurrentDisplayName { get; }

        void Authenticate(Action<bool> onComplete);
        void LinkAccount(string accountId, Action<bool> onComplete);
    }
}
