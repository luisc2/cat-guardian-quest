using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// QuantumSurgeController — Adaptador de retrocompatibilidade para QuantumSurgeManager.
    /// Redireciona chamadas legadas diretamente ao QuantumSurgeManager.
    /// </summary>
    public class QuantumSurgeController : MonoBehaviour
    {
        public static QuantumSurgeController Instance
        {
            get
            {
                if (_legacyInstance == null)
                {
                    _legacyInstance = FindFirstObjectByType<QuantumSurgeController>();
                }
                return _legacyInstance;
            }
        }
        private static QuantumSurgeController _legacyInstance;

        public static event Action<List<QuantumSurgeCardSO>, int> OnSurgeOpened
        {
            add => _legacySurgeOpened += value;
            remove => _legacySurgeOpened -= value;
        }
        private static Action<List<QuantumSurgeCardSO>, int> _legacySurgeOpened;

        public static event Action OnSurgeClosed
        {
            add => QuantumSurgeManager.OnSurgeClosed += value;
            remove => QuantumSurgeManager.OnSurgeClosed -= value;
        }

        public static event Action<QuantumSurgeCardSO> OnCardPurchased
        {
            add => QuantumSurgeManager.OnCardPurchased += value;
            remove => QuantumSurgeManager.OnCardPurchased -= value;
        }

        public int PurchasesMade => QuantumSurgeManager.Instance != null ? QuantumSurgeManager.Instance.PurchasesMade : 0;
        public int CurrentPrice => QuantumSurgeManager.Instance != null ? QuantumSurgeManager.Instance.CurrentPrice : 15;
        public bool IsSurgeOpen => QuantumSurgeManager.Instance != null && QuantumSurgeManager.Instance.IsSurgeOpen;

        private void Awake()
        {
            _legacyInstance = this;
            QuantumSurgeManager.OnSurgeOpened += HandleManagerSurgeOpened;
        }

        private void OnDestroy()
        {
            QuantumSurgeManager.OnSurgeOpened -= HandleManagerSurgeOpened;
        }

        private void HandleManagerSurgeOpened(List<QuantumSurgeCardSO> cards, int price, int rerollCost)
        {
            _legacySurgeOpened?.Invoke(cards, price);
        }

        public void TriggerSurge() => QuantumSurgeManager.Instance?.TriggerSurge();
        public bool BuyCard(QuantumSurgeCardSO card) => QuantumSurgeManager.Instance != null && QuantumSurgeManager.Instance.BuyCard(card);
        public void SkipCardSelection() => QuantumSurgeManager.Instance?.SkipCardSelection();
        public void CloseSurge() => QuantumSurgeManager.Instance?.CloseSurge();
    }
}
