using UnityEngine;

namespace CatKeeper.Abilities
{
    /// <summary>
    /// CatAbilitySO — Abstract base ScriptableObject for modular quantum cat abilities.
    /// Provides data contract and execution lifecycle (Initialize, TryExecute, Tick, Cancel).
    /// </summary>
    public abstract class CatAbilitySO : ScriptableObject, ICatAbility
    {
        [Header("Ability Identity")]
        [Tooltip("Unique programmatic identifier for the ability.")]
        [SerializeField] protected string abilityID = "Ability_Default";

        [Tooltip("Human-readable display name for the HUD.")]
        [SerializeField] protected string displayName = "Nova Habilidade";

        [Tooltip("HUD Icon sprite.")]
        [SerializeField] protected Sprite icon;

        [Header("Resource & Timing")]
        [Tooltip("Cooldown in seconds between activations.")]
        [SerializeField] protected float cooldownDuration = 5.0f;

        [Tooltip("Stability drained or quantum charge consumed upon activation.")]
        [SerializeField] protected float stabilityCost = 10.0f;

        [Tooltip("Effective radius for area of effect abilities.")]
        [SerializeField] protected float radius = 5.0f;

        public string AbilityID
        {
            get => abilityID;
            set => abilityID = value;
        }

        public string DisplayName
        {
            get => displayName;
            set => displayName = value;
        }

        public Sprite Icon
        {
            get => icon;
            set => icon = value;
        }

        public float CooldownDuration
        {
            get => cooldownDuration;
            set => cooldownDuration = value;
        }

        public float StabilityCost
        {
            get => stabilityCost;
            set => stabilityCost = value;
        }

        public float Radius
        {
            get => radius;
            set => radius = value;
        }

        public virtual float CooldownRemaining => 0f;
        public virtual float CooldownNormalized => 0f;
        public virtual bool IsReady => true;

        public virtual bool CanExecute(float currentStability) => currentStability >= stabilityCost;

        public abstract void Execute(GameObject source, Transform catAnchor);

        /// <summary>Called once when equipped or handler starts up.</summary>
        public virtual void Initialize(GameObject source) { }

        /// <summary>Attempt execution using current GameContext and stability resources.</summary>
        public virtual bool TryExecute(GameObject source, CatKeeper.Core.IMapAnchors anchors, CatKeeper.Core.ICatSystem catSystem)
        {
            Transform catAnchor = (catSystem != null) ? catSystem.transform : (source != null ? source.transform : null);
            float stability = (catSystem != null) ? catSystem.CurrentStability : 100f;
            if (!CanExecute(stability)) return false;
            Execute(source, catAnchor);
            return true;
        }

        /// <summary>Per-frame tick for active durations, passive regeneration, or lingering fields.</summary>
        public virtual void Tick(float deltaTime, CatKeeper.Core.IMapAnchors anchors, CatKeeper.Core.ICatSystem catSystem) { }

        /// <summary>Immediately cancels any active channeling or ongoing effects.</summary>
        public virtual void Cancel() { }
    }
}
