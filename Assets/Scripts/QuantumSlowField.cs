using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// QuantumSlowField — Temporary gravitational distortion bubble spawned when the cat is dropped.
    /// Traps and slows all enemies crossing its 3.5m radius to 35% speed, allowing the player to reposition.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider))]
    public class QuantumSlowField : MonoBehaviour
    {
        [Header("Distortion Field Settings")]
        [SerializeField] private float _fieldRadius = 3.5f;
        [SerializeField] private float _duration = 4.5f;
        [SerializeField] private float _slowMultiplier = 0.35f;

        [Header("Visual Feedback")]
        [SerializeField] private Transform _visualMesh;
        [SerializeField] private Light _fieldLight;
        [SerializeField] private ParticleSystem _ambientParticles;

        private SphereCollider _sphereCollider;
        private Vector3 _targetScale;
        private float _initialLightIntensity;

        public void Configure(float radius, float duration, float slowMultiplier)
        {
            _fieldRadius = radius;
            _duration = duration;
            _slowMultiplier = slowMultiplier;
            _targetScale = Vector3.one * (_fieldRadius * 2f);
            if (_sphereCollider != null)
            {
                _sphereCollider.radius = _fieldRadius;
            }
        }

        private void Awake()
        {
            _sphereCollider = GetComponent<SphereCollider>();
            _sphereCollider.isTrigger = true;
            _sphereCollider.radius = _fieldRadius;

            _targetScale = Vector3.one * (_fieldRadius * 2f);
            if (_fieldLight != null) _initialLightIntensity = _fieldLight.intensity;
        }

        private void OnEnable()
        {
            if (_visualMesh != null)
                _visualMesh.localScale = Vector3.zero;

            if (_ambientParticles != null)
                _ambientParticles.Play();

            StartCoroutine(FieldLifecycleCoroutine());
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.CompareTag("Enemy") || other.GetComponent<EnemyAI>() != null)
            {
                var enemyAI = other.GetComponent<EnemyAI>();
                if (enemyAI != null)
                {
                    enemyAI.ApplySlow(_slowMultiplier, 0.35f);
                }
            }
        }

        private IEnumerator FieldLifecycleCoroutine()
        {
            // Rapid pop-in expansion (0.2s)
            float popElapsed = 0f;
            while (popElapsed < 0.2f)
            {
                popElapsed += Time.deltaTime;
                float t = popElapsed / 0.2f;
                if (_visualMesh != null)
                    _visualMesh.localScale = Vector3.Lerp(Vector3.zero, _targetScale, t);
                yield return null;
            }

            if (_visualMesh != null) _visualMesh.localScale = _targetScale;

            // Active phase
            yield return new WaitForSeconds(_duration - 0.5f);

            // Dissipate / fade out (0.5s)
            float fadeElapsed = 0f;
            while (fadeElapsed < 0.5f)
            {
                fadeElapsed += Time.deltaTime;
                float t = 1f - (fadeElapsed / 0.5f);
                if (_visualMesh != null)
                    _visualMesh.localScale = Vector3.Lerp(Vector3.zero, _targetScale, t);
                if (_fieldLight != null)
                    _fieldLight.intensity = _initialLightIntensity * t;
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
