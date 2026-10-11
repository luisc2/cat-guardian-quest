using UnityEngine;

namespace CatKeeper.Core
{
    /// <summary>
    /// MobileInputEnhancer — Mobile Aim-Assist and Sticky Magnetic Targeting.
    /// Casts a zero-allocation sensory cone in front of the player's aim vector.
    /// Detects hostile entities and smoothly biases the aim vector towards high-priority targets
    /// (such as Snatchers escaping with the Quantum Cat or cloaked/spectral Echo-Shards),
    /// providing tactile precision on virtual touchsticks without overriding player agency.
    /// </summary>
    [DisallowMultipleComponent]
    public class MobileInputEnhancer : MonoBehaviour
    {
        [Header("Aim Assist Cone Settings")]
        [Tooltip("Half-angle of the targeting detection cone in degrees (e.g. 15 = +/-15 deg cone).")]
        [SerializeField] private float assistConeAngle = 15f;

        [Tooltip("Maximum detection range for aim magnetism.")]
        [SerializeField] private float maxAssistDistance = 14f;

        [Tooltip("Interpolation strength towards the best target (0 = raw aim, 1 = hard lock).")]
        [Range(0.05f, 0.75f)]
        [SerializeField] private float assistStrength = 0.35f;

        [Header("Target Priority Weights")]
        [Tooltip("Priority multiplier for Snatchers (especially when fleeing with the cat).")]
        [SerializeField] private float snatcherWeight = 3.0f;

        [Tooltip("Priority multiplier for Echo-Shards and Shadow-Striders.")]
        [SerializeField] private float spectralWeight = 2.0f;

        [Tooltip("Layer mask filtering enemies.")]
        [SerializeField] private LayerMask enemyMask = ~0;

        // Static zero-GC query buffer
        private static readonly Collider[] _overlapBuffer = new Collider[36];

        /// <summary>
        /// Evaluates candidates and returns a smoothly guided aim vector.
        /// </summary>
        /// <param name="origin">World position of the player/firepoint.</param>
        /// <param name="rawAimDirection">Normalized aim vector from the virtual right stick.</param>
        /// <returns>Assisted aim vector (normalized).</returns>
        public Vector3 ApplyAimAssist(Vector3 origin, Vector3 rawAimDirection)
        {
            if (rawAimDirection.sqrMagnitude < 0.001f)
                return rawAimDirection;

            Vector3 flatAim = new Vector3(rawAimDirection.x, 0f, rawAimDirection.z).normalized;
            int count = Physics.OverlapSphereNonAlloc(origin, maxAssistDistance, _overlapBuffer, enemyMask);

            float bestScore = -1f;
            Vector3 bestTargetPos = Vector3.zero;
            bool foundTarget = false;

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null) continue;

                var enemyAI = col.GetComponentInParent<EnemyAI>();
                if (enemyAI == null) continue;

                // Ignore already dying enemies
                if (enemyAI.CurrentState == EnemyAI.EnemyStateType.Dying) continue;

                Vector3 toTarget = col.bounds.center - origin;
                toTarget.y = 0f;
                float distSqr = toTarget.sqrMagnitude;

                if (distSqr < 0.25f || distSqr > maxAssistDistance * maxAssistDistance)
                    continue;

                float dist = Mathf.Sqrt(distSqr);
                Vector3 toTargetDir = toTarget / dist;

                float angle = Vector3.Angle(flatAim, toTargetDir);
                if (angle > assistConeAngle)
                    continue;

                // Priority weighting
                float priority = 1.0f;
                if (enemyAI.Archetype == EnemyAI.EnemyArchetype.Snatcher)
                {
                    priority *= snatcherWeight;
                    if (enemyAI.CurrentState == EnemyAI.EnemyStateType.EscapeWithCat)
                        priority *= 1.5f;
                }
                else if (enemyAI.Archetype == EnemyAI.EnemyArchetype.EchoShard || enemyAI.Archetype == EnemyAI.EnemyArchetype.ShadowStrider)
                {
                    priority *= spectralWeight;
                }

                // Closeness to center line (1 = dead center, 0 = at cone edge)
                float angleCloseness = 1f - (angle / assistConeAngle);
                float distanceFactor = 1f - (dist / maxAssistDistance);

                float score = (angleCloseness * 0.65f + distanceFactor * 0.35f) * priority;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestTargetPos = col.bounds.center;
                    foundTarget = true;
                }
            }

            if (!foundTarget) return flatAim;

            Vector3 bestDir = (bestTargetPos - origin);
            bestDir.y = 0f;
            bestDir.Normalize();

            // Slerp seamlessly without jerky snapping
            return Vector3.Slerp(flatAim, bestDir, assistStrength).normalized;
        }

        /// <summary>
        /// Calculates smooth assisted rotation towards highest-priority target using Quaternion.RotateTowards.
        /// </summary>
        public Quaternion GetAssistedRotation(Vector3 origin, Vector3 rawAimDirection, Quaternion currentRotation, float turnSpeed, float deltaTime)
        {
            if (rawAimDirection.sqrMagnitude < 0.001f)
            {
                return currentRotation;
            }

            Vector3 assistedDir = ApplyAimAssist(origin, rawAimDirection);
            if (assistedDir.sqrMagnitude < 0.001f)
            {
                return currentRotation;
            }

            Quaternion targetRot = Quaternion.LookRotation(assistedDir, Vector3.up);
            return Quaternion.RotateTowards(currentRotation, targetRot, turnSpeed * deltaTime);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.8f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, maxAssistDistance);
        }
#endif
    }
}
