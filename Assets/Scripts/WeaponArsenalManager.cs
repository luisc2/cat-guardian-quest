using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// WeaponArsenalManager — Manages the player's weapon loadout, unlocks, and runtime switching.
    /// Supports hotkeys (Q, 1, 2, 3), mouse scroll wheel, and UI button switching.
    /// Decoupled and mobile-ready with zero allocations during gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    public class WeaponArsenalManager : MonoBehaviour
    {
        public static WeaponArsenalManager Instance { get; private set; }

        public const int SlotBinaryRifle = 0;
        public const int SlotScatterShotgun = 1;
        public const int SlotQuantumArc = 2;
        public const int TotalSlots = 3;

        [Header("Arsenal Loadout")]
        [SerializeField] private WeaponBase[] weapons = new WeaponBase[TotalSlots];
        [SerializeField] private bool[] unlockedWeapons = new bool[TotalSlots] { true, false, false };

        [Header("Audio")]
        [SerializeField] private AudioClip weaponSwapClip;

        // ── Events ────────────────────────────────────────────────────────────
        public static event Action<WeaponBase, int> OnWeaponSwapped;
        public static event Action<int>            OnWeaponUnlocked;

        // ── Runtime State ─────────────────────────────────────────────────────
        public int CurrentSlotIndex => _currentSlotIndex;
        public WeaponBase CurrentWeapon => (_currentSlotIndex >= 0 && _currentSlotIndex < weapons.Length) ? weapons[_currentSlotIndex] : null;

        private int _currentSlotIndex = 0;
        private PlayerCombat _combat;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _combat = GetComponent<PlayerCombat>();
            if (_combat == null)
            {
                _combat = FindFirstObjectByType<PlayerCombat>();
            }

            EnsureWeaponsInitialized();
        }

        private void Start()
        {
            // Equip starting weapon
            EquipSlot(_currentSlotIndex, silent: true);
        }

        private void EnsureWeaponsInitialized()
        {
            // Slot 0: Binary Rifle
            if (weapons[SlotBinaryRifle] == null)
            {
                weapons[SlotBinaryRifle] = GetComponentInChildren<BinaryRifle>();
                if (weapons[SlotBinaryRifle] == null)
                {
                    weapons[SlotBinaryRifle] = gameObject.AddComponent<BinaryRifle>();
                }
            }

            // Slot 1: Scatter Plasma Shotgun
            if (weapons[SlotScatterShotgun] == null)
            {
                weapons[SlotScatterShotgun] = GetComponentInChildren<ScatterPlasmaShotgun>();
                if (weapons[SlotScatterShotgun] == null)
                {
                    weapons[SlotScatterShotgun] = gameObject.AddComponent<ScatterPlasmaShotgun>();
                }
            }

            // Slot 2: Quantum Arc Beam
            if (weapons[SlotQuantumArc] == null)
            {
                weapons[SlotQuantumArc] = GetComponentInChildren<QuantumArcBeam>();
                if (weapons[SlotQuantumArc] == null)
                {
                    weapons[SlotQuantumArc] = gameObject.AddComponent<QuantumArcBeam>();
                }
            }

            // Disable all weapons initially; EquipSlot will enable the active one
            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] != null)
                {
                    weapons[i].enabled = false;
                }
            }
        }

        private void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            HandleKeyboardInput();
            HandleScrollInput();
#endif
        }

        private void HandleKeyboardInput()
        {
            if (Input.GetKeyDown(KeyCode.Q))
            {
                SwitchToNextWeapon();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                SwitchToSlot(SlotBinaryRifle);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                SwitchToSlot(SlotScatterShotgun);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                SwitchToSlot(SlotQuantumArc);
            }
        }

        private void HandleScrollInput()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll > 0.05f)
            {
                SwitchToPreviousWeapon();
            }
            else if (scroll < -0.05f)
            {
                SwitchToNextWeapon();
            }
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Unlocks a weapon slot and immediately equips it.
        /// </summary>
        public void UnlockWeapon(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TotalSlots) return;

            unlockedWeapons[slotIndex] = true;
            OnWeaponUnlocked?.Invoke(slotIndex);

            SwitchToSlot(slotIndex);
            Debug.Log($"[WeaponArsenalManager] Unlocked slot {slotIndex}: {weapons[slotIndex]?.weaponName}");
        }

        /// <summary>
        /// Checks whether a specific weapon slot is unlocked.
        /// </summary>
        public bool IsWeaponUnlocked(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TotalSlots) return false;
            return unlockedWeapons[slotIndex];
        }

        /// <summary>
        /// Returns the weapon instance in the specified slot.
        /// </summary>
        public WeaponBase GetWeaponInSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TotalSlots) return null;
            return weapons[slotIndex];
        }

        /// <summary>
        /// Switches to the specified slot index if unlocked.
        /// </summary>
        public bool SwitchToSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= TotalSlots) return false;
            if (!unlockedWeapons[slotIndex]) return false;
            if (slotIndex == _currentSlotIndex && CurrentWeapon != null && CurrentWeapon.enabled) return false;

            EquipSlot(slotIndex, silent: false);
            return true;
        }

        /// <summary>
        /// Cycles to the next unlocked weapon slot.
        /// </summary>
        public void SwitchToNextWeapon()
        {
            for (int offset = 1; offset < TotalSlots; offset++)
            {
                int candidate = (_currentSlotIndex + offset) % TotalSlots;
                if (unlockedWeapons[candidate])
                {
                    EquipSlot(candidate, silent: false);
                    return;
                }
            }
        }

        /// <summary>
        /// Cycles to the previous unlocked weapon slot.
        /// </summary>
        public void SwitchToPreviousWeapon()
        {
            for (int offset = 1; offset < TotalSlots; offset++)
            {
                int candidate = (_currentSlotIndex - offset + TotalSlots) % TotalSlots;
                if (unlockedWeapons[candidate])
                {
                    EquipSlot(candidate, silent: false);
                    return;
                }
            }
        }

        private void EquipSlot(int slotIndex, bool silent)
        {
            if (slotIndex < 0 || slotIndex >= TotalSlots) return;

            // Disable previous weapon
            if (_currentSlotIndex >= 0 && _currentSlotIndex < weapons.Length && weapons[_currentSlotIndex] != null)
            {
                weapons[_currentSlotIndex].enabled = false;
            }

            _currentSlotIndex = slotIndex;
            WeaponBase newWeapon = weapons[_currentSlotIndex];

            if (newWeapon != null)
            {
                newWeapon.enabled = true;

                if (_combat != null)
                {
                    _combat.EquipWeapon(newWeapon);
                }
            }

            if (!silent)
            {
                PlaySwapAudio();
            }

            OnWeaponSwapped?.Invoke(newWeapon, _currentSlotIndex);
            Debug.Log($"[WeaponArsenalManager] Equipped Slot {_currentSlotIndex}: {newWeapon?.weaponName}");
        }

        private void PlaySwapAudio()
        {
            if (AudioManager.Instance == null) return;

            if (weaponSwapClip != null)
            {
                AudioManager.Instance.PlayUI(weaponSwapClip, 0.85f);
            }
            else
            {
                // Subtle UI chime on switch
                AudioManager.Instance.PlayUI(null, 0.7f); // safely guarded in AudioManager
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
