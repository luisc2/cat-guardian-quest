using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// EnemyHitFeedback — Gerencia feedbacks visuais de impacto e telegraphs de ataque.
    /// Utiliza MaterialPropertyBlock estático em cache (Zero-GC, sem clonagem de materiais).
    /// Flash branco de 40ms e emissão HDR (#FF0055 / #BD00FF) para acertos críticos.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyHitFeedback : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [Header("Flash Settings")]
        [SerializeField] private Color _flashColor = new Color(4.0f, 4.0f, 4.0f, 1.0f); // HDR White
        [SerializeField] private float _flashDuration = 0.040f; // 40ms exatos

        [Header("Critical Hit Settings")]
        [SerializeField] private Color _critFlashColor = new Color(4.0f, 0.0f, 1.33f, 1.0f); // HDR #FF0055 Neon Magenta
        [SerializeField] private float _critPunchScaleMultiplier = 1.22f;
        [SerializeField] private float _critPunchDuration = 0.16f;

        [Header("Telegraph Settings")]
        [SerializeField] private Color _telegraphColor = new Color(3.5f, 0.15f, 0.15f, 1.0f); // HDR Red

        [Header("Ground Telegraph Ring Settings")]
        [SerializeField] private bool _showGroundTelegraph = true;
        [SerializeField] private float _defaultGroundTelegraphRadius = 2.4f;
        [SerializeField] private Color _defaultGroundRingColor = new Color(1.0f, 0.12f, 0.38f, 0.85f); // Neon Magenta-Red

        [Header("Scale Punch")]
        [SerializeField] private Transform _modelTransform;
        [SerializeField] private float _punchScaleMultiplier = 1.08f;
        [SerializeField] private float _punchDuration = 0.12f;

        // ── Shared Static Cached Property Blocks (Zero-Alloc across all enemies) ──
        private static MaterialPropertyBlock s_flashBlock;
        private static MaterialPropertyBlock s_critBlock;
        private static MaterialPropertyBlock s_telegraphBlock;
        private static MaterialPropertyBlock s_defaultBlock;
        private static readonly int _emissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int _baseColorId = Shader.PropertyToID("_BaseColor");

        private static readonly WaitForSeconds s_flash40msWait = new WaitForSeconds(0.040f);
        private static readonly WaitForSeconds s_critWait = new WaitForSeconds(0.080f);

        // ── Cached Components ─────────────────────────────────────────────────
        private EnemyHealth _health;
        private readonly List<Renderer> _renderers = new List<Renderer>(4);

        private Vector3 _originalModelScale = Vector3.one;
        private Coroutine _feedbackCoroutine;
        private Coroutine _telegraphCoroutine;

        // Ground Telegraph Ring (Zero-GC procedural geometry)
        private GameObject _groundTelegraphObj;
        private LineRenderer _groundRingRenderer;
        private Transform _groundRingTransform;
        private readonly Vector3[] _circlePositions = new Vector3[36];
        private static Material _sharedRingMaterial;

        // ── Static Block Initialization ───────────────────────────────────────
        private static void EnsureStaticPropertyBlocks()
        {
            if (s_flashBlock != null) return;

            // Flash Branco de 40ms via _BaseColor e _EmissionColor HDR
            s_flashBlock = new MaterialPropertyBlock();
            s_flashBlock.SetColor(_emissionColorId, new Color(4.0f, 4.0f, 4.0f, 1.0f));
            s_flashBlock.SetColor(_baseColorId, Color.white);

            // Flash Crítico HDR #FF0055 (Shock Magenta)
            s_critBlock = new MaterialPropertyBlock();
            s_critBlock.SetColor(_emissionColorId, new Color(4.0f, 0.0f, 1.33f, 1.0f));
            s_critBlock.SetColor(_baseColorId, new Color(1.0f, 0.1f, 0.45f, 1.0f));

            // Telegraph HDR Red
            s_telegraphBlock = new MaterialPropertyBlock();
            s_telegraphBlock.SetColor(_emissionColorId, new Color(3.5f, 0.15f, 0.15f, 1.0f));
            s_telegraphBlock.SetColor(_baseColorId, new Color(1.0f, 0.2f, 0.2f, 1.0f));

            // Default block para restaurar materiais sem alocações
            s_defaultBlock = new MaterialPropertyBlock();
        }

        // ── Unity Lifecycle ───────────────────────────────────────────────────
        private void Awake()
        {
            EnsureStaticPropertyBlocks();
            TryGetComponent(out _health);

            if (_modelTransform == null)
            {
                Transform modelChild = transform.Find("Model");
                _modelTransform = modelChild != null ? modelChild : transform;
            }

            _originalModelScale = _modelTransform.localScale;

            // Armazena renderers do inimigo sem alocações contínuas
            GetComponentsInChildren(true, _renderers);

            InitializeGroundTelegraph();
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.OnHealthChanged += HandleHealthChanged;
                _health.OnDamageImpact  += HandleDamageImpact;
            }

            ResetVisuals();
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnHealthChanged -= HandleHealthChanged;
                _health.OnDamageImpact  -= HandleDamageImpact;
            }

            if (_feedbackCoroutine != null)
            {
                StopCoroutine(_feedbackCoroutine);
                _feedbackCoroutine = null;
            }

            if (_telegraphCoroutine != null)
            {
                StopCoroutine(_telegraphCoroutine);
                _telegraphCoroutine = null;
            }

            ResetVisuals();
        }

        // ── Attack Telegraph API ──────────────────────────────────────────────
        private static Material GetOrCreateRingMaterial()
        {
            if (_sharedRingMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                _sharedRingMaterial = new Material(shader)
                {
                    hideFlags = HideFlags.DontSave
                };
                if (_sharedRingMaterial.HasProperty("_Surface"))
                {
                    _sharedRingMaterial.SetFloat("_Surface", 1f);
                    _sharedRingMaterial.SetFloat("_Blend", 0f);
                }
                _sharedRingMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _sharedRingMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                _sharedRingMaterial.SetInt("_ZWrite", 0);
                _sharedRingMaterial.renderQueue = 3000;
            }
            return _sharedRingMaterial;
        }

        private void InitializeGroundTelegraph()
        {
            if (!_showGroundTelegraph) return;

            _groundTelegraphObj = new GameObject("GroundTelegraph_Indicator");
            _groundTelegraphObj.transform.SetParent(transform, false);
            _groundTelegraphObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            _groundTelegraphObj.transform.localRotation = Quaternion.identity;

            _groundRingTransform = _groundTelegraphObj.transform;

            _groundRingRenderer = _groundTelegraphObj.AddComponent<LineRenderer>();
            _groundRingRenderer.useWorldSpace = false;
            _groundRingRenderer.loop = true;
            _groundRingRenderer.positionCount = 36;
            _groundRingRenderer.startWidth = 0.16f;
            _groundRingRenderer.endWidth = 0.16f;
            _groundRingRenderer.material = GetOrCreateRingMaterial();
            _groundRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _groundRingRenderer.receiveShadows = false;

            // Pré-cálculo do anel unitário (Zero-GC no runtime)
            for (int i = 0; i < 36; i++)
            {
                float angle = i * (Mathf.PI * 2f / 36f);
                _circlePositions[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }
            _groundRingRenderer.SetPositions(_circlePositions);

            _groundTelegraphObj.SetActive(false);
        }

        public void TriggerAttackTelegraph(float duration)
        {
            TriggerAttackTelegraph(duration, _defaultGroundTelegraphRadius, _telegraphColor);
        }

        public void TriggerAttackTelegraph(float duration, float radius)
        {
            TriggerAttackTelegraph(duration, radius, _telegraphColor);
        }

        public void TriggerAttackTelegraph(float duration, Color color)
        {
            TriggerAttackTelegraph(duration, _defaultGroundTelegraphRadius, color);
        }

        public void TriggerAttackTelegraph(float duration, float radius, Color color)
        {
            if (!gameObject.activeInHierarchy) return;

            if (_telegraphCoroutine != null)
                StopCoroutine(_telegraphCoroutine);

            _telegraphCoroutine = StartCoroutine(TelegraphRoutine(duration, radius, color));
        }

        private IEnumerator TelegraphRoutine(float duration, float radius, Color color)
        {
            // Aplica bloco estático de telegraph
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null)
                    _renderers[i].SetPropertyBlock(s_telegraphBlock);
            }

            if (_groundTelegraphObj != null)
            {
                _groundTelegraphObj.SetActive(true);
                _groundRingTransform.localScale = Vector3.one * (radius * 0.25f);
            }

            float elapsed = 0f;
            Vector3 startScale = Vector3.one * (radius * 0.25f);
            Vector3 targetScale = Vector3.one * radius;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (_groundRingTransform != null)
                {
                    _groundRingTransform.localScale = Vector3.Lerp(startScale, targetScale, t);
                }

                if (_groundRingRenderer != null)
                {
                    float alphaPulse = Mathf.PingPong(elapsed * 6f, 0.4f) + 0.6f;
                    Color c = color;
                    c.a = alphaPulse;
                    _groundRingRenderer.startColor = c;
                    _groundRingRenderer.endColor = c;
                }

                yield return null;
            }

            ResetTelegraphVisuals();
            _telegraphCoroutine = null;
        }

        public void CancelTelegraph()
        {
            if (_telegraphCoroutine != null)
            {
                StopCoroutine(_telegraphCoroutine);
                _telegraphCoroutine = null;
            }
            ResetTelegraphVisuals();
            ResetVisuals();
        }

        private void ResetTelegraphVisuals()
        {
            if (_groundTelegraphObj != null)
            {
                _groundTelegraphObj.SetActive(false);
            }

            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null)
                    _renderers[i].SetPropertyBlock(s_defaultBlock);
            }
        }

        // ── Event Handlers ────────────────────────────────────────────────────
        private void HandleHealthChanged(float healthFraction)
        {
            if (healthFraction < 1.0f && gameObject.activeInHierarchy && _feedbackCoroutine == null)
            {
                _feedbackCoroutine = StartCoroutine(HitFeedbackCoroutine(false));
            }
        }

        private void HandleDamageImpact(float amount, bool isCrit)
        {
            if (gameObject.activeInHierarchy)
            {
                if (_feedbackCoroutine != null)
                    StopCoroutine(_feedbackCoroutine);

                _feedbackCoroutine = StartCoroutine(HitFeedbackCoroutine(isCrit));
            }
        }

        // ── Zero-GC Hit Juice Coroutine ────────────────────────────────────────
        private IEnumerator HitFeedbackCoroutine(bool isCrit = false)
        {
            MaterialPropertyBlock blockToApply = isCrit ? s_critBlock : s_flashBlock;
            float punchMult = isCrit ? _critPunchScaleMultiplier : _punchScaleMultiplier;
            float punchDur = isCrit ? _critPunchDuration : _punchDuration;
            float flashDur = isCrit ? 0.080f : _flashDuration;

            // 1. Aplica Flash Branco ou Crítico HDR via MaterialPropertyBlock estático (Zero-GC)
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null)
                    _renderers[i].SetPropertyBlock(blockToApply);
            }

            // 2. Punch Scale do modelo
            if (_modelTransform != null)
                _modelTransform.localScale = _originalModelScale * punchMult;

            // Espera exata de 40ms (comum) ou 80ms (crítico) pré-alocada
            yield return isCrit ? s_critWait : s_flash40msWait;

            // 3. Restaura propriedades normais do shader com bloco default
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null)
                    _renderers[i].SetPropertyBlock(s_defaultBlock);
            }

            // 4. Retorno suave da escala
            float elapsed = 0f;
            float returnTime = Mathf.Max(0.01f, punchDur - flashDur);
            Vector3 punchedScale = _originalModelScale * punchMult;

            while (elapsed < returnTime)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / returnTime;
                if (_modelTransform != null)
                    _modelTransform.localScale = Vector3.Lerp(punchedScale, _originalModelScale, t);
                yield return null;
            }

            if (_modelTransform != null)
                _modelTransform.localScale = _originalModelScale;

            _feedbackCoroutine = null;
        }

        private void ResetVisuals()
        {
            ResetTelegraphVisuals();

            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Count; i++)
                {
                    if (_renderers[i] != null)
                        _renderers[i].SetPropertyBlock(s_defaultBlock);
                }
            }

            if (_modelTransform != null)
                _modelTransform.localScale = _originalModelScale;
        }
    }
}
