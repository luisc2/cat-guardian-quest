using System.Collections.Generic;
using UnityEngine;
using CatKeeper.Core;

namespace CatKeeper.Abilities
{
    /// <summary>
    /// Ability_EMPPulseSO — Quantum EMP Purr Blast.
    /// Emits a high-frequency electromagnetic shockwave that stuns normal enemies,
    /// repels with knockback, instantly vaporizes spectral enemies (like Echo-Shards),
    /// and neutralizes hostile projectiles in the blast radius.
    /// </summary>
    [CreateAssetMenu(fileName = "Ability_EMPPulse", menuName = "CatKeeper/Abilities/EMP Pulse", order = 1)]
    public class Ability_EMPPulseSO : CatAbilitySO
    {
        [Header("Shockwave Mechanics")]
        [Tooltip("Stun duration applied to surviving mechanical/void enemies.")]
        [SerializeField] private float stunDuration = 2.5f;

        [Tooltip("Impulse knockback force.")]
        [SerializeField] private float knockbackForce = 4.5f;

        [Tooltip("Direct blast damage.")]
        [SerializeField] private float damage = 25f;

        [Tooltip("Destroys spectral Echo-Shards instantly on contact.")]
        [SerializeField] private bool vaporizeEchoShards = true;

        [Tooltip("Destroys hostile enemy projectiles in blast zone.")]
        [SerializeField] private bool neutralizeProjectiles = true;

        [Header("Feedback")]
        [SerializeField] private GameObject vfxPrefab;
        [SerializeField] private AudioClip sfxClip;
        [SerializeField] private float cameraShakeIntensity = 0.65f;

        private static readonly Collider[] _hitBuffer = new Collider[48];

        public override void Initialize(GameObject source)
        {
            if (string.IsNullOrEmpty(AbilityID)) AbilityID = "EMP_Pulse";
            if (string.IsNullOrEmpty(DisplayName)) DisplayName = "Pulso EMP Quântico";
            if (CooldownDuration <= 0f) CooldownDuration = 7.0f;
            if (StabilityCost <= 0f) StabilityCost = 10.0f;
            if (radius <= 0f) radius = 6.5f;
        }

        public override void Execute(GameObject source, Transform catAnchor)
        {
            Vector3 center = (catAnchor != null) ? catAnchor.position : (source != null ? source.transform.position : Vector3.zero);

            // Zero-GC OverlapSphereNonAlloc
            int hitCount = Physics.OverlapSphereNonAlloc(center, radius, _hitBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hitBuffer[i];
                if (col == null) continue;

                // 1. Process Enemies
                var enemyAI = col.GetComponentInParent<EnemyAI>();
                if (enemyAI != null)
                {
                    if (vaporizeEchoShards && enemyAI.Archetype == EnemyAI.EnemyArchetype.EchoShard)
                    {
                        var health = enemyAI.GetComponent<EnemyHealth>() ?? enemyAI.GetComponentInChildren<EnemyHealth>();
                        if (health != null) health.TakeDamage(new DamageInfo(9999f));
                        else Destroy(enemyAI.gameObject);
                        continue;
                    }

                    enemyAI.ApplyStun(stunDuration);

                    Vector3 knockbackDir = (col.transform.position - center);
                    knockbackDir.y = 0f;
                    if (knockbackDir.sqrMagnitude < 0.01f) knockbackDir = (source != null ? source.transform.forward : Vector3.forward);
                    knockbackDir.Normalize();

                    enemyAI.ApplyKnockback(knockbackDir, knockbackForce);

                    var damageable = col.GetComponentInParent<IDamageable>();
                    damageable?.TakeDamage(new DamageInfo(damage));
                }

                // 2. Neutralize Projectiles
                if (neutralizeProjectiles)
                {
                    if (col.CompareTag("EnemyProjectile") || col.name.Contains("Projectile") || col.name.Contains("Laser"))
                    {
                        var proj = col.GetComponentInParent<LaserProjectile>();
                        if (proj != null)
                        {
                            proj.gameObject.SetActive(false);
                        }
                    }
                }
            }

            // VFX Feedback
            Vector3 vfxPos = center + Vector3.up * 0.1f;
            if (CatKeeper.VFX.CombatVFXManager.Instance != null)
            {
                CatKeeper.VFX.CombatVFXManager.Instance.TriggerEMPShockwave(center, radius);
            }
            else if (vfxPrefab != null)
            {
                GameObject vfx = Instantiate(vfxPrefab, vfxPos, Quaternion.identity);
                var shockwave = vfx.GetComponent<EMPShockwaveEffect>();
                if (shockwave == null) shockwave = vfx.AddComponent<EMPShockwaveEffect>();
                shockwave.TriggerShockwave(radius);
                Destroy(vfx, 2.0f);
            }
            else
            {
                GameObject shockwaveGO = new GameObject("EMP_Procedural_Shockwave", typeof(EMPShockwaveEffect));
                shockwaveGO.transform.position = vfxPos;
                var shockwave = shockwaveGO.GetComponent<EMPShockwaveEffect>();
                shockwave.TriggerShockwave(radius);
            }

            // Audio & Camera
            if (sfxClip != null)
            {
                AudioSource.PlayClipAtPoint(sfxClip, center);
            }
            CatSystem.RequestCameraShake(cameraShakeIntensity);

            // Haptics
            MobileHaptics.TriggerMediumImpact();
        }

        public override void Tick(float deltaTime, CatKeeper.Core.IMapAnchors anchors, CatKeeper.Core.ICatSystem catSystem) { }

        public override void Cancel() { }
    }
}
