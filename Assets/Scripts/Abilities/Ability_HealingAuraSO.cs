using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper.Abilities
{
    /// <summary>
    /// Ability_HealingAuraSO — Passive Biomechanical Healing Aura.
    /// While the player carries the Quantum Cat in their arms, a resonant bio-field
    /// continuously regenerates the player's integrity and repairs quantum stability.
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_HealingAura", menuName = "CatKeeper/Abilities/Healing Aura", order = 3)]
    public class Ability_HealingAuraSO : CatAbilitySO
    {
        [Header("Regeneration Rates")]
        [Tooltip("Health restored per second to the player while holding the cat.")]
        [SerializeField] private float healRatePerSecond = 6.0f;

        [Tooltip("Bonus stability restored per second to the cat while held safely.")]
        [SerializeField] private float stabilityRegenPerSecond = 2.0f;

        [Header("Feedback")]
        [SerializeField] private GameObject auraVfxPrefab;
        [SerializeField] private AudioClip healPulseSFX;

        private GameObject _activeVfxInstance;
        private GameObject _cachedSource;
        private float _pulseTimer;

        public override void Initialize(GameObject source)
        {
            if (string.IsNullOrEmpty(AbilityID)) AbilityID = "Healing_Aura";
            if (string.IsNullOrEmpty(DisplayName)) DisplayName = "Aura de Regeneração";
            CooldownDuration = 0f; // Passive aura — continuous
            StabilityCost = 0f;    // Generates/heals rather than costs
            if (radius <= 0f) radius = 4.0f;

            _cachedSource = source;
        }

        public override void Execute(GameObject source, Transform catAnchor)
        {
            if (source != null) _cachedSource = source;
        }

        public override bool TryExecute(GameObject source, CatKeeper.Core.IMapAnchors anchors, CatKeeper.Core.ICatSystem catSystem)
        {
            Execute(source, (catSystem != null) ? catSystem.transform : null);
            return true;
        }

        public override void Tick(float deltaTime, CatKeeper.Core.IMapAnchors anchors, CatKeeper.Core.ICatSystem catSystem)
        {
            if (catSystem == null) return;

            bool isHeld = (catSystem as CatSystem)?.IsHeld ?? true;

            // Manage visual aura
            if (isHeld)
            {
                if (_activeVfxInstance == null && auraVfxPrefab != null && _cachedSource != null)
                {
                    _activeVfxInstance = Instantiate(auraVfxPrefab, _cachedSource.transform);
                    _activeVfxInstance.transform.localPosition = Vector3.zero;
                }

                if (_activeVfxInstance != null && !_activeVfxInstance.activeSelf)
                {
                    _activeVfxInstance.SetActive(true);
                }

                // Apply continuous regeneration
                float healAmount = healRatePerSecond * deltaTime;
                Transform playerTransform = (anchors != null && anchors.ActivePlayer != null)
                    ? anchors.ActivePlayer
                    : GameObject.FindGameObjectWithTag("Player")?.transform;

                if (playerTransform != null)
                {
                    var damageable = playerTransform.GetComponent<IDamageable>();
                    // If player has IDamageable, restore health if it supports negative damage or healing
                    damageable?.TakeDamage(new DamageInfo(-healAmount));
                }

                if (stabilityRegenPerSecond > 0f)
                {
                    catSystem.RestoreStability(stabilityRegenPerSecond * deltaTime);
                }

                // Periodic sensory haptic pulse (every 2.5s)
                _pulseTimer += deltaTime;
                if (_pulseTimer >= 2.5f)
                {
                    _pulseTimer = 0f;
                    MobileHaptics.TriggerLightImpact();
                    if (healPulseSFX != null && _cachedSource != null)
                    {
                        AudioSource.PlayClipAtPoint(healPulseSFX, _cachedSource.transform.position, 0.4f);
                    }
                }
            }
            else
            {
                if (_activeVfxInstance != null && _activeVfxInstance.activeSelf)
                {
                    _activeVfxInstance.SetActive(false);
                }
                _pulseTimer = 0f;
            }
        }

        public override void Cancel()
        {
            if (_activeVfxInstance != null)
            {
                Destroy(_activeVfxInstance);
                _activeVfxInstance = null;
            }
        }
    }
}
