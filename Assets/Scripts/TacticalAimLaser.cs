using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// TacticalAimLaser — Professional sci-fi aiming laser & trajectory sight.
    /// Casts an HDR glowing laser sight from the player's weapon towards the aim direction,
    /// stopping on obstacles and indicating target acquisition (zero-GC).
    /// </summary>
    [DisallowMultipleComponent]
    public class TacticalAimLaser : MonoBehaviour
    {
        [Header("Aim Line Settings")]
        [SerializeField] private Transform firePoint;
        [SerializeField] private float maxDistance = 7.5f;
        [SerializeField] private float lineWidth = 0.022f;
        [SerializeField] private LayerMask hitMask = ~0; // hits everything except player trigger

        [Header("Visual Colors (Cyberpunk)")]
        [SerializeField] private Color normalColor = new Color(0f, 0.95f, 1f, 0.65f);      // Cyan Neon
        [SerializeField] private Color synergyColor = new Color(1f, 0.65f, 0.15f, 0.75f);   // Amber Synergy (Cat Held)
        [SerializeField] private Color targetLockedColor = new Color(1f, 0.2f, 0.3f, 0.85f); // Crimson Lock

        [Header("Dynamic Fading")]
        [SerializeField] private float idleFadeTime = 0.8f;
        [SerializeField] private float fadeSpeed = 8f;

        private LineRenderer _line;
        private Material _laserMaterial;
        private PlayerController _playerController;
        private CatSystem _catSystem;
        private float _lastAimTime;
        private float _currentAlpha = 1f;
        private readonly RaycastHit[] _hitResults = new RaycastHit[1];

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            maxDistance = 7.5f;
            lineWidth = 0.022f;

            _playerController = GetComponent<PlayerController>();
            if (_playerController == null) _playerController = GetComponentInParent<PlayerController>();

            if (firePoint == null)
            {
                Transform foundFp = transform.Find("FirePoint") ?? transform.Find("WeaponPivot/FirePoint");
                if (foundFp != null) firePoint = foundFp;
            }

            SetupLineRenderer();
        }

        private void OnEnable()
        {
            _catSystem = CatSystem.Instance != null ? CatSystem.Instance : FindFirstObjectByType<CatSystem>();
            _lastAimTime = Time.time;
        }

        private void SetupLineRenderer()
        {
            _line = GetComponent<LineRenderer>();
            if (_line == null)
            {
                _line = gameObject.AddComponent<LineRenderer>();
            }

            _line.positionCount = 2;
            _line.useWorldSpace = true;
            _line.alignment = LineAlignment.View;
            _line.textureMode = LineTextureMode.Stretch;
            _line.startWidth = lineWidth;
            _line.endWidth = 0.008f;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            if (shader != null)
            {
                _laserMaterial = new Material(shader);
                _laserMaterial.EnableKeyword("_EMISSION");
                _line.material = _laserMaterial;
            }

            // Exclude Player layer from laser collision
            hitMask &= ~(1 << gameObject.layer);
        }

        private void LateUpdate()
        {
            if (_line == null) return;

            Vector3 startPos = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1.0f + transform.forward * 0.5f;
            Vector3 forwardDir = transform.forward;
            forwardDir.y = 0f;
            if (forwardDir.sqrMagnitude < 0.001f) forwardDir = Vector3.forward;
            forwardDir.Normalize();

            // Check if player is aiming or moving
            if (_playerController != null)
            {
                if (_playerController.lookDelta.sqrMagnitude > 0.01f || _playerController.moveInput.sqrMagnitude > 0.01f)
                {
                    _lastAimTime = Time.time;
                }
            }

            if (Input.GetMouseButton(0) || Input.GetMouseButton(1))
            {
                _lastAimTime = Time.time;
            }

            // Calculate fade alpha
            float targetAlpha = (Time.time - _lastAimTime < idleFadeTime) ? 1f : 0.25f;
            _currentAlpha = Mathf.Lerp(_currentAlpha, targetAlpha, Time.deltaTime * fadeSpeed);

            // Raycast ahead for obstacles or enemies
            float beamDistance = maxDistance;
            bool hitEnemy = false;

            int hits = Physics.RaycastNonAlloc(startPos, forwardDir, _hitResults, maxDistance, hitMask, QueryTriggerInteraction.Ignore);
            if (hits > 0)
            {
                beamDistance = _hitResults[0].distance;
                if (_hitResults[0].collider.GetComponentInParent<IDamageable>() != null)
                {
                    hitEnemy = true;
                }
            }

            Vector3 endPos = startPos + forwardDir * beamDistance;

            _line.SetPosition(0, startPos);
            _line.SetPosition(1, endPos);

            // Determine laser color
            Color activeColor = normalColor;
            if (_catSystem != null && _catSystem.State == CatSystem.CatState.Held)
            {
                activeColor = synergyColor;
            }
            else if (hitEnemy)
            {
                activeColor = targetLockedColor;
            }

            activeColor.a *= _currentAlpha;

            _line.startColor = activeColor;
            _line.endColor = new Color(activeColor.r, activeColor.g, activeColor.b, activeColor.a * 0.4f);

            if (_laserMaterial != null)
            {
                _laserMaterial.SetColor(BaseColorId, activeColor);
                _laserMaterial.SetColor(EmissionColorId, activeColor * 2.5f);
            }
        }

        private void OnDestroy()
        {
            if (_laserMaterial != null)
            {
                Destroy(_laserMaterial);
            }
        }
    }
}
