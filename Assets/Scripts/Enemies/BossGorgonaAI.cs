using UnityEngine;
using UnityEngine.AI;
using System.Collections;

namespace CatKeeper
{
    public class BossGorgonaAI : MonoBehaviour, IDamageable
    {
        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthPercent => currentHealth / maxHealth;
        public bool IsAlive => CurrentState != BossState.Dead && currentHealth > 0f;
        public bool CanBeDamaged => CurrentState != BossState.Dead;
        public enum BossState { Pursuing, Telegraphing, Shockwave, Vulnerable, Dead }

        [Header("Stats")]
        [SerializeField] private float maxHealth = 600f;
        [SerializeField] private float currentHealth;
        [SerializeField] private float moveSpeed = 1.1f;

        [Header("Combat Timers")]
        [SerializeField] private float attackInterval = 8f;
        [SerializeField] private float telegraphDuration = 1.5f;
        [SerializeField] private float vulnerableDuration = 3f;

        [Header("References")]
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Transform telegraphDecal; // Anel vermelho no chão
        [SerializeField] private BossLootDropper lootDropper;

        public BossState CurrentState { get; private set; } = BossState.Pursuing;

        private Transform target;
        private float attackTimer;
        private Collider[] hitColliders = new Collider[16];

        private void Awake()
        {
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            if (lootDropper == null) lootDropper = GetComponent<BossLootDropper>();
            currentHealth = maxHealth;
        }

        private void Start()
        {
            if (agent != null) agent.speed = moveSpeed;

            // Foca primariamente no Gato, fallback para o Player
            if (CatSystem.Instance != null) target = CatSystem.Instance.transform;
            else
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null) target = player.transform;
            }

            if (telegraphDecal != null) telegraphDecal.gameObject.SetActive(false);
            attackTimer = attackInterval;
        }

        [Header("Navigation")]
        [SerializeField] private float destinationUpdateInterval = 0.18f; // throttle SetDestination
        private float _nextDestinationTime;

        private void Update()
        {
            if (CurrentState == BossState.Dead) return;

            if (CurrentState == BossState.Pursuing)
            {
                // Throttle SetDestination — NavMesh recalculation é síncrona e pesada
                if (target != null && agent != null && agent.isOnNavMesh
                    && Time.time >= _nextDestinationTime)
                {
                    agent.SetDestination(target.position);
                    _nextDestinationTime = Time.time + destinationUpdateInterval;
                }

                attackTimer -= Time.deltaTime;
                if (attackTimer <= 0f)
                {
                    StartCoroutine(AttackCycleRoutine());
                }
            }
        }

        private IEnumerator AttackCycleRoutine()
        {
            // 1. INICIA TELEGRAFIA (Congela movimento)
            CurrentState = BossState.Telegraphing;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;

            if (telegraphDecal != null)
            {
                telegraphDecal.gameObject.SetActive(true);
                telegraphDecal.localScale = Vector3.zero;
            }

            float elapsed = 0f;
            while (elapsed < telegraphDuration)
            {
                elapsed += Time.deltaTime;
                if (telegraphDecal != null)
                {
                    float scale = Mathf.Lerp(0f, 10f, elapsed / telegraphDuration);
                    telegraphDecal.localScale = new Vector3(scale, 0.1f, scale);
                }
                yield return null;
            }

            // 2. DISPARA ONDA DE CHOQUE QUÂNTICA
            CurrentState = BossState.Shockwave;
            if (telegraphDecal != null) telegraphDecal.gameObject.SetActive(false);

            TriggerShockwave(6f, 18f);

            // 3. ENTRA EM VULNERABILIDADE
            CurrentState = BossState.Vulnerable;
            yield return new WaitForSeconds(vulnerableDuration);

            // Retoma perseguição
            CurrentState = BossState.Pursuing;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
            attackTimer = attackInterval;
        }

        private void TriggerShockwave(float radius, float knockbackForce)
        {
            int hits = Physics.OverlapSphereNonAlloc(transform.position, radius, hitColliders);
            for (int i = 0; i < hits; i++)
            {
                var hit = hitColliders[i];
                if (hit.CompareTag("Player"))
                {
                    var cc = hit.GetComponent<CharacterController>();
                    if (cc != null)
                    {
                        Vector3 pushDir = (hit.transform.position - transform.position).normalized;
                        pushDir.y = 0;
                        // Aplica empurrão (TODO: implement push mechanism on PlayerController)
                    }
                }
            }

            // Efeito de tremor na câmera
            var camFeedback = Camera.main?.GetComponent<CameraFeedbackController>();
            if (camFeedback != null)
            {
                camFeedback.Shake(0.6f, 0.4f);
            }
        }

        public DamageResult TakeDamage(DamageInfo info)
        {
            float amount = info.GetFinalDamage();
            var result = new DamageResult { DamageType = info.Type, WasCritical = info.IsCritical };
            if (CurrentState == BossState.Dead) return result;

            // Se estiver vulnerável, sofre dano crítico aumentado
            float multiplier = (CurrentState == BossState.Vulnerable) ? 1.5f : 1.0f;
            currentHealth -= amount * multiplier;

            if (currentHealth <= 0f)
            {
                result.WasKilled = true;
                Die();
            }
            return result;
        }

        public void Kill()
        {
            Die();
        }

        private void Die()
        {
            CurrentState = BossState.Dead;
            StopAllCoroutines();

            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;

            // 💥 ATIVA A PIÑATA QUÂNTICA
            if (lootDropper != null)
            {
                lootDropper.DropBossLoot(transform.position);
            }

            // Notifica o WaveManager
            WaveManager waveMgr = WaveManager.Instance ?? Object.FindFirstObjectByType<WaveManager>();
            if (waveMgr != null)
            {
                // TODO: waveMgr.OnBossKilled()
            }

            Destroy(gameObject, 0.5f);
        }
    }
}
