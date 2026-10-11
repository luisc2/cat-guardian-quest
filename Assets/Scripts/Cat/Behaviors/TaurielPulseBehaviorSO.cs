using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// TAURIEL-01 Archetype Passive: "O Simbiótico Instável"
    /// Channels kill energy into harmonic resonance. Every X kills while held in player arms,
    /// detonates a high-frequency shockwave that stuns surrounding threats, inflicts kinetic damage,
    /// and regenerates Quantum Stability.
    /// </summary>
    [CreateAssetMenu(fileName = "TaurielPulseBehavior", menuName = "CatKeeper/Behaviors/Tauriel Resonance Pulse", order = 12)]
    public class TaurielPulseBehaviorSO : CatPassiveBehaviorSO
    {
        [Header("Resonance Trigger")]
        [Tooltip("Eliminations required while carrying the cat to trigger a resonance pulse.")]
        [SerializeField] private int killsRequiredForPulse = 5;

        [Header("Shockwave Properties")]
        [Tooltip("Radius of the resonance pulse explosion.")]
        [SerializeField] private float pulseRadius = 8.0f;
        [Tooltip("Direct damage dealt to enemies caught in the resonance blast.")]
        [SerializeField] private float pulseDamage = 35f;
        [Tooltip("EMP Stun duration in seconds applied to caught enemies.")]
        [SerializeField] private float stunDuration = 1.8f;
        [Tooltip("Repulsion force applied away from the shockwave center.")]
        [SerializeField] private float knockbackForce = 9.0f;
        [Tooltip("Stability restored to the Quantum Cat on each detonation.")]
        [SerializeField] private float stabilityRegenOnPulse = 15f;
        [Tooltip("Screen shake intensity.")]
        [SerializeField] private float pulseCameraShake = 0.75f;

        // Static zero-GC buffer — shared safely across ScriptableObject instances
        private static readonly Collider[] _hitBuffer = new Collider[24];

        // Runtime state isolated from asset serialization
        [NonSerialized] private int _killAccumulator;

        public int CurrentKills => _killAccumulator;
        public int KillsRequired => killsRequiredForPulse;

        public override void OnAttached(PlayerController player, CatSystem catSystem)
        {
            _killAccumulator = 0;
            GameEvents.RaisePulseProgressChanged(0, killsRequiredForPulse);
        }

        public override void OnDetached(PlayerController player, CatSystem catSystem)
        {
            _killAccumulator = 0;
            GameEvents.RaisePulseProgressChanged(0, killsRequiredForPulse);
        }

        public override void OnEnemyKilled(Vector3 enemyPosition, CatSystem catSystem)
        {
            _killAccumulator++;
            GameEvents.RaisePulseProgressChanged(_killAccumulator, killsRequiredForPulse);

            if (_killAccumulator >= killsRequiredForPulse)
            {
                _killAccumulator = 0;
                GameEvents.RaisePulseProgressChanged(0, killsRequiredForPulse);

                Vector3 pulseOrigin = (catSystem != null && catSystem.transform != null)
                    ? catSystem.transform.position
                    : enemyPosition;

                ExecuteResonanceDetonation(pulseOrigin, catSystem);
            }
        }

        private void ExecuteResonanceDetonation(Vector3 origin, CatSystem catSystem)
        {
            GameEvents.RaiseResonancePulseTriggered(origin);
            GameEvents.RaiseCameraShakeRequested(pulseCameraShake, 0.35f);
            CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();

            if (catSystem != null && stabilityRegenOnPulse > 0f)
            {
                catSystem.RestoreStability(stabilityRegenOnPulse);
            }

            int hitCount = Physics.OverlapSphereNonAlloc(origin, pulseRadius, _hitBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null) continue;

                // Ignore player or cat
                if (col.CompareTag("Player") || col.CompareTag("Cat")) continue;

                var damageable = col.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(new DamageInfo(pulseDamage));
                }

                var enemyAI = col.GetComponentInParent<EnemyAI>();
                if (enemyAI != null)
                {
                    Vector3 pushDir = (col.transform.position - origin).normalized;
                    pushDir.y = 0f;
                    if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.forward;

                    enemyAI.ApplyStun(stunDuration);
                    enemyAI.ApplyKnockback(pushDir, knockbackForce);
                }
            }

            Array.Clear(_hitBuffer, 0, hitCount);
            Debug.Log($"<color=cyan>[TAURIEL-01]</color> Resonance Pulse Detonated! Affected {hitCount} colliders.");
        }
    }
}
