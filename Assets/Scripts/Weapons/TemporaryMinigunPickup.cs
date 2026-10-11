using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// TemporaryMinigunPickup — Coletável temporário de minigun que herda de PickupBase.
    /// Respeita o contrato polimórfico e o sistema de Object Pooling sem chamar Destroy().
    /// </summary>
    public class TemporaryMinigunPickup : PickupBase
    {
        [SerializeField] private float buffDuration = 25f;

        protected override void OnCollected(GameObject collector)
        {
            if (collector != null)
            {
                var combat = collector.GetComponent<PlayerCombat>();
                if (combat != null)
                {
                    combat.ApplyMinigunBuff(buffDuration);
                    Debug.Log($"<color=orange>[CatKeeper]</color> Minigun Coletada! Cadência aumentada por {buffDuration}s.");
                }
            }
        }
    }
}
