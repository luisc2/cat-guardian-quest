using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// TemporalBarrierPickup — Tactical combat drop.
    /// Deploys an energetic quantum shield around the Cat / Pedestal,
    /// protecting it from stability loss and enemy captures for 8 seconds or 2 hits.
    /// </summary>
    [DisallowMultipleComponent]
    public class TemporalBarrierPickup : PickupBase
    {
        [Header("Aegis Barrier Settings")]
        [SerializeField] private float duration = 8f;
        [SerializeField] private int hitCharges = 2;

        protected override void OnCollected(GameObject collector)
        {
            if (PlayerBuffManager.Instance != null)
            {
                PlayerBuffManager.Instance.ApplyTemporalAegis(duration, hitCharges);
            }

            if (CatSystem.Instance != null)
            {
                CatSystem.Instance.ActivateTemporalAegis(duration);
            }

            CatSystem.RequestCameraShake(0.5f);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBuffSfx(transform.position);
            }

            Debug.Log($"<color=green>[TemporalBarrierPickup]</color> 🛡️ Barreira Aegis ativada! O Gato está protegido por {duration:F1}s.");
        }
    }
}
