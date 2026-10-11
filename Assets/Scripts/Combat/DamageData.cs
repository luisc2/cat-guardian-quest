using UnityEngine;

namespace CatKeeper.Combat
{
    /// <summary>
    /// Struct value-type para transporte de dados de dano com Zero-GC.
    /// </summary>
    public readonly struct DamageData
    {
        public readonly float Amount;
        public readonly Vector3 HitDirection;
        public readonly float KnockbackForce;
        public readonly bool CausesForceDrop;

        public DamageData(float amount, Vector3 hitDirection, float knockbackForce = 5f, bool causesForceDrop = true)
        {
            Amount = amount;
            HitDirection = hitDirection;
            KnockbackForce = knockbackForce;
            CausesForceDrop = causesForceDrop;
        }
    }
}
