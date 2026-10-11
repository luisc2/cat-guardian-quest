using System;
using UnityEngine;

namespace CatKeeper
{
    public enum CardRarity
    {
        Common = 0,
        Rare = 1,
        QuantumOverload = 2,

        // Backwards-compatibility aliases
        Epic = 1,
        Quantum = 2
    }

    public enum CardEffectType
    {
        SynapticOverclock,    // +25% Cadência de Tiro
        PositronLead,         // +35% Dano de Projéteis
        VacuumStabilizer,     // Cat perde 30% menos estabilidade fora do pedestal
        ZeroPointThrust,      // +20% Velocidade de Movimento
        KineticResonance,     // Dash emite onda de choque repelindo inimigos
        QuantumCoil,          // Laser ricocheteia em +1 alvo
        ContainmentField,     // +1.5m no raio de atração do pedestal
        EntropyShield,        // Ignora 1 impacto com forçador de drop a cada 25s
        HyperReload,          // Zona ativa de recarga aumentada em 50%
        CriticalExplosion,    // Inimigos mortos por crítico explodem em área
        ResidualMagnetism,    // Orbes de Entropia voam até o jogador de 3x mais longe
        FelineSingularity,    // Toss do gato cria vórtice gravitacional temporário

        // Aliases para compatibilidade legada
        FireRateBoost = SynapticOverclock,
        DamageAmplifier = PositronLead,
        CarrierAgility = ZeroPointThrust,
        KineticShieldPulse = VacuumStabilizer,
        DashPhaseRecharge = KineticResonance,
        PlasmaRicochet = QuantumCoil,
        PedestalTeslaCoil = ContainmentField,
        QuantumTossOvercharge = FelineSingularity
    }

    public enum TacticalCardType
    {
        FireRateBoost,
        DamageAmplifier,
        QuantumTossOvercharge,
        DashPhaseRecharge,
        PedestalTeslaCoil,
        PlasmaRicochet,
        CarrierAgility,
        KineticShieldPulse
    }

    /// <summary>
    /// QuantumSurgeCardSO — ScriptableObject que define as cartas táticas do Quantum Surge.
    /// Define metadados visuais (título, descrição, ícone, raridade) e modificadores de gameplay.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSurgeCard", menuName = "CatKeeper/Surge/Quantum Surge Card", order = 1)]
    public class QuantumSurgeCardSO : ScriptableObject
    {
        [Header("Metadados da Carta")]
        [SerializeField] private string cardId;
        [SerializeField] private string title;
        [TextArea(2, 4)]
        [SerializeField] private string description;
        [SerializeField] private Sprite cardIcon;
        [SerializeField] private CardRarity rarity = CardRarity.Common;
        [SerializeField] private int baseEntropyCost = 15;

        [Header("Efeito Tático")]
        [SerializeField] private CardEffectType effectType;
        [SerializeField] private TacticalCardType cardType;
        [Tooltip("Valor percentual ou numérico do modificador (ex: 0.25 para +25%, ou segundos).")]
        [SerializeField] private float modifierValue = 0.25f;

        public string CardId => cardId;
        public string Id => cardId;
        public string Title => title;
        public string CardName => title;
        public string Description => description;
        public Sprite CardIcon => cardIcon;
        public CardRarity Rarity => rarity;
        public int BaseEntropyCost => baseEntropyCost;
        public CardEffectType EffectType => effectType;
        public TacticalCardType CardType => cardType;
        public float ModifierValue => modifierValue;

        public void Initialize(string id, string cardTitle, string desc, CardEffectType type, float value, CardRarity cardRarity, int cost = 15, Sprite icon = null)
        {
            cardId = id;
            title = cardTitle;
            description = desc;
            effectType = type;
            cardType = (TacticalCardType)((int)type % 8);
            modifierValue = value;
            rarity = cardRarity;
            baseEntropyCost = cost;
            cardIcon = icon;
        }

        public void ApplyEffect(PlayerController player, PlayerCombat combat, CatSystem catSystem, CatTossController tossController)
        {
            if (QuantumSurgeManager.Instance != null)
            {
                QuantumSurgeManager.Instance.ApplyCardModifiers(this, player, combat, catSystem, tossController);
            }
            else
            {
                // Fallback direto
                ApplyFallbackDirect(player, combat, catSystem);
            }
        }

        private void ApplyFallbackDirect(PlayerController player, PlayerCombat combat, CatSystem catSystem)
        {
            switch (effectType)
            {
                case CardEffectType.SynapticOverclock:
                    combat?.UpgradeFireRate(modifierValue);
                    break;
                case CardEffectType.PositronLead:
                    combat?.UpgradeBaseDamage(modifierValue);
                    break;
                case CardEffectType.ZeroPointThrust:
                    player?.UpgradeCarrierAgility(modifierValue);
                    break;
                case CardEffectType.VacuumStabilizer:
                    catSystem?.RestoreStability(modifierValue * 100f);
                    break;
            }
        }
    }
}
