using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// OverchargePickup — Tactical combat drop.
    /// Grants Overcharge mode for a duration: unlimited ammunition (no reload needed),
    /// +25% fire rate boost, and crackling amber muzzle energy.
    /// </summary>
    [DisallowMultipleComponent]
    public class OverchargePickup : PickupBase
    {
        [Header("Overcharge Settings")]
        [SerializeField] private float duration = 6f;

        protected override void OnCollected(GameObject collector)
        {
            if (PlayerBuffManager.Instance != null)
            {
                PlayerBuffManager.Instance.ApplyOvercharge(duration);
            }

            // Immediately reload active weapon to full
            var combat = collector != null ? collector.GetComponent<PlayerCombat>() : FindFirstObjectByType<PlayerCombat>();
            if (combat != null)
            {
                combat.RefillAmmo();
            }

            CatSystem.RequestCameraShake(0.4f);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayReloadSfx(transform.position);
            }

            Debug.Log($"<color=orange>[OverchargePickup]</color> ⚡ Sobrecarga coletada! {duration:F1}s de munição infinita e cadência máxima.");
        }
    }
}
