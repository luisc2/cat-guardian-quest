using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// Abstract Strategy base class for Quantum Cat Archetype passive behaviors.
    /// ScriptableObjects are shared assets — NEVER store per-instance mutable state without resetting.
    /// </summary>
    public abstract class CatPassiveBehaviorSO : ScriptableObject
    {
        public abstract void OnAttached(PlayerController player, CatSystem catSystem);
        public abstract void OnDetached(PlayerController player, CatSystem catSystem);

        public virtual void OnTick(float deltaTime, PlayerController player, CatSystem catSystem) { }
        public virtual void OnPlayerDamaged(ref float damageAmount, PlayerController player, CatSystem catSystem) { }
        public virtual void OnEnemyKilled(Vector3 enemyPosition, CatSystem catSystem) { }

        // Stat multipliers for weapons / character controller
        public virtual float ReloadTimeMultiplier => 1f;
        public virtual float DashCooldownMultiplier => 1f;
        public virtual float WeaponDamageMultiplier => 1f;
    }
}
