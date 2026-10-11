using System;
using System.Collections.Generic;
using UnityEngine;
using CatKeeper.Core;
using VContainer;

namespace CatKeeper.Abilities
{
    /// <summary>
    /// CatAbilityHandler — Modular container and runtime executor for Quantum Cat abilities.
    /// Attached to the Cat entity (or GameManager). Manages cooldown tracking, resource validation,
    /// and event dispatching without generating heap garbage during runtime Update.
    /// </summary>
    [DisallowMultipleComponent]
    public class CatAbilityHandler : MonoBehaviour
    {
        public static CatAbilityHandler Instance { get; private set; }

        // Pure C# zero-allocation events
        public event Action<int, float, float> OnAbilityCooldownUpdated; // (slotIndex, remaining, normalized)
        public event Action<CatAbilitySO> OnAbilityTriggered;

        // Static events for global HUD/UI subscribers
        public static event Action<string, float> OnAbilityCooldownProgress; // (abilityId, normalizedProgress 0..1)
        public static event Action<string> OnAbilityReady;                   // (abilityId)

        [System.Serializable]
        public class AbilitySlot
        {
            [Tooltip("ScriptableObject definition for this ability slot.")]
            public CatAbilitySO abilityData;

            [HideInInspector] public float nextReadyTime;
            [HideInInspector] public bool isInitialized;
            [HideInInspector] public bool isReadyNotified = true;
        }

        [Header("Equipped Abilities")]
        [Tooltip("List of modular abilities assigned to this entity.")]
        [SerializeField] private List<AbilitySlot> equippedSlots = new List<AbilitySlot>();

        public int SlotCount => equippedSlots != null ? equippedSlots.Count : 0;

        [Header("Audio & Feedback")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip abilityFailedSFX;

        // Cached context references
        private IMapAnchors _mapAnchors;
        private ICatSystem _injectedCatSystem;

        [Inject]
        public void Construct(IMapAnchors mapAnchors, ICatSystem injectedCatSystem = null)
        {
            _mapAnchors = mapAnchors;
            _injectedCatSystem = injectedCatSystem;
        }
        private CatSystem _catSystem;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        }

        private void Start()
        {
            _catSystem = (_injectedCatSystem as CatSystem) ?? CatSystem.Instance ?? GetComponent<CatSystem>() ?? FindFirstObjectByType<CatSystem>();

            InitializeAllSlots();
        }

        public void InitializeAllSlots()
        {
            if (equippedSlots == null) return;

            for (int i = 0; i < equippedSlots.Count; i++)
            {
                var slot = equippedSlots[i];
                if (slot != null && slot.abilityData != null)
                {
                    slot.abilityData.Initialize(gameObject);
                    slot.isInitialized = true;
                    slot.nextReadyTime = 0f;
                    slot.isReadyNotified = true;
                }
            }
        }

        private void Update()
        {
            if (equippedSlots == null || equippedSlots.Count == 0) return;

            float now = Time.time;
            float dt = Time.deltaTime;

            for (int i = 0; i < equippedSlots.Count; i++)
            {
                var slot = equippedSlots[i];
                if (slot == null || slot.abilityData == null) continue;

                string abilityId = slot.abilityData.AbilityID;

                // Tick ongoing / passive abilities
                slot.abilityData.Tick(dt, _mapAnchors, _catSystem);

                // Compute normalized cooldown progress (0 = ready, 1 = max cooldown)
                float cdDuration = slot.abilityData.CooldownDuration;
                float remainingTime = Mathf.Max(0f, slot.nextReadyTime - now);
                float remainingFrac = 0f;
                if (cdDuration > 0.001f)
                {
                    remainingFrac = Mathf.Clamp01(remainingTime / cdDuration);
                }

                // Check cooldown ready transition
                if (remainingTime <= 0.001f)
                {
                    if (!slot.isReadyNotified)
                    {
                        slot.isReadyNotified = true;
                        OnAbilityReady?.Invoke(abilityId);
                        GameEvents.RaiseAbilityReady(abilityId);
                    }
                }
                else
                {
                    slot.isReadyNotified = false;
                }

                // Dispatch events without heap allocation
                OnAbilityCooldownUpdated?.Invoke(i, remainingTime, remainingFrac);
                OnAbilityCooldownProgress?.Invoke(abilityId, remainingFrac);
                GameEvents.RaiseAbilityCooldownUpdated(abilityId, remainingFrac);
            }
        }

        /// <summary>
        /// Attempt to execute an ability by its slot index (e.g. 0 for EMP, 1 for Stasis).
        /// </summary>
        public bool TryExecuteSlot(int slotIndex)
        {
            if (equippedSlots == null || slotIndex < 0 || slotIndex >= equippedSlots.Count)
                return false;

            return ExecuteSlot(equippedSlots[slotIndex]);
        }

        /// <summary>
        /// Attempt to execute an ability by its unique AbilityID.
        /// </summary>
        public bool TryExecuteAbility(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId) || equippedSlots == null)
                return false;

            for (int i = 0; i < equippedSlots.Count; i++)
            {
                var slot = equippedSlots[i];
                if (slot != null && slot.abilityData != null && slot.abilityData.AbilityID.Equals(abilityId, StringComparison.OrdinalIgnoreCase))
                {
                    return ExecuteSlot(slot);
                }
            }

            return false;
        }

        private bool ExecuteSlot(AbilitySlot slot)
        {
            if (slot == null || slot.abilityData == null) return false;

            float now = Time.time;
            if (now < slot.nextReadyTime)
            {
                PlayFailedSound();
                return false;
            }

            float currentStability = _catSystem != null ? _catSystem.CurrentStability : 100f;
            if (!slot.abilityData.CanExecute(currentStability))
            {
                PlayFailedSound();
                Debug.LogWarning($"[CatAbilityHandler] Cannot use {slot.abilityData.DisplayName}: Low stability ({currentStability:F0}/{slot.abilityData.StabilityCost:F0})");
                return false;
            }

            Transform catAnchor = (_catSystem != null) ? _catSystem.transform : transform;
            slot.abilityData.Execute(gameObject, catAnchor);

            if (_catSystem != null && slot.abilityData.StabilityCost > 0f)
            {
                _catSystem.TakeStabilityDamage(slot.abilityData.StabilityCost);
            }

            slot.nextReadyTime = now + slot.abilityData.CooldownDuration;
            slot.isReadyNotified = false;

            OnAbilityTriggered?.Invoke(slot.abilityData);
            GameEvents.RaiseAbilityTriggered(slot.abilityData.AbilityID);
            return true;
        }

        private void PlayFailedSound()
        {
            if (abilityFailedSFX != null && audioSource != null)
            {
                audioSource.PlayOneShot(abilityFailedSFX);
            }
        }

        /// <summary>
        /// Hot-swap or equip an ability at runtime or design-time.
        /// </summary>
        public void EquipAbility(int slotIndex, CatAbilitySO newAbility)
        {
            if (equippedSlots == null) equippedSlots = new List<AbilitySlot>();

            while (equippedSlots.Count <= slotIndex)
            {
                equippedSlots.Add(new AbilitySlot());
            }

            var slot = equippedSlots[slotIndex];
            if (slot.abilityData != null)
            {
                slot.abilityData.Cancel();
            }

            slot.abilityData = newAbility;
            if (newAbility != null)
            {
                newAbility.Initialize(gameObject);
                slot.isInitialized = true;
                slot.nextReadyTime = 0f;
                slot.isReadyNotified = true;
            }
        }

        public bool IsAbilityReady(string abilityId)
        {
            if (equippedSlots == null) return false;

            float now = Time.time;
            for (int i = 0; i < equippedSlots.Count; i++)
            {
                var slot = equippedSlots[i];
                if (slot != null && slot.abilityData != null && slot.abilityData.AbilityID.Equals(abilityId, StringComparison.OrdinalIgnoreCase))
                {
                    return now >= slot.nextReadyTime;
                }
            }
            return false;
        }

        public float GetCooldownProgress(string abilityId)
        {
            if (equippedSlots == null) return 0f;

            float now = Time.time;
            for (int i = 0; i < equippedSlots.Count; i++)
            {
                var slot = equippedSlots[i];
                if (slot != null && slot.abilityData != null && slot.abilityData.AbilityID.Equals(abilityId, StringComparison.OrdinalIgnoreCase))
                {
                    float cd = slot.abilityData.CooldownDuration;
                    return cd > 0.001f ? Mathf.Clamp01((slot.nextReadyTime - now) / cd) : 0f;
                }
            }
            return 0f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            if (equippedSlots != null)
            {
                for (int i = 0; i < equippedSlots.Count; i++)
                {
                    equippedSlots[i]?.abilityData?.Cancel();
                }
            }
        }
    }
}
