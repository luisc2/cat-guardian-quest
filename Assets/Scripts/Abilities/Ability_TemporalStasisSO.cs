using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper.Abilities
{
    /// <summary>
    /// Ability_TemporalStasisSO — Temporal Stasis Bubble.
    /// Spawns a localized distortion sphere that decelerates trapped enemies by 70%
    /// for 4 seconds, giving the player tactical dominance and repositioning freedom.
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_TemporalStasis", menuName = "CatKeeper/Abilities/Temporal Stasis", order = 2)]
    public class Ability_TemporalStasisSO : CatAbilitySO
    {
        [Header("Stasis Bubble Settings")]
        [Tooltip("Duration of the active distortion field in seconds.")]
        [SerializeField] private float duration = 4.0f;

        [Tooltip("Speed multiplier for enemies caught inside (0.30 = 70% deceleration).")]
        [SerializeField] private float speedMultiplier = 0.30f;

        [Header("Visual & Audio")]
        [SerializeField] private GameObject stasisDomePrefab;
        [SerializeField] private AudioClip activateSFX;
        [SerializeField] private float cameraShakeIntensity = 0.35f;

        public override void Initialize(GameObject source)
        {
            if (string.IsNullOrEmpty(AbilityID)) AbilityID = "Temporal_Stasis";
            if (string.IsNullOrEmpty(DisplayName)) DisplayName = "Estase Temporal";
            if (CooldownDuration <= 0f) CooldownDuration = 9.0f;
            if (StabilityCost <= 0f) StabilityCost = 15.0f;
            if (radius <= 0f) radius = 5.5f;
        }

        public override void Execute(GameObject source, Transform catAnchor)
        {
            Vector3 spawnPos = (catAnchor != null) ? catAnchor.position : (source != null ? source.transform.position : Vector3.zero);

            if (stasisDomePrefab != null)
            {
                GameObject dome = Instantiate(stasisDomePrefab, spawnPos, Quaternion.identity);
                var slowField = dome.GetComponent<QuantumSlowField>();
                if (slowField != null)
                {
                    slowField.Configure(radius, duration, speedMultiplier);
                }
                else
                {
                    Destroy(dome, duration);
                }
            }
            else
            {
                // Procedural Stasis Dome fallback
                GameObject domeObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                domeObj.name = "TemporalStasis_Dome";
                domeObj.transform.position = spawnPos;
                domeObj.transform.localScale = Vector3.one * (radius * 2f);

                var col = domeObj.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;

                var slowField = domeObj.AddComponent<QuantumSlowField>();
                slowField.Configure(radius, duration, speedMultiplier);
            }

            if (activateSFX != null)
            {
                AudioSource.PlayClipAtPoint(activateSFX, spawnPos);
            }

            CatSystem.RequestCameraShake(cameraShakeIntensity);
            MobileHaptics.TriggerMediumImpact();
        }

        public override void Tick(float deltaTime, CatKeeper.Core.IMapAnchors anchors, CatKeeper.Core.ICatSystem catSystem) { }

        public override void Cancel() { }
    }
}
