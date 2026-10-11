using System.Collections;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// EMPShockwaveEffect — Expanding planar quantum shockwave rings on the ground,
    /// accompanied by outward radial electric floor sparks and a blinding URP light pulse.
    /// Perfectly synced with CatQuantumAbilities EMP radius and stun effect.
    /// </summary>
    [DisallowMultipleComponent]
    public class EMPShockwaveEffect : MonoBehaviour
    {
        [Header("Shockwave Ring Settings")]
        [SerializeField] private float maxRadius = 6.2f;
        [SerializeField] private float expansionDuration = 0.42f;
        [SerializeField] private float initialWidth = 0.35f;
        [SerializeField] private float finalWidth = 0.08f;
        [SerializeField] private Color ringColor = new Color(0.1f, 0.95f, 1f, 1f); // Electric Cyan
        [SerializeField] private int circleSegments = 40;

        [Header("Radial Sparks")]
        [SerializeField] private int sparkCount = 36;
        [SerializeField] private float sparkSpeed = 14f;

        [Header("Light Pulse")]
        [SerializeField] private float peakLightIntensity = 5.5f;
        [SerializeField] private float maxLightRange = 8f;

        private LineRenderer _primaryRing;
        private LineRenderer _secondaryRing;
        private ParticleSystem _radialSparks;
        private Light _empLight;

        private void Awake()
        {
            BuildRings();
            BuildRadialSparks();
            BuildLight();
        }

        private void BuildRings()
        {
            // Primary expanding ring
            GameObject primaryObj = new GameObject("PrimaryShockwaveRing");
            primaryObj.transform.SetParent(transform, false);
            _primaryRing = primaryObj.AddComponent<LineRenderer>();
            ConfigureRingLineRenderer(_primaryRing, ringColor);

            // Secondary harmonic echo ring
            GameObject secondaryObj = new GameObject("SecondaryShockwaveRing");
            secondaryObj.transform.SetParent(transform, false);
            _secondaryRing = secondaryObj.AddComponent<LineRenderer>();
            ConfigureRingLineRenderer(_secondaryRing, new Color(ringColor.r * 0.7f, ringColor.g * 0.9f, 1f, 0.7f));
        }

        private void ConfigureRingLineRenderer(LineRenderer lr, Color col)
        {
            lr.positionCount = circleSegments + 1;
            lr.loop = true;
            lr.useWorldSpace = false;
            lr.enabled = false;
            lr.alignment = LineAlignment.TransformZ; // Flat on XZ plane

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.color = col;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", col * 4.0f);
                lr.material = mat;
            }

            lr.startColor = col;
            lr.endColor = col;
            lr.startWidth = initialWidth;
            lr.endWidth = initialWidth;
        }

        private void BuildRadialSparks()
        {
            GameObject sparksObj = new GameObject("RadialElectricSparks");
            sparksObj.transform.SetParent(transform, false);
            _radialSparks = sparksObj.AddComponent<ParticleSystem>();
            _radialSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _radialSparks.main;
            main.duration = 0.45f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(sparkSpeed * 0.7f, sparkSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.gravityModifier = 0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            // Cyan electric color
            var grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.9f, 1f, 1f), 0f),
                    new GradientColorKey(ringColor, 0.4f),
                    new GradientColorKey(new Color(0.1f, 0.4f, 1f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.8f, 0.6f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            main.startColor = new ParticleSystem.MinMaxGradient(grad);

            // Emission: Burst only
            var emission = _radialSparks.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)sparkCount) });

            // Shape: Circle in horizontal plane
            var shape = _radialSparks.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.3f;
            shape.arc = 360f;
            shape.rotation = new Vector3(90f, 0f, 0f); // Emit horizontally along the floor

            var renderer = sparksObj.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.15f;
                renderer.lengthScale = 2.0f;

                Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (particleShader == null) particleShader = Shader.Find("Mobile/Particles/Additive");

                if (particleShader != null)
                {
                    Material mat = new Material(particleShader);
                    mat.color = ringColor;
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", ringColor * 3.5f);
                    renderer.material = mat;
                }
            }
        }

        private void BuildLight()
        {
            GameObject lightObj = new GameObject("ShockwaveLightPulse");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = Vector3.up * 0.5f;

            _empLight = lightObj.AddComponent<Light>();
            _empLight.type = LightType.Point;
            _empLight.color = ringColor;
            _empLight.intensity = 0f;
            _empLight.range = maxLightRange;
            _empLight.shadows = LightShadows.None;
            _empLight.enabled = false;
        }

        private void OnEnable()
        {
            TriggerShockwave();
        }

        /// <summary>
        /// Detonates the expanding quantum shockwave ring animation.
        /// </summary>
        public void TriggerShockwave(float radiusOverride = -1f)
        {
            float targetRadius = radiusOverride > 0f ? radiusOverride : maxRadius;

            // Align rotation to lie flat on the floor plane
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            StopAllCoroutines();
            StartCoroutine(CoAnimateShockwave(targetRadius));

            if (_radialSparks != null)
            {
                _radialSparks.Clear();
                _radialSparks.Play();
            }
        }

        private IEnumerator CoAnimateShockwave(float targetRadius)
        {
            // Start primary ring
            StartCoroutine(CoExpandRing(_primaryRing, targetRadius, expansionDuration, 0f));

            // Start secondary echo ring with slight delay
            StartCoroutine(CoExpandRing(_secondaryRing, targetRadius * 0.85f, expansionDuration * 0.9f, 0.06f));

            // Animate light pulse
            if (_empLight != null)
            {
                _empLight.enabled = true;
                float lightDuration = expansionDuration * 0.85f;
                float lightElapsed = 0f;

                while (lightElapsed < lightDuration)
                {
                    lightElapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(lightElapsed / lightDuration);

                    // Flash then decay
                    float intensity = (progress < 0.2f)
                        ? Mathf.Lerp(0f, peakLightIntensity, progress / 0.2f)
                        : Mathf.Lerp(peakLightIntensity, 0f, (progress - 0.2f) / 0.8f);

                    _empLight.intensity = intensity;
                    _empLight.range = Mathf.Lerp(2f, maxLightRange, progress);
                    yield return null;
                }

                _empLight.enabled = false;
            }

            yield return new WaitForSeconds(expansionDuration + 0.1f);
            Destroy(gameObject);
        }

        private IEnumerator CoExpandRing(LineRenderer lr, float maxR, float duration, float delay)
        {
            if (lr == null) yield break;

            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            lr.enabled = true;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Ease-out cubic curve: 1 - (1 - t)^3
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                float currentRadius = Mathf.Lerp(0.3f, maxR, easeOut);

                // Update circular ring vertices
                UpdateRingPoints(lr, currentRadius);

                // Fade width and alpha
                float width = Mathf.Lerp(initialWidth, finalWidth, easeOut);
                lr.startWidth = width;
                lr.endWidth = width;

                float alpha = 1f - (t * t);
                Color c = ringColor;
                c.a = alpha;
                lr.startColor = c;
                lr.endColor = c;

                yield return null;
            }

            lr.enabled = false;
        }

        private void UpdateRingPoints(LineRenderer lr, float radius)
        {
            float angleStep = 360f / circleSegments;
            for (int i = 0; i <= circleSegments; i++)
            {
                float angleRad = (i * angleStep) * Mathf.Deg2Rad;
                float x = Mathf.Cos(angleRad) * radius;
                float y = Mathf.Sin(angleRad) * radius;
                // Since this object is rotated 90 degrees around X, (x, y, 0) locally maps to (x, 0, y) in world space
                lr.SetPosition(i, new Vector3(x, y, 0f));
            }
        }
    }
}
