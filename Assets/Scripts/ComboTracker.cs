using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// ComboTracker — Real-Time Kill Chaining & Multiplier System
    /// Chains kills made within a 2.8s window, granting kinetic titles, fury acceleration,
    /// and bonus Quantum Fragments at milestone streaks (5, 10, 15...).
    /// Pure C# event-driven and Zero-GC.
    /// </summary>
    [DisallowMultipleComponent]
    public class ComboTracker : MonoBehaviour
    {
        public static ComboTracker Instance { get; private set; }

        [Header("Timing")]
        [Tooltip("Maximum allowed time between kills to sustain the combo chain.")]
        [SerializeField] private float comboWindowDuration = 2.8f;

        [Header("Milestones")]
        [Tooltip("Bonus fragments awarded every 5 combo kills.")]
        [SerializeField] private int baseFragmentsPerMilestone = 3;
        [Tooltip("Fury awarded on each combo milestone.")]
        [SerializeField] private float furyPerMilestone = 15f;

        // ── Static Events ─────────────────────────────────────────────────────
        public static event Action<int, string, float> OnComboUpdated;      // (count, title, timerNormalized)
        public static event Action<float>              OnComboTimerTicked;  // (timerNormalized)
        public static event Action<int>                OnComboBroken;       // (finalCount)
        public static event Action<int, int>           OnComboMilestone;    // (count, bonusFragments)

        // ── Public State ──────────────────────────────────────────────────────
        public static int   CurrentCombo          { get; private set; }
        public static float CurrentComboTimerFrac { get; private set; }

        private float _comboExpiryTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (Instance == null && FindFirstObjectByType<ComboTracker>() == null)
            {
                GameObject go = new GameObject("ComboTracker", typeof(ComboTracker));
                DontDestroyOnLoad(go);
            }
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

        private void OnEnable()
        {
            EnemyHealth.OnEnemyDied += HandleEnemyDied;
            GameEvents.OnSessionReset += HandleSessionReset;
        }

        private void OnDisable()
        {
            EnemyHealth.OnEnemyDied -= HandleEnemyDied;
            GameEvents.OnSessionReset -= HandleSessionReset;
        }

        private void Update()
        {
            if (CurrentCombo <= 0) return;

            float remaining = _comboExpiryTime - Time.time;
            if (remaining <= 0f)
            {
                if (CurrentCombo > 1)
                {
                    OnComboBroken?.Invoke(CurrentCombo);
                    Debug.Log($"<color=orange>[ComboTracker]</color> Combo chain broken! Final streak: {CurrentCombo}");
                }
                CurrentCombo = 0;
                CurrentComboTimerFrac = 0f;
            }
            else
            {
                CurrentComboTimerFrac = Mathf.Clamp01(remaining / comboWindowDuration);
                OnComboTimerTicked?.Invoke(CurrentComboTimerFrac);
            }
        }

        private void HandleEnemyDied(GameObject enemy)
        {
            if (Time.time <= _comboExpiryTime && CurrentCombo > 0)
            {
                CurrentCombo++;
            }
            else
            {
                CurrentCombo = 1;
            }

            _comboExpiryTime = Time.time + comboWindowDuration;
            CurrentComboTimerFrac = 1.0f;

            string title = GetComboTitle(CurrentCombo);
            OnComboUpdated?.Invoke(CurrentCombo, title, CurrentComboTimerFrac);

            // Milestone rewards on every 5 kills
            if (CurrentCombo >= 5 && CurrentCombo % 5 == 0)
            {
                int multiplier = CurrentCombo / 5;
                int bonusFragments = multiplier * baseFragmentsPerMilestone;

                if (WaveManager.Instance != null)
                {
                    WaveManager.Instance.AddDataFragments(bonusFragments);
                }

                if (PlayerCombat.Instance != null)
                {
                    PlayerCombat.Instance.AddFury(furyPerMilestone);
                }

                OnComboMilestone?.Invoke(CurrentCombo, bonusFragments);
                CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
                Debug.Log($"<color=yellow>[ComboTracker]</color> MILESTONE! {title} streak of {CurrentCombo}! +{bonusFragments} Fragments & +{furyPerMilestone} Fury!");
            }
        }

        private void HandleSessionReset()
        {
            CurrentCombo = 0;
            CurrentComboTimerFrac = 0f;
            _comboExpiryTime = 0f;
        }

        public static string GetComboTitle(int count)
        {
            if (count >= 15) return "GOD OF PARADOX";
            if (count >= 10) return "SINGULARITY";
            if (count >= 5)  return "QUANTUM SURGE";
            if (count >= 2)  return "RESONANCE";
            return "HIT";
        }
    }
}
