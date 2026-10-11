using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// LootDropManager — Decoupled weighted drop table manager for tactical combat consumables.
    /// Listens to EnemyHealth.OnEnemyDied, rolls RNG against weighted probability tables,
    /// and instantiates pickups with ballistic ejection physics.
    /// Auto-initializes across all scenes.
    /// </summary>
    [DisallowMultipleComponent]
    public class LootDropManager : MonoBehaviour
    {
        public static LootDropManager Instance { get; private set; }

        [Header("Drop Probabilities")]
        [Range(0f, 1f)]
        [SerializeField] private float commonDropChance = 0.12f;      // 12% on regular enemies
        [Range(0f, 1f)]
        [SerializeField] private float carrierDropChance = 0.40f;     // 40% on cat-thieves
        [Range(0f, 1f)]
        [SerializeField] private float bossDropChance = 1.0f;         // 100% guaranteed on bosses

        [Header("Consumable Weights")]
        [SerializeField] private int weightQuantumMagnet = 35;
        [SerializeField] private int weightOvercharge = 30;
        [SerializeField] private int weightTemporalBarrier = 20;
        [SerializeField] private int weightChronoBurst = 15;

        // Shared materials cache (created once, zero GC)
        private Material _matMagnet;
        private Material _matOvercharge;
        private Material _matBarrier;
        private Material _matChrono;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;

            GameObject mgrObj = new GameObject("[LootDropManager]", typeof(LootDropManager));
            Instance = mgrObj.GetComponent<LootDropManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InitMaterials();
        }

        private void OnEnable()
        {
            EnemyHealth.OnEnemyDied += HandleEnemyDied;
        }

        private void OnDisable()
        {
            EnemyHealth.OnEnemyDied -= HandleEnemyDied;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitMaterials()
        {
#if UNITY_EDITOR
            _matMagnet = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Pickups/M_Pickup_Magnet.mat");
            _matOvercharge = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Pickups/M_Pickup_Overcharge.mat");
            _matBarrier = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Pickups/M_Pickup_Barrier.mat");
            _matChrono = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Pickups/M_Pickup_Chrono.mat");
#endif
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            if (_matMagnet == null)
            {
                _matMagnet = new Material(litShader);
                _matMagnet.name = "M_Pickup_Magnet";
                _matMagnet.color = new Color(0.1f, 0.85f, 1f, 1f);
                _matMagnet.EnableKeyword("_EMISSION");
                _matMagnet.SetColor("_EmissionColor", new Color(0.3f, 2.5f, 3.5f, 1f));
            }

            if (_matOvercharge == null)
            {
                _matOvercharge = new Material(litShader);
                _matOvercharge.name = "M_Pickup_Overcharge";
                _matOvercharge.color = new Color(1f, 0.55f, 0.05f, 1f);
                _matOvercharge.EnableKeyword("_EMISSION");
                _matOvercharge.SetColor("_EmissionColor", new Color(3.5f, 1.8f, 0.2f, 1f));
            }

            if (_matBarrier == null)
            {
                _matBarrier = new Material(litShader);
                _matBarrier.name = "M_Pickup_Barrier";
                _matBarrier.color = new Color(0.2f, 1f, 0.5f, 1f);
                _matBarrier.EnableKeyword("_EMISSION");
                _matBarrier.SetColor("_EmissionColor", new Color(0.4f, 3.0f, 1.2f, 1f));
            }

            if (_matChrono == null)
            {
                _matChrono = new Material(litShader);
                _matChrono.name = "M_Pickup_Chrono";
                _matChrono.color = new Color(1f, 0.95f, 0.4f, 1f);
                _matChrono.EnableKeyword("_EMISSION");
                _matChrono.SetColor("_EmissionColor", new Color(3.0f, 2.8f, 1.5f, 1f));
            }
        }

        private void HandleEnemyDied(GameObject enemyGo)
        {
            if (enemyGo == null) return;

            Vector3 spawnPos = enemyGo.transform.position + Vector3.up * 0.4f;

            // Check enemy type for drop roll
            bool isBoss = enemyGo.GetComponent<BossSingularityColossus>() != null;
            bool wasCarrying = false;
            var enemyAI = enemyGo.GetComponent<EnemyAI>();
            if (enemyAI != null && enemyAI.IsCarryingCat)
            {
                wasCarrying = true;
            }

            float chance = isBoss ? bossDropChance : (wasCarrying ? carrierDropChance : commonDropChance);

            if (UnityEngine.Random.value <= chance)
            {
                SpawnRandomTacticalDrop(spawnPos);
            }
        }

        /// <summary>
        /// Rolls weighted RNG and creates the corresponding tactical pickup in the world.
        /// </summary>
        public GameObject SpawnRandomTacticalDrop(Vector3 position)
        {
            int totalWeight = weightQuantumMagnet + weightOvercharge + weightTemporalBarrier + weightChronoBurst;
            int roll = UnityEngine.Random.Range(0, totalWeight);

            if (roll < weightQuantumMagnet)
            {
                return SpawnMagnetPickup(position);
            }
            roll -= weightQuantumMagnet;

            if (roll < weightOvercharge)
            {
                return SpawnOverchargePickup(position);
            }
            roll -= weightOvercharge;

            if (roll < weightTemporalBarrier)
            {
                return SpawnBarrierPickup(position);
            }

            return SpawnChronoBurstPickup(position);
        }

        // ── 1. Quantum Magnet (Cyan Ring Core) ──────────────────────────────
        private GameObject SpawnMagnetPickup(Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Pickup_QuantumMagnet";
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.55f, 0.12f, 0.55f);
            Destroy(go.GetComponent<Collider>());

            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = _matMagnet;

            // Core Light
            GameObject lightObj = new GameObject("Glow");
            lightObj.transform.SetParent(go.transform, false);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.2f, 0.85f, 1f);
            l.intensity = 2.2f;
            l.range = 3.5f;

            go.AddComponent<QuantumMagnetPickup>();
            return go;
        }

        // ── 2. Overcharge Core (Amber Radiant Cube) ─────────────────────────
        private GameObject SpawnOverchargePickup(Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Pickup_OverchargeCore";
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.42f, 0.42f, 0.42f);
            go.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
            Destroy(go.GetComponent<Collider>());

            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = _matOvercharge;

            GameObject lightObj = new GameObject("Glow");
            lightObj.transform.SetParent(go.transform, false);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.6f, 0.1f);
            l.intensity = 2.4f;
            l.range = 3.8f;

            go.AddComponent<OverchargePickup>();
            return go;
        }

        // ── 3. Temporal Barrier (Emerald Octahedral Diamond) ────────────────
        private GameObject SpawnBarrierPickup(Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Pickup_TemporalAegis";
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.45f, 0.35f, 0.45f);
            Destroy(go.GetComponent<Collider>());

            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = _matBarrier;

            GameObject lightObj = new GameObject("Glow");
            lightObj.transform.SetParent(go.transform, false);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.3f, 1f, 0.5f);
            l.intensity = 2.5f;
            l.range = 4.0f;

            go.AddComponent<TemporalBarrierPickup>();
            return go;
        }

        // ── 4. Chrono Burst (Golden Pulsing Orb) ───────────────────────────
        private GameObject SpawnChronoBurstPickup(Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Pickup_ChronoBurst";
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.48f, 0.48f, 0.48f);
            Destroy(go.GetComponent<Collider>());

            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = _matChrono;

            GameObject lightObj = new GameObject("Glow");
            lightObj.transform.SetParent(go.transform, false);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.9f, 0.4f);
            l.intensity = 2.8f;
            l.range = 4.2f;

            go.AddComponent<ChronoBurstPickup>();
            return go;
        }
    }
}
