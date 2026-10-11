using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// InRunWallet — Gerenciador dos Orbs de Entropia durante a partida (In-Run Currency).
    /// Coletados fisicamente no chão (DataFragmentPickup), resetados a cada nova run.
    /// Utilizados para compra das cartas táticas no Quantum Surge.
    /// Estritamente Zero-GC no loop de gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    public class InRunWallet : MonoBehaviour
    {
        public static InRunWallet Instance { get; private set; }

        public static event Action<int> OnOrbsChanged;

        [Header("Runtime State")]
        [SerializeField] private int currentOrbs;

        public int CurrentOrbs => currentOrbs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (FindFirstObjectByType<InRunWallet>() == null)
            {
                GameObject go = new GameObject("InRunWallet", typeof(InRunWallet));
                DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ResetWallet();
        }

        private void Start()
        {
            // Sincroniza com WaveManager caso já tenha fragmentos
            if (WaveManager.Instance != null && currentOrbs == 0 && WaveManager.Instance.DataFragments > 0)
            {
                currentOrbs = WaveManager.Instance.DataFragments;
                OnOrbsChanged?.Invoke(currentOrbs);
            }
        }

        /// <summary>
        /// Adiciona Orbs de Entropia à carteira da partida e notifica a UI.
        /// </summary>
        public void AddOrbs(int amount)
        {
            if (amount <= 0) return;

            currentOrbs += amount;
            OnOrbsChanged?.Invoke(currentOrbs);
            GameEvents.RaiseFragmentsUpdated(currentOrbs);

            // Mantém sincronia bidirecional com o WaveManager para compatibilidade com o HUD legado
            if (WaveManager.Instance != null && WaveManager.Instance.DataFragments != currentOrbs)
            {
                // Sincroniza sem loop infinito
                int diff = currentOrbs - WaveManager.Instance.DataFragments;
                if (diff > 0)
                {
                    WaveManager.Instance.AddDataFragments(diff);
                }
            }
        }

        /// <summary>
        /// Tenta deduzir Orbs de Entropia para compra de cartas táticas.
        /// Retorna true se houver saldo suficiente, false caso contrário.
        /// </summary>
        public bool TrySpendOrbs(int amount)
        {
            if (amount <= 0) return true;
            if (currentOrbs < amount) return false;

            currentOrbs -= amount;
            OnOrbsChanged?.Invoke(currentOrbs);
            GameEvents.RaiseFragmentsUpdated(currentOrbs);

            if (WaveManager.Instance != null && WaveManager.Instance.DataFragments != currentOrbs)
            {
                int diff = WaveManager.Instance.DataFragments - currentOrbs;
                if (diff > 0)
                {
                    WaveManager.Instance.TrySpendDataFragments(diff);
                }
            }

            return true;
        }

        /// <summary>
        /// Reinicia a carteira in-run para zero no início de cada partida.
        /// </summary>
        public void ResetWallet()
        {
            currentOrbs = 0;
            OnOrbsChanged?.Invoke(0);
        }
    }
}
