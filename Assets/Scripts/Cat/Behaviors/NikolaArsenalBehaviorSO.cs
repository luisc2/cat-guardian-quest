using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// NIKOLA-X Archetype Passive: "Arsenal Infundido"
    /// Integrates the feline quantum core directly with weapon energy circuits and dash capacitors.
    /// Grants accelerated reload cycles (-25%), faster dash recharge (-20%), and weapon damage amplification (+20%).
    /// </summary>
    [CreateAssetMenu(fileName = "NikolaArsenalBehavior", menuName = "CatKeeper/Behaviors/Nikola Arsenal Infusion", order = 13)]
    public class NikolaArsenalBehaviorSO : CatPassiveBehaviorSO
    {
        [Header("Offensive & Mobility Infusion")]
        [Tooltip("Multiplier applied to weapon reload duration (0.75 = 25% faster reload).")]
        [SerializeField, Range(0.5f, 1.0f)] private float reloadMultiplier = 0.75f;

        [Tooltip("Multiplier applied to dash cooldown (0.80 = 20% faster recharge).")]
        [SerializeField, Range(0.5f, 1.0f)] private float dashCooldownMultiplier = 0.80f;

        [Tooltip("Multiplier applied to weapon damage output (1.20 = +20% damage).")]
        [SerializeField, Range(1.0f, 2.0f)] private float damageMultiplier = 1.20f;

        public override float ReloadTimeMultiplier => reloadMultiplier;
        public override float DashCooldownMultiplier => dashCooldownMultiplier;
        public override float WeaponDamageMultiplier => damageMultiplier;

        public override void OnAttached(PlayerController player, CatSystem catSystem)
        {
            GameEvents.RaiseNikolaInfusionChanged(true);
            Debug.Log("<color=cyan>[NIKOLA-X]</color> Arsenal Infusion Online: Fast Reload & Dash Capacitors Active!");
        }

        public override void OnDetached(PlayerController player, CatSystem catSystem)
        {
            GameEvents.RaiseNikolaInfusionChanged(false);
            Debug.Log("<color=cyan>[NIKOLA-X]</color> Arsenal Infusion Offline.");
        }
    }
}
