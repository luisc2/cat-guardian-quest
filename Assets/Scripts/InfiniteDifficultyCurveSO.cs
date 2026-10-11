using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// Data-Driven ScriptableObject for mathematical scaling of infinite waves.
    /// Provides spawn budget formulas, archetype weights, caps, and difficulty multipliers.
    /// </summary>
    [CreateAssetMenu(fileName = "InfiniteDifficultyCurveSO", menuName = "CatKeeper/Infinite Difficulty Curve SO", order = 3)]
    public class InfiniteDifficultyCurveSO : ScriptableObject
    {
        [Header("Spawn Budget Formula")]
        [Tooltip("Base point budget allocated for wave 1.")]
        [SerializeField] private float baseBudget = 8f;

        [Tooltip("Exponent applied to wave number in budget equation.")]
        [SerializeField] private float budgetWaveExponent = 1.25f;

        [Tooltip("Linear multiplier applied to scaled wave power.")]
        [SerializeField] private float budgetMultiplier = 2.5f;

        [Header("Mobile Performance Caps")]
        [Tooltip("Maximum simultaneous enemies alive on screen to preserve 60 FPS.")]
        [SerializeField] private int maxSimultaneousEnemies = 35;

        [Tooltip("Hard cap on total enemies per wave to prevent memory and pathfinding starvation.")]
        [SerializeField] private int maxTotalEnemiesPerWave = 60;

        [Header("Cadence & Timings")]
        [Tooltip("Base interval between enemy spawns in seconds.")]
        [SerializeField] private float baseSpawnInterval = 0.65f;

        [Tooltip("Minimum spawn interval reached at high wave numbers.")]
        [SerializeField] private float minSpawnInterval = 0.22f;

        [Tooltip("Cadence acceleration per wave.")]
        [SerializeField] private float cadenceAcceleration = 0.025f;

        [Tooltip("Shop / Inter-wave grace period in seconds.")]
        [SerializeField] private int interWaveGracePeriod = 10;

        [Header("Stat Multipliers Per Wave")]
        [Tooltip("Health percentage increase per wave (e.g. 0.25 = +25%/wave).")]
        [SerializeField] private float healthScaleFactor = 0.25f;

        [Tooltip("Damage percentage increase per wave (e.g. 0.08 = +8%/wave).")]
        [SerializeField] private float damageScaleFactor = 0.08f;

        [Header("Boss Encounter")]
        [Tooltip("Frequency of boss waves (e.g. every 5 waves).")]
        [SerializeField] private int bossWaveInterval = 5;

        [Tooltip("Colossus health multiplier per cycle.")]
        [SerializeField] private float bossHealthScalePerCycle = 0.45f;

        [Header("Archetype Point Costs")]
        [SerializeField] private int voidlingCost = 1;
        [SerializeField] private int wolfCost = 2;
        [SerializeField] private int droneCost = 2;
        [SerializeField] private int titanCost = 4;
        [SerializeField] private int tentacleCost = 4;

        // ── Public Accessors ──────────────────────────────────────────────────
        public int MaxSimultaneousEnemies => maxSimultaneousEnemies;
        public int InterWaveGracePeriod => interWaveGracePeriod;
        public int BossWaveInterval => bossWaveInterval;

        /// <summary>
        /// Calculates the total spawn point budget for a given wave.
        /// Budget(w) = baseBudget + (w ^ exponent) * multiplier.
        /// </summary>
        public float GetWaveBudget(int wave)
        {
            if (wave <= 1) return baseBudget;
            return baseBudget + Mathf.Pow(wave, budgetWaveExponent) * budgetMultiplier;
        }

        /// <summary>
        /// Calculates health multiplier: 1.0 + (wave - 1) * healthScaleFactor.
        /// </summary>
        public float GetHealthMultiplier(int wave)
        {
            return 1f + Mathf.Max(0, wave - 1) * healthScaleFactor;
        }

        /// <summary>
        /// Calculates damage multiplier: 1.0 + (wave - 1) * damageScaleFactor.
        /// </summary>
        public float GetDamageMultiplier(int wave)
        {
            return 1f + Mathf.Max(0, wave - 1) * damageScaleFactor;
        }

        /// <summary>
        /// Calculates spawn interval between units for current wave.
        /// </summary>
        public float GetSpawnInterval(int wave)
        {
            float interval = baseSpawnInterval - (wave - 1) * cadenceAcceleration;
            return Mathf.Max(minSpawnInterval, interval);
        }

        /// <summary>
        /// Checks if the given wave is a Boss Event.
        /// </summary>
        public bool IsBossWave(int wave)
        {
            return bossWaveInterval > 0 && (wave % bossWaveInterval == 0);
        }

        /// <summary>
        /// Calculates boss health multiplier based on cycle (wave / bossWaveInterval).
        /// </summary>
        public float GetBossHealthMultiplier(int wave)
        {
            int cycle = Mathf.Max(1, wave / Mathf.Max(1, bossWaveInterval));
            return 1f + (cycle - 1) * bossHealthScalePerCycle;
        }

        /// <summary>
        /// Generates a queue of enemy keys based on point budget and progressive archetype diversification.
        /// </summary>
        public List<string> GenerateWaveQueue(int wave, string keyVoid, string keyWolf, string keyTitan, string keyTentacle = null, string keyDrone = null)
        {
            if (string.IsNullOrEmpty(keyDrone)) keyDrone = keyVoid;
            if (string.IsNullOrEmpty(keyTentacle)) keyTentacle = keyTitan;

            var queue = new List<string>(48);

            switch (wave)
            {
                case 1:
                    // Wave 1: 8 enemies — 6 Voidlings + 2 Wolves (Fast flankers introduced right away)
                    for (int i = 0; i < 3; i++) queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    for (int i = 0; i < 3; i++) queue.Add(keyVoid);
                    queue.Add(keyWolf);
                    return queue;

                case 2:
                    // Wave 2: 12 enemies — 6 Voidlings + 4 Wolves + 2 Kamikaze Drones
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
                    return queue;

                case 3:
                    // Wave 3: 17 enemies — 6 Voidlings + 4 Wolves + 4 Drones + 3 Heavy Titans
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
                    return queue;

                case 4:
                    // Wave 4: 22 enemies — 6 Voidlings + 5 Wolves + 4 Drones + 3 Titans + 4 Tentacle Horrors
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
                    return queue;
            }

            // Boss waves (every bossWaveInterval, e.g. Wave 5, 10, 15...)
            if (IsBossWave(wave))
            {
                int cycle = Mathf.Max(1, wave / bossWaveInterval);
                int escortWolves    = Mathf.Min(3 + cycle, 8);
                int escortDrones    = Mathf.Min(3 + cycle, 8);
                int escortTitans    = Mathf.Min(2 + cycle, 6);
                int escortTentacles = Mathf.Min(2 + cycle, 6);
                int escortVoids     = Mathf.Min(4 + cycle * 2, 10);

                for (int i = 0; i < escortTitans; i++) queue.Add(keyTitan);
                for (int i = 0; i < escortTentacles; i++) queue.Add(keyTentacle);
                for (int i = 0; i < escortWolves; i++) queue.Add(keyWolf);
                for (int i = 0; i < escortDrones; i++) queue.Add(keyDrone);
                for (int i = 0; i < escortVoids; i++) queue.Add(keyVoid);

                // Shuffle escorts
                for (int i = queue.Count - 1; i > 0; i--)
                {
                    int r = UnityEngine.Random.Range(0, i + 1);
                    string tmp = queue[i];
                    queue[i] = queue[r];
                    queue[r] = tmp;
                }
                return queue;
            }

            // Wave 6+: Dynamic budget scaling across all 5 archetypes
            float remainingBudget = GetWaveBudget(wave);
            int totalEnemies = 0;

            float titanWeight    = Mathf.Clamp01(0.12f + (wave - 5) * 0.015f);
            float tentacleWeight = Mathf.Clamp01(0.12f + (wave - 5) * 0.015f);
            float droneWeight    = Mathf.Clamp01(0.18f + (wave - 5) * 0.010f);
            float wolfWeight     = Mathf.Clamp01(0.25f + (wave - 5) * 0.010f);

            while (remainingBudget >= voidlingCost && totalEnemies < maxTotalEnemiesPerWave)
            {
                float roll = UnityEngine.Random.value;
                if (roll < titanWeight && remainingBudget >= titanCost)
                {
                    queue.Add(keyTitan);
                    remainingBudget -= titanCost;
                }
                else if (roll < (titanWeight + tentacleWeight) && remainingBudget >= tentacleCost)
                {
                    queue.Add(keyTentacle);
                    remainingBudget -= tentacleCost;
                }
                else if (roll < (titanWeight + tentacleWeight + droneWeight) && remainingBudget >= droneCost)
                {
                    queue.Add(keyDrone);
                    remainingBudget -= droneCost;
                }
                else if (roll < (titanWeight + tentacleWeight + droneWeight + wolfWeight) && remainingBudget >= wolfCost)
                {
                    queue.Add(keyWolf);
                    remainingBudget -= wolfCost;
                }
                else
                {
                    queue.Add(keyVoid);
                    remainingBudget -= voidlingCost;
                }
                totalEnemies++;
            }

            // Fisher-Yates shuffle
            for (int i = queue.Count - 1; i > 0; i--)
            {
                int r = UnityEngine.Random.Range(0, i + 1);
                string tmp = queue[i];
                queue[i] = queue[r];
                queue[r] = tmp;
            }

            return queue;
        }
    }
}
