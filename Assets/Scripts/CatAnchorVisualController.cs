using UnityEngine;

namespace CatKeeper.Core
{
    public enum CatAnchorState
    {
        CarriedByPlayer,
        DroppedOnGround,
        MountedOnPedestal,
        CapturedByVoid
    }

    public sealed class CatAnchorVisualController : MonoBehaviour, IDamageable
    {
        [Header("Transform Hierarchy")]
        [SerializeField] private GameObject _worldModelRoot;    // A malha 3D visível do gato no mundo
        [SerializeField] private Transform _carriedSocket;       // Ponto de montagem nos braços/costas do player

        [Header("Ground Placement")]
        [SerializeField] private float _groundYOffset = 0.35f;   // Garante que o gato nunca afunde no piso
        [SerializeField] private LayerMask _groundLayer;

        [Header("Anchor Beacon (Feedback Visual)")]
        [SerializeField] private Light _anchorLight;            // Luz pontual ciano para visibilidade
        [SerializeField] private ParticleSystem _quantumFieldFX;// Partículas em anel quando no chão

        private CatAnchorState _currentState = CatAnchorState.CarriedByPlayer;

        private void Awake()
        {
            if (_worldModelRoot == null)
            {
                // Se não especificado, assume os filhos deste transform
                _worldModelRoot = gameObject;
            }
        }

        /// <summary>
        /// Acionado quando o jogador pressiona o botão DROP CAT
        /// </summary>
        public void DropOnGround(Vector3 dropPosition, Vector3 tossDirection)
        {
            _currentState = CatAnchorState.DroppedOnGround;

            // 1. Desvincula o pai para o gato existir solto na cena
            transform.SetParent(null, true);

            // 2. Calcula Y correto para evitar clipping no piso
            Vector3 finalPos = dropPosition;
            if (Physics.Raycast(dropPosition + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f, _groundLayer))
            {
                finalPos = hit.point + Vector3.up * _groundYOffset;
            }
            else
            {
                finalPos.y = _groundYOffset;
            }

            transform.position = finalPos;
            transform.rotation = Quaternion.LookRotation(tossDirection != Vector3.zero ? tossDirection : Vector3.forward);

            // 3. Garante que o GameObject e malha estejam 100% ativos
            gameObject.SetActive(true);
            if (_worldModelRoot != null) _worldModelRoot.SetActive(true);

            // 4. Ativa o feixe holográfico e partículas para o jogador localizar de imediato
            if (_anchorLight != null)
            {
                _anchorLight.enabled = true;
                _anchorLight.color = new Color(0f, 0.94f, 1f); // Ciano Quântico
                _anchorLight.intensity = 2.5f;
            }

            if (_quantumFieldFX != null)
            {
                _quantumFieldFX.Play();
            }
        }

        /// <summary>
        /// Acionado quando o gato é acoplado ao Pedestal
        /// </summary>
        public void MountOnPedestal(Transform pedestalMountPoint)
        {
            _currentState = CatAnchorState.MountedOnPedestal;

            transform.SetParent(pedestalMountPoint);
            transform.localPosition = Vector3.zero + Vector3.up * 0.1f;
            transform.localRotation = Quaternion.identity;

            gameObject.SetActive(true);
            if (_worldModelRoot != null) _worldModelRoot.SetActive(true);

            if (_anchorLight != null)
            {
                _anchorLight.enabled = true;
                _anchorLight.intensity = 4f; // Ilumina o pedestal com força
            }
        }

        /// <summary>
        /// Acionado quando o jogador resgata o gato do chão/pedestal
        /// </summary>
        public void PickUpByPlayer(Transform socket)
        {
            _currentState = CatAnchorState.CarriedByPlayer;

            transform.SetParent(socket);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            // Se o modelo estiver junto ao corpo do player, mantém visível ou troca
            if (_quantumFieldFX != null) _quantumFieldFX.Stop();
            if (_anchorLight != null) _anchorLight.intensity = 1f;
        }

        // ── IDamageable Implementation ──────────────────────────────────────────
        public float CurrentHealth => CatSystem.Instance != null ? CatSystem.Instance.CurrentStability : 100f;
        public float MaxHealth => 100f;
        public float HealthPercent => CurrentHealth / MaxHealth;
        public bool IsAlive => CurrentHealth > 0f;
        public bool CanBeDamaged => _currentState == CatAnchorState.DroppedOnGround || _currentState == CatAnchorState.MountedOnPedestal;

        public DamageResult TakeDamage(DamageInfo info)
        {
            float amount = info.GetFinalDamage();
            var result = new DamageResult
            {
                DamageType = info.Type,
                WasCritical = info.IsCritical,
                DamageDealt = 0f
            };

            if (!CanBeDamaged || amount <= 0f) return result;

            if (CatSystem.Instance != null)
            {
                CatSystem.Instance.TakeStabilityDamage(amount);
                result.DamageDealt = amount;
            }
            return result;
        }

        public void Kill()
        {
            if (CatSystem.Instance != null)
            {
                CatSystem.Instance.TakeStabilityDamage(9999f);
            }
        }
    }
}
