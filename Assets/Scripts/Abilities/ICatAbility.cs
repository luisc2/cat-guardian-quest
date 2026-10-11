using UnityEngine;

namespace CatKeeper.Abilities
{
    /// <summary>
    /// ICatAbility — Runtime interface for querying ability state and executing actions.
    /// Used by UI HUD elements, input triggers, and automated behaviors.
    /// </summary>
    public interface ICatAbility
    {
        string AbilityID { get; }
        string DisplayName { get; }
        Sprite Icon { get; }
        float CooldownDuration { get; }
        float CooldownRemaining { get; }
        float CooldownNormalized { get; }
        float StabilityCost { get; }
        float Radius { get; }
        bool IsReady { get; }

        bool CanExecute(float currentStability);
        void Execute(GameObject source, Transform catAnchor);
        void Initialize(GameObject source);
        bool TryExecute(GameObject source, CatKeeper.Core.IMapAnchors anchors, CatKeeper.Core.ICatSystem catSystem);
        void Tick(float deltaTime, CatKeeper.Core.IMapAnchors anchors, CatKeeper.Core.ICatSystem catSystem);
        void Cancel();
    }
}
