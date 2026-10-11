using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// BASTET-V Archetype Passive: "O Pacto do Guardião"
    /// Provides an absorptive kinetic barrier while carried in player arms.
    /// Absorbs a percentage of damage taken by draining a shield pool, converting
    /// absorbed trauma into slight stability strain instead of sudden catastrophe.
    /// </summary>
    [CreateAssetMenu(fileName = "BastetShieldBehavior", menuName = "CatKeeper/Behaviors/Bastet Shield", order = 11)]
    public class BastetShieldBehaviorSO : CatPassiveBehaviorSO
    {
        [Header("Shield Pool")]
        [Tooltip("Maximum capacity of Bastet's kinetic absorption barrier.")]
        [SerializeField] private float maxShieldPool = 80f;
        [Tooltip("Fraction of incoming player damage absorbed by the barrier (e.g. 0.40 = 40%).")]
        [SerializeField, Range(0.1f, 0.9f)] private float absorptionPercentage = 0.40f;
        [Tooltip("Stability damage inflicted on CatSystem per absorbed shield point.")]
        [SerializeField] private float stabilityDrainPerAbsorbedPoint = 0.50f;

        [Header("Recharge Settings")]
        [Tooltip("Seconds after taking damage before shield barrier begins recharging.")]
        [SerializeField] private float shieldRechargeDelay = 5.0f;
        [Tooltip("Shield points recovered per second while recharging.")]
        [SerializeField] private float shieldRechargeRate = 12.0f;

        // Runtime state isolated from asset serialization
        [NonSerialized] private float _currentShieldPool;
        [NonSerialized] private float _lastDamageTime = -999f;
        [NonSerialized] private bool _shieldExhausted;

        public float CurrentShieldPool => _currentShieldPool;
        public float MaxShieldPool => maxShieldPool;

        public override void OnAttached(PlayerController player, CatSystem catSystem)
        {
            _currentShieldPool = maxShieldPool;
            _lastDamageTime = -999f;
            _shieldExhausted = false;
            GameEvents.RaiseShieldStateChanged(_currentShieldPool, maxShieldPool);
        }

        public override void OnDetached(PlayerController player, CatSystem catSystem)
        {
            _currentShieldPool = 0f;
            _shieldExhausted = false;
            _lastDamageTime = -999f;
            GameEvents.RaiseShieldStateChanged(0f, maxShieldPool);
        }

        public override void OnTick(float deltaTime, PlayerController player, CatSystem catSystem)
        {
            if (_currentShieldPool < maxShieldPool && Time.time >= _lastDamageTime + shieldRechargeDelay)
            {
                _currentShieldPool = Mathf.Min(maxShieldPool, _currentShieldPool + shieldRechargeRate * deltaTime);
                if (_currentShieldPool > 0.1f)
                {
                    _shieldExhausted = false;
                }
                GameEvents.RaiseShieldStateChanged(_currentShieldPool, maxShieldPool);
            }
        }

        public override void OnPlayerDamaged(ref float damageAmount, PlayerController player, CatSystem catSystem)
        {
            if (damageAmount <= 0f || _currentShieldPool <= 0f) return;

            float targetAbsorb = damageAmount * absorptionPercentage;
            float actualAbsorbed = Mathf.Min(targetAbsorb, _currentShieldPool);

            _currentShieldPool -= actualAbsorbed;
            damageAmount -= actualAbsorbed;
            _lastDamageTime = Time.time;

            // Convert absorbed damage into cat stability drain
            float stabilityDrain = actualAbsorbed * stabilityDrainPerAbsorbedPoint;
            if (catSystem != null && stabilityDrain > 0f)
            {
                catSystem.TakeStabilityDamage(stabilityDrain);
            }

            GameEvents.RaiseShieldHitAbsorbed(actualAbsorbed, _currentShieldPool);
            GameEvents.RaiseShieldStateChanged(_currentShieldPool, maxShieldPool);

            if (_currentShieldPool <= 0.01f && !_shieldExhausted)
            {
                _currentShieldPool = 0f;
                _shieldExhausted = true;
                GameEvents.RaiseShieldExhausted();
                GameEvents.RaiseCameraShakeRequested(0.40f, 0.20f);
                CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();
                Debug.Log("<color=orange>[BASTET-V]</color> Kinetic Shield Barrier fully exhausted!");
            }
        }
    }
}
