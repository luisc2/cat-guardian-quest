using System.Collections;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// PlasmaTracerEffect — High-energy glowing plasma projectile tracer.
    /// Simulates an ionized plasma beam with an ultra-bright HDR core,
    /// dynamic width tapering, and smooth atmospheric dissipation (zero-GC).
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    [DisallowMultipleComponent]
    public class PlasmaTracerEffect : MonoBehaviour
    {
        [Header("Tracer Visuals")]
        [SerializeField] private Color coreColor = new Color(0.15f, 0.95f, 1f, 1f); // Vibrant Cyan
        [SerializeField] private float initialStartWidth = 0.12f;
        [SerializeField] private float initialEndWidth = 0.06f;
        [SerializeField] private float decayDuration = 0.12f;

        private LineRenderer _line;
        private Material _tracerMaterial;
        private Coroutine _fadeCoroutine;
        private static readonly int ColorPropId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            ConfigureLineRenderer();
        }

        private void ConfigureLineRenderer()
        {
            if (_line == null) return;

            _line.positionCount = 2;
            _line.useWorldSpace = true;
            _line.enabled = false;
            _line.alignment = LineAlignment.View;
            _line.textureMode = LineTextureMode.Stretch;

            // Create an additive unlit material for high-intensity Bloom
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            if (shader != null)
            {
                _tracerMaterial = new Material(shader);
                _tracerMaterial.color = coreColor;
                // Enable emission for URP Bloom
                _tracerMaterial.EnableKeyword("_EMISSION");
                _tracerMaterial.SetColor("_EmissionColor", coreColor * 3.5f);
                _line.material = _tracerMaterial;
            }

            _line.startColor = coreColor;
            _line.endColor = coreColor;
            _line.startWidth = initialStartWidth;
            _line.endWidth = initialEndWidth;
        }

        /// <summary>
        /// Fires the plasma tracer between start and end positions, smoothly dissipating.
        /// </summary>
        public void Shoot(Vector3 start, Vector3 end, Color? customColor = null, float durationOverride = -1f)
        {
            if (_line == null) return;

            Color activeColor = customColor ?? coreColor;
            float duration = durationOverride > 0f ? durationOverride : decayDuration;

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
            }

            _fadeCoroutine = StartCoroutine(CoAnimateDecay(start, end, activeColor, duration));
        }

        private IEnumerator CoAnimateDecay(Vector3 start, Vector3 end, Color baseColor, float duration)
        {
            _line.enabled = true;
            _line.SetPosition(0, start);
            _line.SetPosition(1, end);

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Smooth cubic fade curve
                float alpha = 1f - (t * t);
                float widthFactor = 1f - (t * 0.75f);

                _line.startWidth = initialStartWidth * widthFactor;
                _line.endWidth = initialEndWidth * widthFactor;

                Color c = baseColor;
                c.a = alpha;
                _line.startColor = c;
                _line.endColor = new Color(c.r * 0.8f, c.g * 0.9f, c.b, alpha * 0.7f);

                yield return null;
            }

            _line.enabled = false;
            _fadeCoroutine = null;
        }

        private void OnDestroy()
        {
            if (_tracerMaterial != null)
            {
                Destroy(_tracerMaterial);
            }
        }
    }
}
