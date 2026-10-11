using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// Data-Driven ScriptableObject definition for enemy archetypes in CatKeeper.
    /// Controls navigation speed, health, attack parameters, theft behavior, and rewards.
    /// </summary>
    [CreateAssetMenu(fileName = "NewEnemyDataSO", menuName = "CatKeeper/Enemy Data SO", order = 2)]
    public class EnemyDataSO : ScriptableObject
    {
        [Header("Identity & Archetype")]
        public EnemyAI.EnemyArchetype archetype = EnemyAI.EnemyArchetype.Voidling;
        public string displayName = "Voidling";
        public string poolKey = "Enemy_void";

        [Header("Locomotion & Theft")]
        [Tooltip("Speed when advancing towards the Quantum Cat on the pedestal.")]
        [Min(0.1f)]
        public float moveSpeed = 3.8f;

        [Tooltip("Speed when fleeing with the captured cat away from player.")]
        [Min(0.1f)]
        public float escapeSpeed = 3.6f;

        [Tooltip("Distance at which the enemy can snatch the Quantum Cat.")]
        [Min(0.5f)]
        public float grabRadius = 2.2f;

        [Header("Combat & Health")]
        [Tooltip("Base health points before wave scaling multipliers.")]
        [Min(1f)]
        public float baseHealth = 50f;

        [Tooltip("Damage dealt to anchor or player per strike.")]
        [Min(0f)]
        public float attackDamage = 10f;

        [Tooltip("Range for melee attacks.")]
        [Min(0.5f)]
        public float attackRange = 1.6f;

        [Tooltip("Cooldown seconds between consecutive attacks.")]
        [Min(0.1f)]
        public float attackInterval = 1.2f;

        [Tooltip("Telegraph duration before executing an attack.")]
        [Min(0.05f)]
        public float telegraphTime = 0.35f;

        [Header("Rewards & Scoring")]
        [Tooltip("Score awarded to player on death.")]
        [Min(0)]
        public int scoreValue = 100;

        [Tooltip("Number of physical Data Fragments dropped on death.")]
        [Min(0)]
        public int fragmentDropCount = 1;

        [Header("Stealth & Vacuum Mechanics")]
        [Tooltip("If true (Shadow Strider), enemy uses refractive cloaking and is visible mostly via floor reflections.")]
        public bool isCloaked = false;
        [Range(0f, 1f)] public float cloakAlpha = 0.15f;
        [Tooltip("Speed of upward drift on death in vacuum zones.")]
        public float vacuumDriftSpeed = 1.8f;

        [Header("Feedback & FX")]
        public string deathVFXKey = "EnemyDeathVFX";
        public AudioClip aggroSFX;
        public AudioClip hitSFX;
        public AudioClip deathSFX;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (moveSpeed < 0.1f) moveSpeed = 0.1f;
            if (escapeSpeed < 0.1f) escapeSpeed = 0.1f;
            if (baseHealth < 1f) baseHealth = 1f;
            if (attackRange < 0.5f) attackRange = 0.5f;
            if (attackInterval < 0.1f) attackInterval = 0.1f;
        }
#endif
    }
}
