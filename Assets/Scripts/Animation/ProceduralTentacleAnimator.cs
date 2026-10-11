using UnityEngine;
using UnityEngine.AI;

namespace CatKeeper.Animation
{
    /// <summary>
    /// ProceduralTentacleAnimator — High-performance Zero-GC procedural undulating animation
    /// for multi-segmented tentacle horrors and rigged appendages.
    /// Operates in LateUpdate to overlay natural undulating sine/cosine waves, fluid drag,
    /// and aggressive attack lashing on top of any root transform or skeleton.
    /// </summary>
    [DisallowMultipleComponent]
    public class ProceduralTentacleAnimator : MonoBehaviour
    {
        private struct BoneSegment
        {
            public Transform Transform;
            public Quaternion BaseLocalRotation;
            public int ChainIndex;
            public float NormalizedDepth;
            public float PhaseOffset;
        }

        [Header("Tentacle Wave Dynamics")]
        [Tooltip("Base speed of the undulating wave cycle.")]
        [SerializeField] private float baseWaveSpeed = 3.5f;

        [Tooltip("Base angular amplitude of the tentacle wave in degrees.")]
        [SerializeField] private float baseWaveAmplitude = 22f;

        [Tooltip("Spatial frequency of the wave along the length of each tentacle.")]
        [SerializeField] private float waveFrequency = 4.2f;

        [Header("Locomotion Reactivity")]
        [Tooltip("How much tentacles trail backwards when moving fast.")]
        [SerializeField] private float locomotionDragAngle = 18f;

        [Tooltip("Speed multiplier applied to wave undulation when moving at full sprint.")]
        [SerializeField] private float moveSpeedMultiplier = 2.0f;

        [Header("Floating / Hovering Body")]
        [Tooltip("Optional hover bobbing applied to the root transform or main spine.")]
        [SerializeField] private bool enableBodyHover = true;
        [SerializeField] private float hoverAmplitude = 0.12f;
        [SerializeField] private float hoverFrequency = 2.0f;

        [Header("Attack Flaring")]
        [Tooltip("Temporary multiplier applied during melee attack lashing.")]
        [SerializeField] private float attackFlareMultiplier = 1.8f;

        private BoneSegment[] _segments;
        private NavMeshAgent _agent;
        private Transform _bodyRoot;
        private Vector3 _bodyBaseLocalPosition;
        private float _attackFlareTimer;
        private float _currentFlareWeight = 1f;

        private void Awake()
        {
            _agent = GetComponentInParent<NavMeshAgent>();
            InitializeSkeleton();
        }

        private void InitializeSkeleton()
        {
            var smr = GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.bones == null || smr.bones.Length == 0)
            {
                return;
            }

            Transform rootBone = smr.rootBone != null ? smr.rootBone : transform;
            _bodyRoot = rootBone;
            _bodyBaseLocalPosition = rootBone.localPosition;

            var segmentList = new System.Collections.Generic.List<BoneSegment>();
            int currentChain = 0;

            // Traverse and identify branch chains under the torso / central cluster
            for (int i = 0; i < smr.bones.Length; i++)
            {
                Transform b = smr.bones[i];
                if (b == null || b == rootBone) continue;

                // Identify if this bone is a branch starter or continuation
                int depth = GetBoneDepthFromRoot(b, rootBone);
                if (depth < 2) continue; // Keep core torso stable

                currentChain = Mathf.Abs(b.name.GetHashCode()) % 16;
                float normalizedDepth = Mathf.Clamp01(depth / 8.0f);

                segmentList.Add(new BoneSegment
                {
                    Transform = b,
                    BaseLocalRotation = b.localRotation,
                    ChainIndex = currentChain,
                    NormalizedDepth = normalizedDepth,
                    PhaseOffset = currentChain * 0.85f + i * 0.35f
                });
            }

            _segments = segmentList.ToArray();
        }

        private int GetBoneDepthFromRoot(Transform bone, Transform root)
        {
            int depth = 0;
            Transform current = bone;
            while (current != null && current != root && current.parent != null)
            {
                depth++;
                current = current.parent;
            }
            return depth;
        }

        /// <summary>
        /// Triggers temporary aggressive tentacle lashing/flaring for attacks.
        /// </summary>
        public void TriggerAttackLash(float duration = 0.8f)
        {
            _attackFlareTimer = duration;
        }

        private void LateUpdate()
        {
            if (_segments == null || _segments.Length == 0) return;

            float time = Time.time;
            float speedFactor = 1.0f;
            float dragFactor = 0.0f;

            if (_agent != null && _agent.enabled)
            {
                float currentSpeed = _agent.velocity.magnitude;
                float maxSpeed = Mathf.Max(0.1f, _agent.speed);
                float speedRatio = Mathf.Clamp01(currentSpeed / maxSpeed);

                speedFactor = Mathf.Lerp(1.0f, moveSpeedMultiplier, speedRatio);
                dragFactor = speedRatio * locomotionDragAngle;
            }

            // Attack flare decay
            if (_attackFlareTimer > 0f)
            {
                _attackFlareTimer -= Time.deltaTime;
                _currentFlareWeight = Mathf.Lerp(_currentFlareWeight, attackFlareMultiplier, Time.deltaTime * 8f);
            }
            else
            {
                _currentFlareWeight = Mathf.Lerp(_currentFlareWeight, 1.0f, Time.deltaTime * 4f);
            }

            float activeWaveSpeed = baseWaveSpeed * speedFactor * _currentFlareWeight;
            float activeWaveAmp = baseWaveAmplitude * _currentFlareWeight;

            // 1. Organic Body Hovering (Zero-GC sine bob)
            if (enableBodyHover && _bodyRoot != null)
            {
                float hoverOffset = Mathf.Sin(time * hoverFrequency) * hoverAmplitude;
                _bodyRoot.localPosition = _bodyBaseLocalPosition + new Vector3(0f, hoverOffset, 0f);
            }

            // 2. Harmonic Undulation along each Tentacle Chain
            int count = _segments.Length;
            for (int i = 0; i < count; i++)
            {
                ref var seg = ref _segments[i];
                if (seg.Transform == null) continue;

                float depthFactor = seg.NormalizedDepth;
                float phase = seg.PhaseOffset + depthFactor * waveFrequency;

                // Dual-axis sinusoidal ripple for 3D spiraling/slithering motion
                float waveX = Mathf.Sin(time * activeWaveSpeed + phase) * activeWaveAmp * depthFactor;
                float waveZ = Mathf.Cos(time * activeWaveSpeed * 0.75f + phase) * (activeWaveAmp * 0.85f) * depthFactor;
                float dragY = dragFactor * depthFactor; // Fluid resistance pull

                Quaternion ripple = Quaternion.Euler(waveX - dragY, waveZ * 0.5f, waveZ);
                seg.Transform.localRotation = seg.BaseLocalRotation * ripple;
            }
        }
    }
}
