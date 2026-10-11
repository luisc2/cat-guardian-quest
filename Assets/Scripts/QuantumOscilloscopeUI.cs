using UnityEngine;
using UnityEngine.UI;

namespace CatKeeper
{
    /// <summary>
    /// QuantumOscilloscopeUI — Procedural holographic stability waveform.
    /// Inherits from MaskableGraphic to render a real-time glowing sine/glitch wave
    /// directly on the Canvas with zero allocations and high performance.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class QuantumOscilloscopeUI : MaskableGraphic
    {
        [Header("Wave Settings")]
        [SerializeField] private int pointsCount = 48;
        [SerializeField] private float lineWidth = 2.5f;
        [SerializeField] private float baseFrequency = 3.0f;
        [SerializeField] private float baseSpeed = 4.5f;
        [SerializeField] private float maxAmplitude = 14f;

        [Header("Colors")]
        [SerializeField] private Color stableColor = new Color(0f, 1f, 0.85f, 0.95f);      // Neon Cyan
        [SerializeField] private Color warningColor = new Color(1f, 0.75f, 0.1f, 0.95f);    // Amber
        [SerializeField] private Color criticalColor = new Color(1f, 0.05f, 0.35f, 1f);     // Glitch Crimson
        [SerializeField] private Color baselineColor = new Color(0.1f, 0.25f, 0.35f, 0.35f);

        private float _targetStability = 100f;
        private float _currentStability = 100f;
        private float _maxStability = 100f;
        private float _phase = 0f;
        private CatSystem _catSystem;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindFirstObjectByType<CatSystem>();
            if (_catSystem != null)
            {
                _catSystem.OnStabilityChanged += HandleStabilityChanged;
                _targetStability = _catSystem.CurrentStability;
                _maxStability = _catSystem.MaxStability;
            }
            else
            {
                _targetStability = 100f;
                _maxStability = 100f;
            }
            _currentStability = _targetStability;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_catSystem != null)
            {
                _catSystem.OnStabilityChanged -= HandleStabilityChanged;
            }
        }

        private void HandleStabilityChanged(float val)
        {
            _targetStability = val;
        }

        private void Update()
        {
            if (_catSystem == null)
            {
                _catSystem = CatSystem.Instance;
                if (_catSystem != null)
                {
                    _catSystem.OnStabilityChanged += HandleStabilityChanged;
                    _targetStability = _catSystem.CurrentStability;
                    _maxStability = _catSystem.MaxStability;
                }
            }

            _currentStability = Mathf.MoveTowards(_currentStability, _targetStability, Time.deltaTime * 60f);

            float stabilityFraction = _maxStability > 0 ? Mathf.Clamp01(_currentStability / _maxStability) : 1f;
            float instability = 1f - stabilityFraction;

            // Speed increases when unstable
            float currentSpeed = baseSpeed * (1f + instability * 2.2f);
            _phase += Time.deltaTime * currentSpeed;

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            Rect r = rectTransform.rect;
            float width = r.width;
            float height = r.height;
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;

            if (pointsCount < 4 || width <= 1f) return;

            float stabilityFraction = _maxStability > 0 ? Mathf.Clamp01(_currentStability / _maxStability) : 1f;
            float instability = 1f - stabilityFraction;

            // Color gradient according to quantum state
            Color waveColor;
            if (stabilityFraction > 0.65f)
            {
                waveColor = Color.Lerp(warningColor, stableColor, (stabilityFraction - 0.65f) / 0.35f);
            }
            else
            {
                waveColor = Color.Lerp(criticalColor, warningColor, stabilityFraction / 0.65f);
            }

            // Draw center baseline (subtle grid line)
            DrawSegment(vh, new Vector2(-halfW, 0), new Vector2(halfW, 0), 1.0f, baselineColor);

            // Compute wave points
            float step = width / (pointsCount - 1);
            float currentAmp = maxAmplitude * Mathf.Lerp(0.6f, 1.25f, instability);

            Vector2 prevPoint = Vector2.zero;

            for (int i = 0; i < pointsCount; i++)
            {
                float x = -halfW + i * step;
                float normX = (float)i / (pointsCount - 1);

                // Harmonics
                float primary = Mathf.Sin(normX * baseFrequency * Mathf.PI * 2f + _phase);
                float secondary = Mathf.Sin(normX * baseFrequency * 3.7f * Mathf.PI + _phase * 1.8f) * 0.35f;

                // Glitch spikes if unstable
                float glitch = 0f;
                if (instability > 0.3f)
                {
                    float noise = Mathf.PerlinNoise(normX * 10f, _phase * 2f) - 0.5f;
                    glitch = noise * instability * 1.8f;
                }

                // Envelope attenuation near edges to taper nicely
                float envelope = Mathf.Sin(normX * Mathf.PI);

                float y = (primary + secondary * instability + glitch) * currentAmp * envelope;
                Vector2 currentPoint = new Vector2(x, y);

                if (i > 0)
                {
                    DrawSegment(vh, prevPoint, currentPoint, lineWidth, waveColor);
                }

                prevPoint = currentPoint;
            }
        }

        private void DrawSegment(VertexHelper vh, Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 dir = (end - start);
            if (dir.sqrMagnitude < 0.0001f) return;
            Vector2 normal = new Vector2(-dir.y, dir.x).normalized * (width * 0.5f);

            int baseIdx = vh.currentVertCount;

            vh.AddVert(new Vector3(start.x - normal.x, start.y - normal.y, 0f), color, Vector2.zero);
            vh.AddVert(new Vector3(start.x + normal.x, start.y + normal.y, 0f), color, Vector2.zero);
            vh.AddVert(new Vector3(end.x + normal.x, end.y + normal.y, 0f), color, Vector2.zero);
            vh.AddVert(new Vector3(end.x - normal.x, end.y - normal.y, 0f), color, Vector2.zero);

            vh.AddTriangle(baseIdx + 0, baseIdx + 1, baseIdx + 2);
            vh.AddTriangle(baseIdx + 2, baseIdx + 3, baseIdx + 0);
        }
    }
}
