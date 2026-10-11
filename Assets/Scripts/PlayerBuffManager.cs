using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// BuffType — Identifiers for temporary combat status effects.
    /// </summary>
    public enum BuffType
    {
        Overcharge,      // Unlimited ammo, no reload, +25% fire rate
        TemporalAegis,   // Protective energy barrier shielding the cat/pedestal
        ChronoBurst,     // Global time-dilation shockwave
        QuantumMagnet    // Immediate arena-wide loot gravitational collapse
    }

    /// <summary>
    /// PlayerBuffManager — Centralized, decoupled manager for timed combat buffs.
    /// Event-driven, zero GC allocations per frame, auto-initializes across all maps.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerBuffManager : MonoBehaviour
    {
        public static PlayerBuffManager Instance { get; private set; }

        public static event Action<BuffType, float> OnBuffStarted;
        public static event Action<BuffType> OnBuffEnded;
        public static event Action<BuffType, float, float> OnBuffTimerUpdated; // type, remaining, total

        // State trackers (Fast zero-GC primitive fields)
        private float _overchargeTotal;
        private float _overchargeRemaining;

        private float _aegisTotal;
        private float _aegisRemaining;
        private int _aegisChargesRemaining;

        public bool IsOverchargeActive => _overchargeRemaining > 0f;
        public float OverchargeRemaining => _overchargeRemaining;
        public float OverchargeFraction => _overchargeTotal > 0f ? _overchargeRemaining / _overchargeTotal : 0f;

        public bool IsAegisShieldActive => _aegisRemaining > 0f && _aegisChargesRemaining > 0;
        public float AegisRemaining => _aegisRemaining;
        public int AegisCharges => _aegisChargesRemaining;
        public float AegisFraction => _aegisTotal > 0f ? _aegisRemaining / _aegisTotal : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;

            GameObject mgrObj = new GameObject("[PlayerBuffManager]", typeof(PlayerBuffManager));
            Instance = mgrObj.GetComponent<PlayerBuffManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // 1. Process Overcharge
            if (_overchargeRemaining > 0f)
            {
                _overchargeRemaining -= dt;
                OnBuffTimerUpdated?.Invoke(BuffType.Overcharge, _overchargeRemaining, _overchargeTotal);

                if (_overchargeRemaining <= 0f)
                {
                    _overchargeRemaining = 0f;
                    OnBuffEnded?.Invoke(BuffType.Overcharge);
                    Debug.Log("<color=orange>[PlayerBuffManager]</color> Overcharge buff ended.");
                }
            }

            // 2. Process Temporal Aegis Shield
            if (_aegisRemaining > 0f)
            {
                _aegisRemaining -= dt;
                OnBuffTimerUpdated?.Invoke(BuffType.TemporalAegis, _aegisRemaining, _aegisTotal);

                if (_aegisRemaining <= 0f || _aegisChargesRemaining <= 0)
                {
                    _aegisRemaining = 0f;
                    _aegisChargesRemaining = 0;
                    OnBuffEnded?.Invoke(BuffType.TemporalAegis);
                    Debug.Log("<color=green>[PlayerBuffManager]</color> Temporal Aegis shield collapsed.");
                }
            }
        }

        /// <summary>
        /// Activates or refreshes the Overcharge status effect.
        /// </summary>
        public void ApplyOvercharge(float duration = 6f)
        {
            bool wasActive = IsOverchargeActive;
            _overchargeTotal = duration;
            _overchargeRemaining = duration;

            OnBuffStarted?.Invoke(BuffType.Overcharge, duration);
            Debug.Log($"<color=orange>[PlayerBuffManager]</color> Overcharge ACTIVATED for {duration:F1}s!");
        }

        /// <summary>
        /// Activates or refreshes the Temporal Aegis shield on the cat.
        /// </summary>
        public void ApplyTemporalAegis(float duration = 8f, int charges = 2)
        {
            _aegisTotal = duration;
            _aegisRemaining = duration;
            _aegisChargesRemaining = charges;

            OnBuffStarted?.Invoke(BuffType.TemporalAegis, duration);
            Debug.Log($"<color=green>[PlayerBuffManager]</color> Temporal Aegis ACTIVATED for {duration:F1}s ({charges} hits)!;");
        }

        /// <summary>
        /// Called when an attack hits the Cat while shielded.
        /// Returns true if the hit was successfully absorbed.
        /// </summary>
        public bool TryConsumeAegisHit()
        {
            if (!IsAegisShieldActive) return false;

            _aegisChargesRemaining--;
            Debug.Log($"<color=green>[PlayerBuffManager]</color> Aegis absorbed hit! Charges left: {_aegisChargesRemaining}");

            if (_aegisChargesRemaining <= 0)
            {
                _aegisRemaining = 0f;
                OnBuffEnded?.Invoke(BuffType.TemporalAegis);
            }
            return true;
        }

        /// <summary>
        /// Clears all active buffs immediately (e.g. on player death or game reset).
        /// </summary>
        public void ClearAllBuffs()
        {
            if (IsOverchargeActive)
            {
                _overchargeRemaining = 0f;
                OnBuffEnded?.Invoke(BuffType.Overcharge);
            }

            if (IsAegisShieldActive)
            {
                _aegisRemaining = 0f;
                _aegisChargesRemaining = 0;
                OnBuffEnded?.Invoke(BuffType.TemporalAegis);
            }
        }
    }
}
