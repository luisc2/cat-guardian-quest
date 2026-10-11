using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// QuantumMagnetPickup — Tactical combat drop.
    /// Upon collection, triggers a gravitational singularity wave that pulls
    /// all free Data Fragments and collectibles across the entire arena directly to the player.
    /// </summary>
    [DisallowMultipleComponent]
    public class QuantumMagnetPickup : PickupBase
    {
        [Header("Magnet Power")]
        [SerializeField] private float globalPullSpeed = 26f;

        protected override void OnCollected(GameObject collector)
        {
            Transform targetPlayer = collector != null ? collector.transform : _playerTransform;

            // Find all active pickups in the arena and pull them to the player
            PickupBase[] allPickups = FindObjectsByType<PickupBase>(FindObjectsSortMode.None);
            int pulledCount = 0;

            foreach (var p in allPickups)
            {
                if (p == null || p == this || !p.gameObject.activeInHierarchy) continue;

                // Trigger maximum velocity homing
                p.ForceMagnetPull(targetPlayer, globalPullSpeed);
                pulledCount++;
            }

            // Visual and audio feedback
            CatSystem.RequestCameraShake(0.35f);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayTacticalSfx(transform.position);
            }

            Debug.Log($"<color=cyan>[QuantumMagnetPickup]</color> 🧲 Atração Quântica ativada! Puxando {pulledCount} coletáveis da arena.");
        }
    }
}
