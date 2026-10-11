using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// Data-Driven ScriptableObject definition for weapons in CatKeeper.
    /// Encapsulates all ballistic, visual, audio, and pooling configuration.
    /// </summary>
    [CreateAssetMenu(fileName = "NewWeaponDataSO", menuName = "CatKeeper/Weapon Data SO", order = 1)]
    public class WeaponDataSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Display name shown in HUD and menus.")]
        public string weaponName = "Binary Rifle";

        [Tooltip("Key registered in CatKeeperPoolManager for projectile spawning.")]
        public string poolKey = "LaserBolt";

        [Header("Combat Balistics")]
        [Tooltip("Damage dealt per projectile.")]
        [Min(0f)]
        public float damage = 25f;

        [Tooltip("Shots fired per second.")]
        [Min(0.01f)]
        public float fireRate = 5f;

        [Tooltip("Number of enemies a projectile can pierce before being absorbed.")]
        [Min(1)]
        public int penetrationCount = 1;

        [Tooltip("Cone spread angle in degrees.")]
        [Range(0f, 180f)]
        public float spreadAngle = 0f;

        [Tooltip("Number of pellets/projectiles spawned per trigger pull.")]
        [Min(1)]
        public int projectilesPerShot = 1;

        [Tooltip("Initial speed of projectile in units per second.")]
        [Min(0.1f)]
        public float projectileSpeed = 22f;

        [Header("Visuals & Audio")]
        [Tooltip("Visual prefab for weapon mesh or projectile if spawned dynamically.")]
        public GameObject visualPrefab;

        [Tooltip("Audio clip played upon firing.")]
        public AudioClip fireSFX;

        [Tooltip("Audio clip played upon reloading.")]
        public AudioClip reloadSFX;

        [Tooltip("Procedural SFX name key for AudioManager fallback.")]
        public string fireSFXKey = "sfx_player_fire";

        /// <summary>Derived cooldown duration in seconds between consecutive shots.</summary>
        public float FireCooldown => fireRate > 0.0001f ? (1f / fireRate) : 0.2f;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (fireRate <= 0.01f) fireRate = 0.01f;
            if (damage < 0f) damage = 0f;
            if (projectilesPerShot < 1) projectilesPerShot = 1;
            if (penetrationCount < 1) penetrationCount = 1;
            if (projectileSpeed < 0.1f) projectileSpeed = 0.1f;
        }
#endif
    }
}
