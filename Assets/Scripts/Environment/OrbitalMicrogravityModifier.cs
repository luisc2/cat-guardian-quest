using UnityEngine;

namespace CatKeeper.Environment
{
    /// <summary>
    /// OrbitalMicrogravityModifier — Modificador ambiental para Setor 04: Orbital Graveyard.
    /// Simula o vácuo espacial com microgravidade:
    /// - +30% de repulsão/knockback em inimigos e projéteis.
    /// - Arco de lançamento do gato 35% mais amplo e suave.
    /// </summary>
    [DisallowMultipleComponent]
    public class OrbitalMicrogravityModifier : MonoBehaviour
    {
        private static OrbitalMicrogravityModifier _current;
        public static bool IsMicrogravityActive { get; private set; }
        public static float KnockbackMultiplier => (IsMicrogravityActive && _current != null) ? _current.customKnockbackFactor : 1.0f;
        public static float CatTossArcMultiplier => (IsMicrogravityActive && _current != null) ? _current.customTossArcFactor : 1.0f;

        [Header("Microgravity Settings")]
        [SerializeField] private float customKnockbackFactor = 1.30f;
        [SerializeField] private float customTossArcFactor = 1.35f;

        private void OnEnable()
        {
            IsMicrogravityActive = true;
            _current = this;
        }

        private void OnDisable()
        {
            IsMicrogravityActive = false;
            if (_current == this) _current = null;
        }

        private void OnDestroy()
        {
            IsMicrogravityActive = false;
            if (_current == this) _current = null;
        }
    }
}
