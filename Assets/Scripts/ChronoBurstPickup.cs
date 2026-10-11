using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// ChronoBurstPickup — Tactical combat drop.
    /// Detonates an instantaneous temporal rupture shockwave across the entire arena,
    /// dealing 35 damage and freezing all enemies in temporal stasis for 3.0 seconds.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChronoBurstPickup : PickupBase
    {
        [Header("Chrono Shockwave")]
        [SerializeField] private float damage = 35f;
        [SerializeField] private float stunDuration = 3.0f;

        protected override void OnCollected(GameObject collector)
        {
            // Find all active enemies in the arena
            EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            int stunnedCount = 0;

            foreach (var enemy in enemies)
            {
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

                // 1. Apply 3-second stasis stun
                enemy.ApplyStun(stunDuration);

                // 2. Deal temporal damage
                var damageable = enemy.GetComponent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(new DamageInfo(damage));
                }

                stunnedCount++;
            }

            // Cinematic feedback: camera quake + audio
            CatSystem.RequestCameraShake(0.8f);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayTacticalSfx(transform.position);
            }

            Debug.Log($"<color=yellow>[ChronoBurstPickup]</color> ⏳ Explosão Temporal! {stunnedCount} inimigos atordoados por {stunDuration:F1}s.");
        }
    }
}
