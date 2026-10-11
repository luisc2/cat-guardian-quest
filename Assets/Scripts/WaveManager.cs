// ═══════════════════════════════════════════════════════════════════════════
// WaveManager.cs  — Deterministic Spawn & Active Scavenge Phase Edition
// Attach : Dedicated "WaveManager" GameObject.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using VContainer;
using CatKeeper.Core;
using Random = UnityEngine.Random;

namespace CatKeeper
{
    public enum WaveEventType
    {
        Standard,
        StealthSwarm,      // Enxame Veloz (Blitz de lobos e drones, spawn acelerado)
        EntropicStorm,     // Tempestade Entrópica (Fragmentos rendem 2x bônus)
        QuantumSurge,      // Sobrecarga Quântica (Fúria do jogador recarrega 2x mais rápido)
        BossEncounter      // Singularity Colossus / Chefe de Setor
    }

    [DisallowMultipleComponent]
    public class WaveManager : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────────
        [Header("Spawn")]
        [SerializeField] private string[]    enemyPoolKeys;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private float       spawnInterval = 0.6f;

        [Header("Data-Driven Difficulty Curve")]
        [Tooltip("Optional ScriptableObject driving procedural infinite wave budget and scaling.")]
        [SerializeField] private InfiniteDifficultyCurveSO difficultyCurve;

        [Header("NavMesh Safety")]
        [Tooltip("Search radius around each spawn point to find a valid NavMesh position. " +
                 "Increase if spawn points are near geometry edges.")]
        [SerializeField] private float navMeshSampleRadius = 5f;

        [Header("Wave Scaling")]
        [SerializeField] private int   baseEnemiesPerWave     = 5;
        [SerializeField] private int   enemiesAddedPerWave    = 2;
        [SerializeField] private int   maxEnemiesPerWave      = 30;
        [SerializeField] public  float healthMultiplierPerWave = 0.25f;

        [Header("Sector Objective")]
        [SerializeField] private bool endlessMode = true;
        [SerializeField] private int maxWaves = 5;

        [Header("Inter-Wave / Scavenge Phase")]
        [SerializeField] private int interWaveCountdown = 10;
        [Tooltip("Multiplier applied to Data Fragments collected during the inter-wave scavenge phase.")]
        [SerializeField] private float scavengeBonusMultiplier = 2.0f;

        [Header("Physical Loot Drops")]
        [SerializeField] private GameObject dataFragmentPrefab;
        [SerializeField] private string     dataFragmentPoolKey = "DataFragment";

        [Header("Boss Encounter")]
        [SerializeField] private GameObject bossPrefab;

        // ── Static Events ─────────────────────────────────────────────────────
        public static event Action<int> OnWaveCompleted;
        public static event Action<int> OnWaveStarted;
        public static event Action<int> OnCountdownTick;
        public static event Action<int> OnDataFragmentsChanged;
        public static event Action<int> OnEnemiesAliveChanged;
        public static event Action      OnVictoryAchieved;
        public static event Action<WaveEventType> OnWaveEventTriggered;

        // Scavenge Phase Events
        public static event Action<float> OnScavengePhaseStarted; // (durationSeconds)
        public static event Action        OnScavengePhaseEnded;

        // ── Public State ──────────────────────────────────────────────────────
        public static WaveManager Instance { get; private set; }
        public int  CurrentWave      { get; private set; }
        public int  DataFragments    { get; private set; }
        public int  EnemiesAlive     { get; private set; }
        public bool IsInterWavePhase { get; private set; }
        public bool EndlessMode      => endlessMode;
        public Transform[] SpawnPoints => spawnPoints;
        public WaveEventType CurrentWaveEvent { get; private set; } = WaveEventType.Standard;

        // Scavenge State
        public static bool  IsScavengePhaseActive { get; private set; }
        public static float ScavengeMultiplier    { get; private set; } = 2.0f;

        private IMapAnchors _mapAnchors;

        [VContainer.Inject]
        public void Construct(IMapAnchors mapAnchors = null) => _mapAnchors = mapAnchors;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        // ── Unity ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ScavengeMultiplier = scavengeBonusMultiplier;
            IsScavengePhaseActive = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            IsScavengePhaseActive = false;
        }

        private void OnEnable()
        {
            EnemyHealth.OnEnemyDied      += HandleEnemyDied;
            CatSystem.OnRealityCollapsed += HandleRealityCollapsed;
        }

        private void OnDisable()
        {
            EnemyHealth.OnEnemyDied      -= HandleEnemyDied;
            CatSystem.OnRealityCollapsed -= HandleRealityCollapsed;
            IsScavengePhaseActive = false;
        }

        private void Start()
        {
            Validate();
            // Starts wave 1 after 3.5 seconds giving the player time to reach the pedestal
            Invoke(nameof(BeginWaves), 1.2f);
        }

        // ── Public API ────────────────────────────────────────────────────────
        public void BeginWaves()
        {
            if (CurrentWave == 0 && !IsInterWavePhase)
            {
                Debug.Log("[WaveManager] Wave system started.");
                StartWave();
            }
        }

        public void StopWaves()
        {
            StopAllCoroutines();
            IsInterWavePhase = false;
            IsScavengePhaseActive = false;
            Debug.Log("[WaveManager] Waves stopped.");
        }

        // ── Wave Lifecycle ────────────────────────────────────────────────────
        private void StartWave()
        {
            Time.timeScale = 1f;
            if (QuantumSurgeController.Instance != null && QuantumSurgeController.Instance.IsSurgeOpen)
            {
                QuantumSurgeController.Instance.CloseSurge();
            }

            CurrentWave++;
            IsInterWavePhase = false;
            IsScavengePhaseActive = false;

            if (CurrentWave % 5 == 0)
            {
                CurrentWaveEvent = WaveEventType.BossEncounter;
                GameStateMachine.Instance?.ChangeState(GameStateMachine.GameStateType.BossEvent);
            }
            else
            {
                int mod = CurrentWave % 4;
                switch (mod)
                {
                    case 2: CurrentWaveEvent = WaveEventType.StealthSwarm; break;
                    case 3: CurrentWaveEvent = WaveEventType.EntropicStorm; break;
                    case 0: CurrentWaveEvent = WaveEventType.QuantumSurge; break;
                    default: CurrentWaveEvent = WaveEventType.Standard; break;
                }
                GameStateMachine.Instance?.ChangeState(GameStateMachine.GameStateType.SpawningWave);
            }

            List<string> waveQueue = BuildWaveQueue(CurrentWave);
            int count = waveQueue.Count;

            // Seed EnemiesAlive BEFORE the coroutine spawns anything (include Boss on every 5th wave).
            EnemiesAlive = (CurrentWave % 5 == 0) ? count + 1 : count;

            OnWaveStarted?.Invoke(CurrentWave);
            OnWaveEventTriggered?.Invoke(CurrentWaveEvent);
            OnEnemiesAliveChanged?.Invoke(EnemiesAlive);
            GameEvents.RaiseWaveAdvanced(CurrentWave);
            GameEvents.RaiseEnemiesRemainingChanged(EnemiesAlive);

            Debug.Log($"[WaveManager] Wave {CurrentWave} | Event: {CurrentWaveEvent} | enemies: {EnemiesAlive} | HP ×{CurrentMultiplier():F2}");

            StartCoroutine(SpawnWaveCoroutine(waveQueue));
        }

        private List<string> BuildWaveQueue(int wave)
        {
            string keyVoid     = (enemyPoolKeys != null && enemyPoolKeys.Length > 0) ? enemyPoolKeys[0] : "Enemy_void";
            string keyWolf     = (enemyPoolKeys != null && enemyPoolKeys.Length > 1) ? enemyPoolKeys[1] : keyVoid;
            string keyTitan    = (enemyPoolKeys != null && enemyPoolKeys.Length > 2) ? enemyPoolKeys[2] : keyWolf;
            string keyTentacle = (enemyPoolKeys != null && enemyPoolKeys.Length > 3) ? enemyPoolKeys[3] : keyTitan;
            string keyDrone    = (enemyPoolKeys != null && enemyPoolKeys.Length > 4) ? enemyPoolKeys[4] : keyVoid;

            if (difficultyCurve != null)
            {
                return difficultyCurve.GenerateWaveQueue(wave, keyVoid, keyWolf, keyTitan, keyTentacle, keyDrone);
            }

            var queue = new List<string>(32);

            if (wave % 5 == 0)
            {
                // Boss encounter wave: Escort squad flanking the Colossus Boss
                int cycle = wave / 5;
                int escortWolves    = Mathf.Min(3 + cycle, 8);
                int escortDrones    = Mathf.Min(3 + cycle, 8);
                int escortTitans    = Mathf.Min(2 + cycle, 6);
                int escortTentacles = Mathf.Min(2 + cycle, 6);
                int escortVoids     = Mathf.Min(4 + cycle * 2, 10);

                for (int i = 0; i < escortTitans; i++)    queue.Add(keyTitan);
                for (int i = 0; i < escortTentacles; i++) queue.Add(keyTentacle);
                for (int i = 0; i < escortWolves; i++)    queue.Add(keyWolf);
                for (int i = 0; i < escortDrones; i++)    queue.Add(keyDrone);
                for (int i = 0; i < escortVoids; i++)     queue.Add(keyVoid);
                return queue;
            }

            switch (wave)
            {
                case 1:
                    // 8 enemies: 6 Voidlings + 2 Wolves (Fast flankers introduced right away)
                    for (int i = 0; i < 3; i++) queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    for (int i = 0; i < 3; i++) queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    break;

                case 2:
                    // 12 enemies: 6 Voidlings + 4 Wolves + 2 Kamikaze Drones
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyVoid);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyVoid);
                    break;

                case 3:
                    // 17 enemies: 6 Voidlings + 4 Wolves + 4 Drones + 3 Heavy Titans
                    queue.Add(keyTitan);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyTitan);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyVoid);
                    queue.Add(keyDrone);
                    queue.Add(keyTitan);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    break;

                case 4:
                    // 22 enemies: 6 Voidlings + 5 Wolves + 4 Drones + 3 Titans + 4 Tentacle Horrors
                    queue.Add(keyTitan);
                    queue.Add(keyTentacle);
                    queue.Add(keyWolf);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyTentacle);
                    queue.Add(keyTitan);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyTentacle);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    queue.Add(keyTitan);
                    queue.Add(keyTentacle);
                    queue.Add(keyWolf);
                    queue.Add(keyDrone);
                    queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    queue.Add(keyVoid);
                    queue.Add(keyVoid);
                    break;

                default:
                    // Endless scaling with balanced ratio of all 5 archetypes
                    int total = Mathf.Min(baseEnemiesPerWave + (wave - 1) * enemiesAddedPerWave, maxEnemiesPerWave);
                    int titans    = Mathf.Min(2 + (wave - 5) / 2, 6);
                    int tentacles = Mathf.Min(2 + (wave - 4) / 2, 6);
                    int drones    = Mathf.Min(3 + (wave - 3) / 2, 8);
                    int wolves    = Mathf.Min(4 + (wave - 4), 10);
                    int voids     = Mathf.Max(0, total - titans - tentacles - drones - wolves);

                    for (int i = 0; i < titans; i++)    queue.Add(keyTitan);
                    for (int i = 0; i < tentacles; i++) queue.Add(keyTentacle);
                    for (int i = 0; i < drones; i++)    queue.Add(keyDrone);
                    for (int i = 0; i < wolves; i++)    queue.Add(keyWolf);
                    for (int i = 0; i < voids; i++)     queue.Add(keyVoid);

                    // Shuffle queue so types are distributed evenly across squads
                    for (int i = queue.Count - 1; i > 0; i--)
                    {
                        int r = Random.Range(0, i + 1);
                        string tmp = queue[i];
                        queue[i] = queue[r];
                        queue[r] = tmp;
                    }
                    break;
            }

            return queue;
        }

        private IEnumerator SpawnWaveCoroutine(List<string> waveQueue)
        {
            // Emergence of the Singularity Colossus Boss on every 5th wave (Wave 5, 10, 15, 20...)
            if (CurrentWave % 5 == 0)
            {
                int cycle = Mathf.Max(1, CurrentWave / 5);
                SpawnBossColossus(cycle);
                yield return YieldCache.WaitForSeconds(1.8f);
            }

            int squadSize = CurrentWave >= 3 ? 3 : 2;
            float intervalMultiplier = (CurrentWaveEvent == WaveEventType.StealthSwarm) ? 0.65f : 1f;
            float cadenceTime = Mathf.Max(0.12f, spawnInterval * 0.45f * intervalMultiplier);
            var squadCadence = YieldCache.WaitForSeconds(cadenceTime);
            var interSquadPause = YieldCache.WaitForSeconds(Mathf.Max(0.5f, spawnInterval * 2.2f * intervalMultiplier));

            int currentInSquad = 0;

            for (int i = 0; i < waveQueue.Count; i++)
            {
                SpawnOne(waveQueue[i]);
                currentInSquad++;

                if (currentInSquad >= squadSize && i < waveQueue.Count - 1)
                {
                    currentInSquad = 0;
                    yield return interSquadPause;
                }
                else
                {
                    yield return squadCadence;
                }
            }
        }

        private void SpawnBossColossus(int cycle)
        {
            Vector3 spawnPos;
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                spawnPos = ResolveSafeSpawnPosition(spawnPoints[Random.Range(0, spawnPoints.Length)].position);
            }
            else if (_mapAnchors?.MapSpawnPoints != null && _mapAnchors.MapSpawnPoints.Count > 0)
            {
                var pts = _mapAnchors.MapSpawnPoints;
                spawnPos = ResolveSafeSpawnPosition(pts[Random.Range(0, pts.Count)].position);
            }
            else if (_mapAnchors?.PedestalAnchor != null)
            {
                spawnPos = ResolveSafeSpawnPosition(_mapAnchors.PedestalAnchor.position);
            }
            else
            {
                spawnPos = ResolveSafeSpawnPosition(transform.position);
            }

            GameObject bossObj = null;
            if (CatKeeperPoolManager.Instance != null && CatKeeperPoolManager.Instance.HasPool("Enemy_boss_colossus"))
            {
                bossObj = CatKeeperPoolManager.Instance.Get("Enemy_boss_colossus", spawnPos, Quaternion.identity);
            }
            else if (CatKeeperPoolManager.Instance != null && CatKeeperPoolManager.Instance.HasPool("Colossus_Boss"))
            {
                bossObj = CatKeeperPoolManager.Instance.Get("Colossus_Boss", spawnPos, Quaternion.identity);
            }
            else if (bossPrefab != null)
            {
                bossObj = Instantiate(bossPrefab, spawnPos, Quaternion.identity);
            }

            if (bossObj != null)
            {
                float bossHpMultiplier = 1f + (cycle - 1) * 0.45f;

                // Nova AI do Boss (Górgona-09)
                if (bossObj.TryGetComponent(out BossGorgonaAI boss))
                {
                    // Scale HP if needed (Optional: add Initialize method to BossGorgonaAI in future)
                }
                // Fallback para scripts antigos se existirem no prefab
                else if (bossObj.TryGetComponent(out BossSingularityColossus oldBoss))
                {
                    oldBoss.InitializeBoss(cycle, bossHpMultiplier);
                }

                if (bossObj.TryGetComponent(out EnemyHealth enemyHealth))
                {
                    enemyHealth.Revive(spawnPos, bossHpMultiplier);
                }
            }

            Debug.Log($"<color=magenta>[WaveManager] GÓRGONA-09 // A SINGULARIDADE COLOSSAL (Ciclo {cycle}) has emerged for Wave {CurrentWave}!</color>");
        }

        // ── Spawn: The Correct Sequence ───────────────────────────────────────
        private void SpawnOne(string enemyKey = null)
        {
            if (ObjectPooler.Instance == null && CatKeeperPoolManager.Instance == null)
            {
                Debug.LogError("[WaveManager] ObjectPooler not found!");
                return;
            }

            if (spawnPoints == null || spawnPoints.Length == 0 ||
                enemyPoolKeys == null || enemyPoolKeys.Length == 0)
                return;

            string key = string.IsNullOrEmpty(enemyKey) ? SelectEnemyKeyForWave() : enemyKey;

            // Step 1: pick spawn point
            Transform pt = spawnPoints[Random.Range(0, spawnPoints.Length)];

            // Step 2: find nearest valid NavMesh position near the spawn point
            Vector3 safePos = ResolveSafeSpawnPosition(pt.position);

            // Step 3: pull from pool (native UnityEngine.Pool with ObjectPooler fallback)
            GameObject obj = null;
            if (CatKeeperPoolManager.Instance != null && CatKeeperPoolManager.Instance.HasPool(key))
                obj = CatKeeperPoolManager.Instance.Get(key, safePos, Quaternion.identity);
            else if (ObjectPooler.Instance != null)
                obj = ObjectPooler.Instance.Get(key, safePos, Quaternion.identity);

            if (obj == null)
            {
                Debug.LogWarning($"[WaveManager] Pool returned null for key '{key}'. Increase pool size.");
                return;
            }

            // Step 4: cleanup previous navigation state before reviving.
            if (obj.TryGetComponent(out EnemyAI ai))
                ai.Cleanup();

            // Step 5: THE WARP PROTOCOL — inside EnemyHealth.Revive().
            if (obj.TryGetComponent(out EnemyHealth health))
                health.Revive(safePos, CurrentMultiplier());
            else
                Debug.LogError($"[WaveManager] Enemy prefab '{key}' is missing EnemyHealth component.");

            // Step 6: random facing
            obj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        private string SelectEnemyKeyForWave()
        {
            if (enemyPoolKeys == null || enemyPoolKeys.Length == 0) return "Enemy_void";
            if (enemyPoolKeys.Length == 1) return enemyPoolKeys[0];

            string keyVoid     = enemyPoolKeys[0];
            string keyWolf     = enemyPoolKeys.Length > 1 ? enemyPoolKeys[1] : keyVoid;
            string keyTitan    = enemyPoolKeys.Length > 2 ? enemyPoolKeys[2] : keyWolf;
            string keyTentacle = enemyPoolKeys.Length > 3 ? enemyPoolKeys[3] : keyTitan;
            string keyDrone    = enemyPoolKeys.Length > 4 ? enemyPoolKeys[4] : keyVoid;

            if (CurrentWave <= 1)
            {
                return Random.value < 0.30f ? keyWolf : keyVoid;
            }
            else if (CurrentWave == 2)
            {
                float r = Random.value;
                if (r < 0.35f) return keyWolf;
                if (r < 0.55f) return keyDrone;
                return keyVoid;
            }
            else if (CurrentWave == 3)
            {
                float r = Random.value;
                if (r < 0.20f) return keyTitan;
                if (r < 0.45f) return keyDrone;
                if (r < 0.70f) return keyWolf;
                return keyVoid;
            }
            else
            {
                float roll = Random.value;
                if (roll < 0.15f) return keyTitan;
                if (roll < 0.35f) return keyTentacle;
                if (roll < 0.55f) return keyDrone;
                if (roll < 0.80f) return keyWolf;
                return keyVoid;
            }
        }

        // ── NavMesh Position Resolution ───────────────────────────────────────
        private Vector3 ResolveSafeSpawnPosition(Vector3 requested)
        {
            if (NavMesh.SamplePosition(requested, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
                return hit.position;

            Debug.LogWarning($"[WaveManager] No NavMesh surface within {navMeshSampleRadius}m of " +
                             $"{requested}. Check spawn point placement.");
            return requested;
        }

        // ── Enemy Death Handler ────────────────────────────────────────────────
        private void HandleEnemyDied(GameObject enemyGo)
        {
            // Ignore deaths during inter-wave (stale DOT or AoE from previous wave)
            if (IsInterWavePhase) return;

            EnemiesAlive = Mathf.Max(0, EnemiesAlive - 1);

            int drop = 1;
            if (enemyGo != null && enemyGo.TryGetComponent(out EnemyHealth health))
            {
                drop = health.FragmentDropCount;
            }

            // Spawn physical fragment pickups in the world
            Vector3 dropPos = enemyGo != null ? enemyGo.transform.position + Vector3.up * 0.5f : Vector3.zero;
            SpawnFragmentDrop(dropPos, drop);

            OnEnemiesAliveChanged?.Invoke(EnemiesAlive);
            GameEvents.RaiseEnemiesRemainingChanged(EnemiesAlive);

            if (EnemiesAlive <= 0)
            {
                if (endlessMode)
                {
                    if (CurrentWave % 5 == 0)
                    {
                        AddDataFragments(5);
                        Debug.Log($"<color=cyan>[WaveManager] Onda de Chefe {CurrentWave} superada! Bônus de +5 Fragmentos concedido.</color>");
                    }
                    StartCoroutine(InterWavePhase());
                }
                else
                {
                    if (CurrentWave >= maxWaves)
                    {
                        TriggerVictory();
                    }
                    else
                    {
                        StartCoroutine(InterWavePhase());
                    }
                }
            }
        }

        private void TriggerVictory()
        {
            Debug.Log("<color=green>[WaveManager] SECTOR DEFENDED! All waves cleared — Victory Achieved!</color>");
            OnVictoryAchieved?.Invoke();
            GameStateMachine.Instance?.ChangeState(GameStateMachine.GameStateType.GameOver);
            GameEvents.RaiseMatchEnded(true);

            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.TriggerVictory();
            }
        }

        private void SpawnFragmentDrop(Vector3 position, int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject obj = null;
                if (CatKeeperPoolManager.Instance != null && CatKeeperPoolManager.Instance.HasPool(dataFragmentPoolKey))
                {
                    obj = CatKeeperPoolManager.Instance.Get(dataFragmentPoolKey, position, Quaternion.identity);
                }
                else if (ObjectPooler.Instance != null && !string.IsNullOrEmpty(dataFragmentPoolKey))
                {
                    obj = ObjectPooler.Instance.Get(dataFragmentPoolKey, position, Quaternion.identity);
                }

                if (obj == null && dataFragmentPrefab != null)
                {
                    obj = Instantiate(dataFragmentPrefab, position, Quaternion.identity);
                }

                if (obj == null)
                {
                    // Fallback to direct currency add if no prefab assigned
                    AddDataFragments(1);
                }
            }
        }

        // ── Inter-Wave & Scavenge Phase ───────────────────────────────────────
        private bool _skipInterWave;

        /// <summary>
        /// Allows the player to skip the inter-wave shop countdown and start immediately.
        /// </summary>
        public void SkipInterWaveCountdown()
        {
            if (IsInterWavePhase)
            {
                _skipInterWave = true;
            }
        }

        private IEnumerator InterWavePhase()
        {
            IsInterWavePhase      = true;
            IsScavengePhaseActive = true;
            _skipInterWave        = false;
            ScavengeMultiplier    = scavengeBonusMultiplier;

            GameStateMachine.Instance?.ChangeState(GameStateMachine.GameStateType.WaveGracePeriod);
            OnWaveCompleted?.Invoke(interWaveCountdown);
            GameEvents.RaiseInterWaveStarted(interWaveCountdown);

            // Dispatch active Scavenge Phase events
            OnScavengePhaseStarted?.Invoke(interWaveCountdown);
            GameEvents.RaiseScavengePhaseStarted(interWaveCountdown);

            Debug.Log($"<color=yellow>[WaveManager] FASE DE COLETA (SCAVENGE) ATIVA! Duração: {interWaveCountdown}s | Coleta de Fragmentos ×{ScavengeMultiplier:F0}!</color>");

            for (int t = interWaveCountdown; t > 0; t--)
            {
                if (_skipInterWave)
                {
                    break;
                }

                OnCountdownTick?.Invoke(t);
                GameEvents.RaiseCountdownTicked(t);
                yield return YieldCache.OneSecond;
            }

            IsScavengePhaseActive = false;
            OnScavengePhaseEnded?.Invoke();
            GameEvents.RaiseScavengePhaseEnded();

            _skipInterWave = false;
            StartWave();
        }

        // ── Currency ──────────────────────────────────────────────────────────
        public void AddDataFragments(int n)
        {
            DataFragments += n;
            OnDataFragmentsChanged?.Invoke(DataFragments);
            GameEvents.RaiseFragmentsUpdated(DataFragments);
        }

        private void AddFragments(int n) => AddDataFragments(n);

        public bool TrySpendDataFragments(int amount)
        {
            if (DataFragments < amount) return false;
            DataFragments -= amount;
            OnDataFragmentsChanged?.Invoke(DataFragments);
            GameEvents.RaiseFragmentsUpdated(DataFragments);
            return true;
        }

        // ── Scaling ───────────────────────────────────────────────────────────
        private float CurrentMultiplier()
        {
            if (difficultyCurve != null)
                return difficultyCurve.GetHealthMultiplier(CurrentWave);
            return 1f + (CurrentWave - 1) * healthMultiplierPerWave;
        }

        // ── Cleanup ───────────────────────────────────────────────────────────
        private void HandleRealityCollapsed()
        {
            StopWaves();
            IsScavengePhaseActive = false;
            GameStateMachine.Instance?.ChangeState(GameStateMachine.GameStateType.GameOver);
            GameEvents.RaiseMatchEnded(false);
            enabled = false;
        }

        /// <summary>
        /// Resets the wave system state for atomic instant session reset without reloading scene.
        /// </summary>
        public void ResetWaves()
        {
            StopWaves();
            CurrentWave = 0;
            EnemiesAlive = 0;
            IsInterWavePhase = false;
            IsScavengePhaseActive = false;
            _skipInterWave = false;
            enabled = true;

            OnWaveStarted?.Invoke(0);
            OnEnemiesAliveChanged?.Invoke(0);
            GameEvents.RaiseWaveAdvanced(0);
            GameEvents.RaiseEnemiesRemainingChanged(0);

            GameStateMachine.Instance?.ChangeState(GameStateMachine.GameStateType.WaveGracePeriod);
            Invoke(nameof(BeginWaves), 1.5f);
            Debug.Log("[WaveManager] Wave system atomically reset.");
        }

        // ── Validation ────────────────────────────────────────────────────────
        private void Validate()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                // Dynamic discovery of spawn points for new map scalability
                GameObject[] foundPoints = GameObject.FindGameObjectsWithTag("SpawnPoint");
                if (foundPoints != null && foundPoints.Length > 0)
                {
                    spawnPoints = new Transform[foundPoints.Length];
                    for (int i = 0; i < foundPoints.Length; i++)
                    {
                        spawnPoints[i] = foundPoints[i].transform;
                    }
                    Debug.Log($"[WaveManager] Dynamically resolved {spawnPoints.Length} spawn points from scene via 'SpawnPoint' tag.");
                }
                else
                {
                    Debug.LogWarning("[WaveManager] No spawn points assigned or found in scene.");
                }
            }
            if (enemyPoolKeys == null || enemyPoolKeys.Length == 0)
                Debug.LogError("[WaveManager] No enemy pool keys assigned.");

            if (difficultyCurve == null)
            {
                difficultyCurve = Resources.Load<InfiniteDifficultyCurveSO>("InfiniteDifficultyCurve_Default");
                if (difficultyCurve == null)
                {
                    difficultyCurve = ScriptableObject.CreateInstance<InfiniteDifficultyCurveSO>();
                }
            }
        }
    }
}
