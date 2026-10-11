using UnityEngine;

namespace CatKeeper
{
    [CreateAssetMenu(fileName = "NewCatArchetype", menuName = "CatKeeper/Cat Archetype", order = 10)]
    public class CatArchetypeSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string archetypeName = "TAURIEL-01";
        [SerializeField, TextArea(2, 4)] private string description = "O Simbiótico Instável — emite ondas de choque de ressonância a cada sequência de eliminações.";
        [SerializeField] private Sprite archetypeIcon;
        [SerializeField] private Color themeColor = Color.cyan;

        [Header("Passive Behavior Strategy")]
        [SerializeField] private CatPassiveBehaviorSO passiveBehavior;

        [Header("Containment Links Settings")]
        [Tooltip("Number of containment links holding the cat in player arms before ejection.")]
        [SerializeField] private int maxContainmentLinks = 3;
        [Tooltip("Damage required to break one containment link.")]
        [SerializeField] private float damagePerContainmentLink = 15f;
        [Tooltip("Time without taking damage before containment links start regenerating.")]
        [SerializeField] private float linkRegenDelay = 4.0f;
        [Tooltip("Time in seconds to regenerate one containment link.")]
        [SerializeField] private float linkRegenRate = 3.0f;

        [Header("Passive Stability Drain")]
        [Tooltip("Stability drained per second while holding the cat.")]
        [SerializeField] private float stabilityDrainPerSecond = 0.5f;

        // Public Properties
        public string ArchetypeName => archetypeName;
        public string Description => description;
        public Sprite ArchetypeIcon => archetypeIcon;
        public Color ThemeColor => themeColor;
        public CatPassiveBehaviorSO PassiveBehavior => passiveBehavior;

        public int MaxContainmentLinks => maxContainmentLinks;
        public float DamagePerContainmentLink => damagePerContainmentLink;
        public float LinkRegenDelay => linkRegenDelay;
        public float LinkRegenRate => linkRegenRate;
        public float StabilityDrainPerSecond => stabilityDrainPerSecond;

        // Modifiers forwarded from passive behavior
        public float ReloadTimeMultiplier => passiveBehavior != null ? passiveBehavior.ReloadTimeMultiplier : 1f;
        public float DashCooldownMultiplier => passiveBehavior != null ? passiveBehavior.DashCooldownMultiplier : 1f;
        public float WeaponDamageMultiplier => passiveBehavior != null ? passiveBehavior.WeaponDamageMultiplier : 1f;
    }
}
