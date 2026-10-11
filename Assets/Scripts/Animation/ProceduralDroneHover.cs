using UnityEngine;
using UnityEngine.AI;

namespace CatKeeper.Animation
{
    /// <summary>
    /// ProceduralDroneHover — Zero-GC aerial flight animation for drone enemies.
    /// Handles procedural bobbing, bank-leaning into velocity turns, and pitch-tilting.
    /// </summary>
    [DisallowMultipleComponent]
    public class ProceduralDroneHover : MonoBehaviour
    {
        [Header("Hover Dynamics")]
        [Tooltip("Base height offset above ground.")]
        [SerializeField] private float hoverHeight = 0.85f;

        [Tooltip("Amplitude of vertical bobbing in meters.")]
        [SerializeField] private float bobAmplitude = 0.15f;

        [Tooltip("Frequency of vertical bobbing.")]
        [SerializeField] private float bobFrequency = 2.4f;

        [Header("Banking & Tilting")]
        [Tooltip("Maximum tilt angle when moving forward.")]
        [SerializeField] private float maxPitchAngle = 20f;

        [Tooltip("Maximum roll/banking angle when turning.")]
        [SerializeField] private float maxRollAngle = 25f;

        [Tooltip("Smoothing speed for rotational tilt transitions.")]
        [SerializeField] private float tiltSmoothSpeed = 8f;

        private NavMeshAgent _agent;
        private Vector3 _baseLocalPosition;
        private Quaternion _currentTilt = Quaternion.identity;
        private Vector3 _lastVelocity;

        private void Awake()
        {
            _agent = GetComponentInParent<NavMeshAgent>();
            _baseLocalPosition = transform.localPosition;
            if (_baseLocalPosition.y < 0.1f)
            {
                _baseLocalPosition.y = hoverHeight;
            }
        }

        private void Update()
        {
            float time = Time.time;

            // 1. Procedural Vertical Bobbing
            float bob = Mathf.Sin(time * bobFrequency) * bobAmplitude;
            transform.localPosition = _baseLocalPosition + new Vector3(0f, bob, 0f);

            // 2. Velocity-based Banking and Pitch
            if (_agent != null && _agent.enabled)
            {
                Vector3 vel = _agent.velocity;
                float speed = vel.magnitude;
                float maxSpeed = Mathf.Max(0.1f, _agent.speed);
                float speedFraction = Mathf.Clamp01(speed / maxSpeed);

                // Forward pitch tilt
                float targetPitch = speedFraction * maxPitchAngle;

                // Angular turn rate -> Roll tilt
                Vector3 localVel = transform.InverseTransformDirection(vel);
                float targetRoll = -Mathf.Clamp(localVel.x / maxSpeed, -1f, 1f) * maxRollAngle;

                Quaternion targetRot = Quaternion.Euler(targetPitch, 0f, targetRoll);
                _currentTilt = Quaternion.Slerp(_currentTilt, targetRot, Time.deltaTime * tiltSmoothSpeed);
                transform.localRotation = _currentTilt;
            }
        }
    }
}
