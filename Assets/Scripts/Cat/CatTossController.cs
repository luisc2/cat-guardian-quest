using System;
using System.Collections;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// CatTossController — Top-Down Smart Toss & Parabolic Flight Controller.
    /// Provides directional tossing with soft-magnetism towards active pedestals,
    /// dynamic flight shockwave repelling enemies, and landing aggro shift.
    /// Fully zero-GC in flight and compatible with all map layouts.
    /// </summary>
    [DisallowMultipleComponent]
    public class CatTossController : MonoBehaviour
    {
        [Header("Parâmetros de Lançamento (Top-Down)")]
        [Tooltip("Distância padrão de projeção no chão caso não haja pedestal no cone de mira.")]
        [SerializeField] private float defaultTossDistance = 8.0f;
        [Tooltip("Duração total do voo parabólico do gato em segundos.")]
        [SerializeField] private float flightDuration = 0.65f;
        [Tooltip("Altura máxima do arco parabólico (visível sob a câmera superior).")]
        [SerializeField] private float arcPeakHeight = 2.4f;
        [Tooltip("Tempo de recarga entre arremessos do gato.")]
        [SerializeField] private float tossCooldown = 6.0f;

        [Header("Smart Magnetism (Pedestais)")]
        [Tooltip("Alcance máximo em metros para travar mira em um pedestal livre.")]
        [SerializeField] private float maxMagnetDistance = 15.0f;
        [Tooltip("Ângulo máximo do cone de visão do jogador para atração magnética.")]
        [SerializeField] private float magnetAngleThreshold = 45.0f;
        [Tooltip("Layer de obstáculos que bloqueiam a linha de visão até o pedestal.")]
        [SerializeField] private LayerMask obstacleMask;

        [Header("Onda de Choque em Voo")]
        [Tooltip("Raio da esfera de repulsão ao redor do gato durante o voo.")]
        [SerializeField] private float shockwaveRadius = 2.6f;
        [Tooltip("Força de knockback aplicada nos inimigos atingidos no caminho.")]
        [SerializeField] private float shockwaveKnockback = 10.0f;
        [Tooltip("Layer de inimigos para detecção da onda de choque.")]
        [SerializeField] private LayerMask enemyLayer;

        private readonly Collider[] _enemyBuffer = new Collider[16];
        private float _lastTossTime = -999f;
        private bool _isTossing = false;

        public static event Action<Vector3> OnCatLanded;

        public bool IsTossing => _isTossing;
        public bool CanToss => !_isTossing && (Time.time >= _lastTossTime + tossCooldown);
        public float TossCooldownProgress => Mathf.Clamp01((Time.time - _lastTossTime) / tossCooldown);

        public bool TryTossCat(Transform playerTransform, CatSystem catSystem)
        {
            if (!CanToss || catSystem == null || catSystem.State != CatSystem.CatState.Held)
                return false;

            _lastTossTime = Time.time;
            Vector3 targetPosition = CalculateTopDownTarget(playerTransform, catSystem);

            StartCoroutine(TopDownTossRoutine(playerTransform.position, targetPosition, catSystem));
            return true;
        }

        private Vector3 CalculateTopDownTarget(Transform playerTransform, CatSystem catSystem)
        {
            Vector3 origin = playerTransform.position;

            // Direção plana do personagem no chão (Top-Down XZ)
            Vector3 flatForward = new Vector3(playerTransform.forward.x, 0f, playerTransform.forward.z).normalized;
            if (flatForward.sqrMagnitude < 0.001f) flatForward = Vector3.forward;

            // 1. Busca pedestais em cena para magnetismo inteligente
            var pedestals = FindObjectsByType<PedestalAnchor>(FindObjectsSortMode.None);
            PedestalAnchor bestCandidate = null;
            float closestDist = maxMagnetDistance;

            if (pedestals != null && pedestals.Length > 0)
            {
                foreach (var pedestal in pedestals)
                {
                    if (pedestal == null || pedestal.IsOccupied) continue;

                    Vector3 toPedestalFlat = pedestal.transform.position - origin;
                    toPedestalFlat.y = 0f;
                    float dist = toPedestalFlat.magnitude;

                    if (dist <= maxMagnetDistance)
                    {
                        float angle = Vector3.Angle(flatForward, toPedestalFlat.normalized);
                        if (angle <= magnetAngleThreshold && dist < closestDist)
                        {
                            // Checagem de desobstrução de linha de visão
                            Vector3 rayOrigin = origin + Vector3.up * 0.5f;
                            Vector3 rayDir = (pedestal.transform.position - rayOrigin).normalized;
                            if (obstacleMask == 0 || !Physics.Raycast(rayOrigin, rayDir, dist, obstacleMask))
                            {
                                closestDist = dist;
                                bestCandidate = pedestal;
                            }
                        }
                    }
                }
            }
            else if (catSystem != null && catSystem.PedestalAnchor != null)
            {
                // Fallback para âncora principal de pedestal
                Vector3 toPedestalFlat = catSystem.PedestalAnchor.position - origin;
                toPedestalFlat.y = 0f;
                float dist = toPedestalFlat.magnitude;
                if (dist <= maxMagnetDistance)
                {
                    float angle = Vector3.Angle(flatForward, toPedestalFlat.normalized);
                    if (angle <= magnetAngleThreshold)
                    {
                        return catSystem.PedestalAnchor.position;
                    }
                }
            }

            if (bestCandidate != null)
            {
                return bestCandidate.CatSnapPoint != null ? bestCandidate.CatSnapPoint.position : bestCandidate.transform.position;
            }

            // 2. Sem pedestal no cone: projeta ponto livre à frente no solo
            Vector3 targetPoint = origin + flatForward * defaultTossDistance;
            if (Physics.Raycast(targetPoint + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore))
            {
                targetPoint = hit.point + Vector3.up * 0.1f;
            }

            return targetPoint;
        }

        private IEnumerator TopDownTossRoutine(Vector3 startPos, Vector3 targetPos, CatSystem catSystem)
        {
            _isTossing = true;
            catSystem.OnTossStarted(startPos);

            Transform catTransform = catSystem.GetWorldCatTransform();
            Vector3 launchStart = startPos + Vector3.up * 0.8f;

            float elapsed = 0f;
            float shockwaveInterval = 0.08f;
            float nextShockwave = 0f;

            while (elapsed < flightDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flightDuration);

                // Movimento linear no plano horizontal XZ
                Vector3 currentPos = Vector3.Lerp(launchStart, targetPos, t);

                // Elevação vertical da parábola visível no Top-Down (onda senoidal perfeita de 0 a PI)
                float arcY = Mathf.Sin(t * Mathf.PI) * arcPeakHeight;
                currentPos.y = Mathf.Lerp(launchStart.y, targetPos.y, t) + arcY;

                if (catTransform != null)
                {
                    catTransform.position = currentPos;
                }

                // Varredura Zero-GC de repulsão de inimigos
                if (elapsed >= nextShockwave)
                {
                    nextShockwave = elapsed + shockwaveInterval;
                    ApplyShockwave(currentPos);
                }

                yield return null;
            }

            if (catTransform != null)
            {
                catTransform.position = targetPos;
            }
            _isTossing = false;

            catSystem.OnTossCompleted(targetPos);
            OnCatLanded?.Invoke(targetPos);
            GameEvents.RaiseCatLanded(targetPos);

            if (QuantumSurgeManager.HasFelineSingularity)
            {
                StartCoroutine(SingularityVortexRoutine(targetPos, 2.5f, 7.5f));
            }
        }

        private IEnumerator SingularityVortexRoutine(Vector3 center, float duration, float radius)
        {
            float elapsed = 0f;
            int mask = enemyLayer != 0 ? enemyLayer.value : ~0;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                int count = Physics.OverlapSphereNonAlloc(center, radius, _enemyBuffer, mask);
                for (int i = 0; i < count; i++)
                {
                    Collider col = _enemyBuffer[i];
                    if (col == null || col.CompareTag("Player") || col.CompareTag("Cat")) continue;
                    var enemyAI = col.GetComponentInParent<EnemyAI>();
                    if (enemyAI != null)
                    {
                        Vector3 pullDir = center - enemyAI.transform.position;
                        pullDir.y = 0f;
                        enemyAI.ApplyKnockback(pullDir.normalized, 8f);
                    }
                }
                yield return new WaitForSeconds(0.12f);
            }
        }

        private void ApplyShockwave(Vector3 center)
        {
            int mask = enemyLayer != 0 ? enemyLayer.value : ~0;
            int hitCount = Physics.OverlapSphereNonAlloc(center, shockwaveRadius, _enemyBuffer, mask);

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _enemyBuffer[i];
                if (col == null) continue;
                if (col.CompareTag("Player") || col.CompareTag("Cat")) continue;

                Vector3 pushDirection = col.transform.position - center;
                pushDirection.y = 0.15f;
                pushDirection.Normalize();
                if (pushDirection.sqrMagnitude < 0.01f) pushDirection = Vector3.forward;

                if (col.TryGetComponent<Rigidbody>(out var rb) && !rb.isKinematic)
                {
                    rb.AddForce(pushDirection * shockwaveKnockback, ForceMode.Impulse);
                }

                var enemyAI = col.GetComponentInParent<EnemyAI>();
                if (enemyAI != null)
                {
                    enemyAI.ApplyStun(0.35f);
                    enemyAI.ApplyKnockback(pushDirection, shockwaveKnockback);
                }
            }

            Array.Clear(_enemyBuffer, 0, hitCount);
        }
    }
}
