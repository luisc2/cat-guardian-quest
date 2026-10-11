using System;
using System.Collections.Generic;
using UnityEngine;
using CatKeeper.Combat;
using CatKeeper.Core;
using CatKeeper.Player;

namespace CatKeeper
{
    /// <summary>
    /// QuantumSurgeManager — Núcleo de regras e engine do sistema Quantum Surge.
    /// Gerencia sorteio ponderado de cartas, custos progressivos, taxa de reroll,
    /// controle de pausa em Time.timeScale = 0f e modificadores estáticos Zero-GC.
    /// </summary>
    [DisallowMultipleComponent]
    public class QuantumSurgeManager : MonoBehaviour
    {
        public static QuantumSurgeManager Instance { get; private set; }

        [Header("Economia e Preços")]
        [Tooltip("Preço inicial da primeira compra de carta na partida.")]
        [SerializeField] private int basePrice = 15;
        [Tooltip("Acréscimo de custo a cada compra efetuada.")]
        [SerializeField] private int priceIncrement = 15;
        [Tooltip("Preço base para rerrolar as 3 opções de cartas.")]
        [SerializeField] private int baseRerollPrice = 10;
        [Tooltip("Acréscimo no custo de reroll a cada uso no mesmo Surge.")]
        [SerializeField] private int rerollPriceIncrement = 5;

        [Header("Gatilhos de Marcos de Onda")]
        [Tooltip("Ondas ao final das quais o Quantum Surge é ativado.")]
        [SerializeField] private int[] milestoneWaves = new int[] { 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26, 28, 30 };

        [Header("Catálogo de Cartas")]
        [SerializeField] private List<QuantumSurgeCardSO> cardPool = new List<QuantumSurgeCardSO>();

        // ── Eventos Desacoplados ───────────────────────────────────────────────
        public static event Action<List<QuantumSurgeCardSO>, int, int> OnSurgeOpened; // cartas, preço compra, custo reroll
        public static event Action OnSurgeClosed;
        public static event Action<QuantumSurgeCardSO> OnCardPurchased;
        public static event Action OnCardsRerolled;

        // ── Modificadores Ativos da Run (Zero-GC em Gameplay) ──────────────────
        public static float FireRateBonusPercent { get; private set; }
        public static float DamageBonusPercent { get; private set; }
        public static float VacuumStabilityDrainReduction { get; private set; }
        public static float MoveSpeedBonusPercent { get; private set; }
        public static bool HasKineticResonance { get; private set; }
        public static int BonusLaserRicochets { get; private set; }
        public static float PedestalAttractionRadiusBonus { get; private set; }
        public static bool HasEntropyShield { get; private set; }
        public static float EntropyShieldCooldown { get; private set; } = 25f;
        public static float LastEntropyShieldTriggerTime { get; set; } = -999f;
        public static float ActiveReloadZoneBonus { get; private set; }
        public static bool HasCriticalExplosion { get; private set; }
        public static float EntropyOrbMagnetMultiplier { get; private set; } = 1f;
        public static bool HasFelineSingularity { get; private set; }

        // ── Estado em Tempo de Execução ────────────────────────────────────────
        public int PurchasesMade { get; private set; }
        public int CurrentPrice => basePrice + (PurchasesMade * priceIncrement);
        private int _rerollsInCurrentSurge = 0;
        public int CurrentRerollPrice => baseRerollPrice + (_rerollsInCurrentSurge * rerollPriceIncrement);
        public bool IsSurgeOpen { get; private set; }

        private readonly List<QuantumSurgeCardSO> _activeCardsAcquired = new List<QuantumSurgeCardSO>();
        private readonly List<QuantumSurgeCardSO> _currentDrawnCards = new List<QuantumSurgeCardSO>(3);

        private PlayerController _cachedPlayer;
        private PlayerCombat _cachedCombat;
        private CatSystem _cachedCatSystem;
        private CatTossController _cachedToss;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (FindFirstObjectByType<QuantumSurgeManager>() == null)
            {
                GameObject go = new GameObject("QuantumSurgeManager", typeof(QuantumSurgeManager));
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
            InitializeDefaultPoolIfNeeded();
        }

        private void OnEnable()
        {
            WaveManager.OnWaveCompleted += HandleWaveCompleted;
            WaveManager.OnWaveStarted   += HandleWaveStarted;
            SessionManager.OnGameEnded  += HandleGameEnded;
        }

        private void OnDisable()
        {
            WaveManager.OnWaveCompleted -= HandleWaveCompleted;
            WaveManager.OnWaveStarted   -= HandleWaveStarted;
            SessionManager.OnGameEnded  -= HandleGameEnded;

            if (IsSurgeOpen)
            {
                Time.timeScale = 1f;
            }
        }

        private void Start()
        {
            ResetRunProgress();
        }

        public void ResetRunProgress()
        {
            PurchasesMade = 0;
            _rerollsInCurrentSurge = 0;
            _activeCardsAcquired.Clear();
            _currentDrawnCards.Clear();
            IsSurgeOpen = false;
            ResetStaticModifiers();
        }

        public static void ResetStaticModifiers()
        {
            FireRateBonusPercent = 0f;
            DamageBonusPercent = 0f;
            VacuumStabilityDrainReduction = 0f;
            MoveSpeedBonusPercent = 0f;
            HasKineticResonance = false;
            BonusLaserRicochets = 0;
            PedestalAttractionRadiusBonus = 0f;
            HasEntropyShield = false;
            LastEntropyShieldTriggerTime = -999f;
            ActiveReloadZoneBonus = 0f;
            HasCriticalExplosion = false;
            EntropyOrbMagnetMultiplier = 1f;
            HasFelineSingularity = false;
        }

        private void HandleWaveStarted(int _)
        {
            if (IsSurgeOpen)
            {
                CloseSurge();
            }
        }

        private void HandleGameEnded(bool _)
        {
            if (IsSurgeOpen)
            {
                CloseSurge();
            }
        }

        private void HandleWaveCompleted(int _)
        {
            if (WaveManager.Instance == null) return;
            int waveJustFinished = WaveManager.Instance.CurrentWave;

            if (IsMilestoneWave(waveJustFinished))
            {
                TriggerSurge();
            }
        }

        public bool IsMilestoneWave(int wave)
        {
            if (wave <= 0) return false;
            if (milestoneWaves == null || milestoneWaves.Length == 0)
                return wave % 2 == 0;

            for (int i = 0; i < milestoneWaves.Length; i++)
            {
                if (milestoneWaves[i] == wave) return true;
            }

            return wave % 2 == 0;
        }

        /// <summary>
        /// Abre a interface do Quantum Surge, pausando a partida.
        /// </summary>
        public void TriggerSurge()
        {
            if (IsSurgeOpen) return;

            _rerollsInCurrentSurge = 0;
            DrawCardsWeighted(3);

            IsSurgeOpen = true;
            Time.timeScale = 0f;

            OnSurgeOpened?.Invoke(_currentDrawnCards, CurrentPrice, CurrentRerollPrice);
            MobileHaptics.TriggerLightImpact();
            Debug.Log($"<color=magenta>[QuantumSurgeManager]</color> SURGE ABERTO! Custo: {CurrentPrice} Orbs | Reroll: {CurrentRerollPrice} Orbs.");
        }

        /// <summary>
        /// Sorteia cartas com pesos por raridade: Comum (60%), Rara (30%), Quantum Overload (10%).
        /// Garante 3 cartas distintas sem repetição.
        /// </summary>
        public void DrawCardsWeighted(int count)
        {
            _currentDrawnCards.Clear();
            if (cardPool.Count == 0) return;

            List<QuantumSurgeCardSO> candidates = new List<QuantumSurgeCardSO>(cardPool);
            int toDraw = Mathf.Min(count, candidates.Count);

            for (int i = 0; i < toDraw; i++)
            {
                if (candidates.Count == 0) break;

                // Sorteio ponderado
                float roll = UnityEngine.Random.value;
                CardRarity targetRarity;
                if (roll < 0.60f)
                    targetRarity = CardRarity.Common;
                else if (roll < 0.90f)
                    targetRarity = CardRarity.Rare;
                else
                    targetRarity = CardRarity.QuantumOverload;

                // Filtra candidatos da raridade escolhida
                List<QuantumSurgeCardSO> matching = new List<QuantumSurgeCardSO>();
                for (int c = 0; c < candidates.Count; c++)
                {
                    if (candidates[c].Rarity == targetRarity)
                        matching.Add(candidates[c]);
                }

                QuantumSurgeCardSO chosen;
                if (matching.Count > 0)
                {
                    chosen = matching[UnityEngine.Random.Range(0, matching.Count)];
                }
                else
                {
                    // Fallback para qualquer uma das restantes
                    chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                }

                _currentDrawnCards.Add(chosen);
                candidates.Remove(chosen);
            }
        }

        /// <summary>
        /// Rerrola as 3 cartas mediante pagamento de Orbs de Entropia.
        /// </summary>
        public bool RerollCards()
        {
            if (!IsSurgeOpen) return false;

            int cost = CurrentRerollPrice;
            if (InRunWallet.Instance == null || !InRunWallet.Instance.TrySpendOrbs(cost))
            {
                Debug.LogWarning("[QuantumSurgeManager] Orbs insuficientes para Reroll.");
                MobileHaptics.TriggerHeavyWarning();
                return false;
            }

            _rerollsInCurrentSurge++;
            DrawCardsWeighted(3);

            MobileHaptics.TriggerLightImpact();
            OnCardsRerolled?.Invoke();
            OnSurgeOpened?.Invoke(_currentDrawnCards, CurrentPrice, CurrentRerollPrice);

            Debug.Log($"<color=cyan>[QuantumSurgeManager]</color> Cartas rerroladas! Novo custo de Reroll: {CurrentRerollPrice} Orbs.");
            return true;
        }

        /// <summary>
        /// Efetua a compra da carta, cobra a carteira, aplica o modificador e fecha o modal.
        /// </summary>
        public bool BuyCard(QuantumSurgeCardSO selectedCard)
        {
            if (!IsSurgeOpen || selectedCard == null) return false;

            int price = CurrentPrice;
            if (InRunWallet.Instance == null || !InRunWallet.Instance.TrySpendOrbs(price))
            {
                Debug.LogWarning("[QuantumSurgeManager] Orbs insuficientes para aquisição de carta.");
                MobileHaptics.TriggerHeavyWarning();
                return false;
            }

            ResolveReferences();
            selectedCard.ApplyEffect(_cachedPlayer, _cachedCombat, _cachedCatSystem, _cachedToss);

            _activeCardsAcquired.Add(selectedCard);
            PurchasesMade++;

            MobileHaptics.TriggerHeavyImpact();
            OnCardPurchased?.Invoke(selectedCard);

            CloseSurge();
            return true;
        }

        public void SkipCardSelection()
        {
            if (!IsSurgeOpen) return;

            MobileHaptics.TriggerLightImpact();
            Debug.Log("<color=yellow>[QuantumSurgeManager]</color> Seleção de carta pulada. Orbs preservados.");
            CloseSurge();
        }

        public void CloseSurge()
        {
            if (!IsSurgeOpen) return;

            IsSurgeOpen = false;
            Time.timeScale = 1f;
            OnSurgeClosed?.Invoke();
        }

        /// <summary>
        /// Aplica os 12 efeitos e armazena os modificadores estáticos Zero-GC.
        /// </summary>
        public void ApplyCardModifiers(QuantumSurgeCardSO card, PlayerController player, PlayerCombat combat, CatSystem catSystem, CatTossController tossController)
        {
            if (card == null) return;
            float val = card.ModifierValue;

            switch (card.EffectType)
            {
                case CardEffectType.SynapticOverclock:
                    FireRateBonusPercent += val;
                    combat?.UpgradeFireRate(val * 0.15f);
                    Debug.Log($"<color=cyan>[QuantumSurge]</color> Overclock Sináptico: +{val * 100f:F0}% Cadência de Tiro.");
                    break;

                case CardEffectType.PositronLead:
                    DamageBonusPercent += val;
                    combat?.UpgradeBaseDamage(val * 15f);
                    Debug.Log($"<color=cyan>[QuantumSurge]</color> Chumbo de Pósitrons: +{val * 100f:F0}% Dano de Projéteis.");
                    break;

                case CardEffectType.VacuumStabilizer:
                    VacuumStabilityDrainReduction = Mathf.Clamp(VacuumStabilityDrainReduction + val, 0f, 0.85f);
                    catSystem?.RestoreStability(25f);
                    Debug.Log($"<color=cyan>[QuantumSurge]</color> Estabilizador de Vácuo: -{val * 100f:F0}% perda de estabilidade.");
                    break;

                case CardEffectType.ZeroPointThrust:
                    MoveSpeedBonusPercent += val;
                    player?.UpgradeCarrierAgility(val);
                    Debug.Log($"<color=cyan>[QuantumSurge]</color> Impulso de Ponto Zero: +{val * 100f:F0}% Velocidade.");
                    break;

                case CardEffectType.KineticResonance:
                    HasKineticResonance = true;
                    Debug.Log("<color=cyan>[QuantumSurge]</color> Ressonância Cinética: Dash agora emite ondas de repulsão!");
                    break;

                case CardEffectType.QuantumCoil:
                    BonusLaserRicochets += Mathf.Max(1, Mathf.RoundToInt(val));
                    Debug.Log($"<color=cyan>[QuantumSurge]</color> Bobina Quântica: Laser ricocheteia em +{Mathf.RoundToInt(val)} alvo(s)!");
                    break;

                case CardEffectType.ContainmentField:
                    PedestalAttractionRadiusBonus += val;
                    Debug.Log($"<color=cyan>[QuantumSurge]</color> Campo de Contenção: +{val:F1}m no raio de atração do pedestal!");
                    break;

                case CardEffectType.EntropyShield:
                    HasEntropyShield = true;
                    Debug.Log("<color=cyan>[QuantumSurge]</color> Escudo de Entropia ativado (bloqueia forçador de drop a cada 25s)!");
                    break;

                case CardEffectType.HyperReload:
                    ActiveReloadZoneBonus += val;
                    Debug.Log($"<color=cyan>[QuantumSurge]</color> Hiper-Recarga: Zona ativa aumentada em +{val * 100f:F0}%!");
                    break;

                case CardEffectType.CriticalExplosion:
                    HasCriticalExplosion = true;
                    Debug.Log("<color=cyan>[QuantumSurge]</color> Explosão Crítica: Inimigos mortos por crítico explodem em área!");
                    break;

                case CardEffectType.ResidualMagnetism:
                    EntropyOrbMagnetMultiplier = Mathf.Max(EntropyOrbMagnetMultiplier, val);
                    Debug.Log($"<color=cyan>[QuantumSurge]</color> Magnetismo Residual: Atração de Orbs multiplicada por {val:F0}x!");
                    break;

                case CardEffectType.FelineSingularity:
                    HasFelineSingularity = true;
                    Debug.Log("<color=cyan>[QuantumSurge]</color> Singularidade Felina: Arremesso do gato gera vórtice gravitacional!");
                    break;
            }
        }

        /// <summary>
        /// Verifica se o Escudo de Entropia pode proteger contra queda forçada do gato.
        /// Retorna true e consome a carga se protegido.
        /// </summary>
        public static bool TryConsumeEntropyShield()
        {
            if (!HasEntropyShield) return false;

            if (Time.time >= LastEntropyShieldTriggerTime + EntropyShieldCooldown)
            {
                LastEntropyShieldTriggerTime = Time.time;
                MobileHaptics.TriggerHeavyImpact();
                Debug.Log("<color=yellow>[QuantumSurge] ESCUDO DE ENTROPIA ABSORVEU O IMPACTO! Gato permaneceu seguro.</color>");
                return true;
            }

            return false;
        }

        private void ResolveReferences()
        {
            if (_cachedPlayer == null) _cachedPlayer = FindFirstObjectByType<PlayerController>();
            if (_cachedCombat == null) _cachedCombat = FindFirstObjectByType<PlayerCombat>();
            if (_cachedCatSystem == null) _cachedCatSystem = CatSystem.Instance ?? FindFirstObjectByType<CatSystem>();
            if (_cachedToss == null && _cachedPlayer != null) _cachedToss = _cachedPlayer.GetComponent<CatTossController>();
        }

        private void InitializeDefaultPoolIfNeeded()
        {
            if (cardPool != null && cardPool.Count >= 12) return;

#if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:QuantumSurgeCardSO");
            if (guids != null && guids.Length > 0)
            {
                cardPool = new List<QuantumSurgeCardSO>();
                foreach (string guid in guids)
                {
                    string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                    var card = UnityEditor.AssetDatabase.LoadAssetAtPath<QuantumSurgeCardSO>(path);
                    if (card != null && !cardPool.Contains(card))
                        cardPool.Add(card);
                }
                if (cardPool.Count >= 12) return;
            }
#endif

            // Fallback runtime completo com as 12 cartas oficiais da suíte
            cardPool = new List<QuantumSurgeCardSO>
            {
                CreateRuntimeCard("surge_synaptic_overclock", "Overclock Sináptico", "+25% de cadência de tiro em todas as armas ativas.", CardEffectType.SynapticOverclock, 0.25f, CardRarity.Common),
                CreateRuntimeCard("surge_positron_lead", "Chumbo de Pósitrons", "+35% no dano cinético e energético de projéteis.", CardEffectType.PositronLead, 0.35f, CardRarity.Rare),
                CreateRuntimeCard("surge_vacuum_stabilizer", "Estabilizador de Vácuo", "O Gato perde 30% menos estabilidade fora do pedestal.", CardEffectType.VacuumStabilizer, 0.30f, CardRarity.Common),
                CreateRuntimeCard("surge_zero_point_thrust", "Impulso de Ponto Zero", "+20% na velocidade de deslocamento do jogador.", CardEffectType.ZeroPointThrust, 0.20f, CardRarity.Common),
                CreateRuntimeCard("surge_kinetic_resonance", "Ressonância Cinética", "O Dash emite uma onda de choque que repele inimigos.", CardEffectType.KineticResonance, 1.0f, CardRarity.Rare),
                CreateRuntimeCard("surge_quantum_coil", "Bobina Quântica", "Armas baseadas em feixe ricocheteiam em +1 alvo adicional.", CardEffectType.QuantumCoil, 1.0f, CardRarity.Rare),
                CreateRuntimeCard("surge_containment_field", "Campo de Contenção", "+1.5m no raio de atração magnética do pedestal.", CardEffectType.ContainmentField, 1.5f, CardRarity.Common),
                CreateRuntimeCard("surge_entropy_shield", "Escudo de Entropia", "Ignora 1 impacto com forçador de drop a cada 25 segundos.", CardEffectType.EntropyShield, 25.0f, CardRarity.QuantumOverload),
                CreateRuntimeCard("surge_hyper_reload", "Hiper-Recarga", "Zona de recarga ativa perfeita aumentada em 50%.", CardEffectType.HyperReload, 0.50f, CardRarity.Common),
                CreateRuntimeCard("surge_critical_explosion", "Explosão Crítica", "Inimigos eliminados por acerto crítico explodem em área.", CardEffectType.CriticalExplosion, 1.0f, CardRarity.Rare),
                CreateRuntimeCard("surge_residual_magnetism", "Magnetismo Residual", "Orbes de Entropia voam até o jogador de 3x mais longe.", CardEffectType.ResidualMagnetism, 3.0f, CardRarity.Common),
                CreateRuntimeCard("surge_feline_singularity", "Singularidade Felina", "O arremesso do gato gera um vórtice gravitacional temporário.", CardEffectType.FelineSingularity, 1.0f, CardRarity.QuantumOverload)
            };
        }

        private QuantumSurgeCardSO CreateRuntimeCard(string id, string title, string desc, CardEffectType type, float val, CardRarity rarity)
        {
            var card = ScriptableObject.CreateInstance<QuantumSurgeCardSO>();
            card.Initialize(id, title, desc, type, val, rarity);
            return card;
        }
    }
}
