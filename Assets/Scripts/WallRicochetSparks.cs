using System.Collections;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// WallRicochetSparks — Spawns high-velocity incandescent ricochet sparks when
    /// projectiles strike walls or obstacles. Calculates true specular reflection vector
    /// r = d - 2(d.n)n and uses stretched billboards with gravity arcing for realistic feedback.
    /// </summary>
    [DisallowMultipleComponent]
    public class WallRicochetSparks : MonoBehaviour
    {
        [Header("Spark Settings")]
        [SerializeField] private int sparkCount = 24;
        [SerializeField] private float minSpeed = 8f;
        [SerializeField] private float maxSpeed = 16f;
        [SerializeField] private float sparkLifetime = 0.28f;
        [SerializeField] private float gravityModifier = 0.85f;
        [SerializeField] private Color hotSparkColor = new Color(1f, 0.95f, 0.4f, 1f); // HDR Sun Yellow
        [SerializeField] private Color coolSparkColor = new Color(1f, 0.4f, 0.05f, 0.8f); // Ember Orange

        [Header("Impact Flash")]
        [SerializeField] private bool enableLightFlash = true;
        [SerializeField] private float lightIntensity = 3.5f;
        [SerializeField] private float lightRange = 3f;

        private ParticleSystem _sparksPS;
        private Light _flashLight;

        private void Awake()
        {
            EnsureComponents();
        }

        private void EnsureComponents()
        {
            _sparksPS = GetComponent<ParticleSystem>();
            if (_sparksPS == null)
            {
                _sparksPS = gameObject.AddComponent<ParticleSystem>();
            }

            ConfigureSparks();

            if (enableLightFlash)
            {
                _flashLight = GetComponentInChildren<Light>();
                if (_flashLight == null)
                {
                    GameObject lightGO = new GameObject("ImpactFlashLight");
                    lightGO.transform.SetParent(transform, false);
                    _flashLight = lightGO.AddComponent<Light>();
                    _flashLight.type = LightType.Point;
                    _flashLight.color = new Color(1f, 0.75f, 0.3f);
                    _flashLight.intensity = lightIntensity;
                    _flashLight.range = lightRange;
                    _flashLight.shadows = LightShadows.None;
                }
            }
        }

        private void ConfigureSparks()
        {
            _sparksPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sparksPS.main;
            main.duration = 0.3f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, sparkLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.gravityModifier = gravityModifier;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            // Gradient: Hot bright yellow -> Glowing ember orange -> Fade to transparent
            var grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(hotSparkColor, 0.0f),
                    new GradientColorKey(coolSparkColor, 0.6f),
                    new GradientColorKey(new Color(0.8f, 0.1f, 0f), 1.0f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1.0f, 0.0f),
                    new GradientAlphaKey(0.9f, 0.7f),
                    new GradientAlphaKey(0.0f, 1.0f)
                }
            );
            main.startColor = new ParticleSystem.MinMaxGradient(grad);

            // Emission: Burst only
            var emission = _sparksPS.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)sparkCount) });

            // Shape: Narrow cone in reflection direction
            var shape = _sparksPS.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.08f;

            // Renderer: Stretched Billboard along velocity vector
            var renderer = GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.18f;
                renderer.lengthScale = 2.2f;

                Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (particleShader == null) particleShader = Shader.Find("Mobile/Particles/Additive");

                if (particleShader != null && renderer.sharedMaterial == null)
                {
                    Material mat = new Material(particleShader);
                    mat.color = hotSparkColor;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", hotSparkColor * 3f);
                    renderer.material = mat;
                }
            }
        }

        /// <summary>
        /// Triggers the wall ricochet sparks oriented along the specular reflection direction.
        /// </summary>
        public void PlayRicochet(Vector3 hitPoint, Vector3 hitNormal, Vector3 incomingDir)
        {
            // Compute specular reflection vector: r = d - 2(d.n)n
            incomingDir.Normalize();
            hitNormal.Normalize();
            Vector3 reflectDir = incomingDir - 2f * Vector3.Dot(incomingDir, hitNormal) * hitNormal;
            if (reflectDir.sqrMagnitude < 0.01f) reflectDir = hitNormal;
            reflectDir.Normalize();

            transform.position = hitPoint + hitNormal * 0.02f;
            transform.rotation = Quaternion.LookRotation(reflectDir);

            if (_sparksPS != null)
            {
                _sparksPS.Clear();
                _sparksPS.Play();
            }

            if (_flashLight != null)
            {
                StopAllCoroutines();
                StartCoroutine(CoFlashLight());
            }
        }

        private IEnumerator CoFlashLight()
        {
            _flashLight.enabled = true;
            _flashLight.intensity = lightIntensity;

            float duration = 0.12f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _flashLight.intensity = Mathf.Lerp(lightIntensity, 0f, elapsed / duration);
                yield return null;
            }

            _flashLight.enabled = false;
        }
    }
}
