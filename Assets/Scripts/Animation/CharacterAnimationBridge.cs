using UnityEngine;

namespace CatKeeper.Animation
{
    /// <summary>
    /// CharacterAnimationBridge — Zero-GC presentation bridge between gameplay logic and Mecanim.
    /// Mixamo & Meshy.ai ready: precomputes string hashes and applies damped float transitions.
    /// 100% resilient to placeholders: if no Animator is attached or found in children, all methods
    /// return immediately with zero exceptions, allowing primitive geometries to operate silently.
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterAnimationBridge : MonoBehaviour
    {
        [Header("Animator Reference")]
        [Tooltip("Target Animator component. If unassigned, automatically looks on this GameObject and children.")]
        [SerializeField] private Animator animator;

        [Header("Smoothing & Damping")]
        [Tooltip("Damping time in seconds for float parameter transitions (Idle -> Walk -> Run).")]
        [SerializeField] private float dampTime = 0.1f;

        // ── Precomputed String Hashes (Zero-GC Parameter Lookups) ──────────────
        private static readonly int HashSpeed          = Animator.StringToHash("Speed");
        private static readonly int HashIsAttacking    = Animator.StringToHash("IsAttacking");
        private static readonly int HashIsCarryingCat  = Animator.StringToHash("IsCarryingCat");
        private static readonly int HashTakeDamage     = Animator.StringToHash("TakeDamage");
        private static readonly int HashDie            = Animator.StringToHash("Die");

        public Animator AnimatorComponent => animator;
        public bool HasAnimator => animator != null;

        private bool _hasSpeedParam;
        private bool _hasAttackParam;
        private bool _hasCarryingCatParam;
        private bool _hasDamageParam;
        private bool _hasDieParam;

        private void Awake()
        {
            if (animator == null)
            {
                if (!TryGetComponent(out animator))
                {
                    animator = GetComponentInChildren<Animator>();
                }
            }

            CacheParameters();
        }

        private void CacheParameters()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;

            foreach (var p in animator.parameters)
            {
                if (p.nameHash == HashSpeed) _hasSpeedParam = true;
                else if (p.nameHash == HashIsAttacking) _hasAttackParam = true;
                else if (p.nameHash == HashIsCarryingCat) _hasCarryingCatParam = true;
                else if (p.nameHash == HashTakeDamage) _hasDamageParam = true;
                else if (p.nameHash == HashDie) _hasDieParam = true;
            }
        }

        /// <summary>
        /// Smoothly updates the movement speed parameter for blending between Idle, Walk, and Run states.
        /// Zero allocations, damped transition using Time.deltaTime.
        /// </summary>
        public void SetMovementSpeed(float speed)
        {
            if (animator == null || !animator.isActiveAndEnabled || !_hasSpeedParam) return;

            animator.SetFloat(HashSpeed, speed, dampTime, Time.deltaTime);
        }

        /// <summary>
        /// Triggers the attack animation state.
        /// </summary>
        public void TriggerAttack()
        {
            if (animator == null || !animator.isActiveAndEnabled || !_hasAttackParam) return;

            animator.SetTrigger(HashIsAttacking);
        }

        /// <summary>
        /// Updates upper-body layer or carrying pose when the player picks up or drops the Quantum Cat.
        /// </summary>
        public void SetCarryingCat(bool isCarrying)
        {
            if (animator == null || !animator.isActiveAndEnabled || !_hasCarryingCatParam) return;

            animator.SetBool(HashIsCarryingCat, isCarrying);
        }

        /// <summary>
        /// Dispatches a hit reaction flinch trigger upon taking damage.
        /// </summary>
        public void TriggerDamage()
        {
            if (animator == null || !animator.isActiveAndEnabled || !_hasDamageParam) return;

            animator.SetTrigger(HashTakeDamage);
        }

        /// <summary>
        /// Dispatches the death trigger for ragdoll or death animation sequence.
        /// </summary>
        public void TriggerDeath()
        {
            if (animator == null || !animator.isActiveAndEnabled || !_hasDieParam) return;

            animator.SetTrigger(HashDie);
        }

        // ── Animation Event Hooks for Mixamo / Meshy.ai Clipart ───────────────
        /// <summary>
        /// Optional Animation Event callback hook for melee impact frames (called directly by Animation Clips).
        /// </summary>
        public void OnAnimEvent_AttackImpact()
        {
            // Hook available for custom melee hitboxes or SFX
        }

        /// <summary>
        /// Optional Animation Event callback hook for footstep audio triggers.
        /// </summary>
        public void OnAnimEvent_Footstep()
        {
            // Hook available for procedural footstep audio
        }
    }
}
