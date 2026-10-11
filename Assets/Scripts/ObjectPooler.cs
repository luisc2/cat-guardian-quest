// ═══════════════════════════════════════════════════════════════════════════
// ObjectPooler.cs
// Attach : One persistent "ObjectPooler" GameObject in the scene.
// Usage  : ObjectPooler.Instance.Get("EnemyVoid", pos, rot)
//          ObjectPooler.Instance.Return("EnemyVoid", go)
// Keys   : Must match the prefab names registered in the Inspector pools list.
// ═══════════════════════════════════════════════════════════════════════════

using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    [DisallowMultipleComponent]
    public class ObjectPooler : MonoBehaviour
    {
        // ── Singleton ─────────────────────────────────────────────────────────
                private static ObjectPooler _instance;
        public static ObjectPooler Instance
        {
            get
            {
                if (_instance == null) _instance = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
                return _instance;
            }
            private set => _instance = value;
        }

        // ── Inspector ─────────────────────────────────────────────────────────
        [System.Serializable]
        public struct PoolDefinition
        {
            public string     key;
            public GameObject prefab;
            public int        initialSize;
        }

        [SerializeField] private PoolDefinition[] poolDefinitions;
        [SerializeField] private Transform        poolRoot;          // keeps Hierarchy tidy

        // ── Internal storage: key → (source prefab, inactive stack) ───────────
        private readonly Dictionary<string, (GameObject prefab, Stack<GameObject> stack)>
            _pools = new(16);
        private readonly List<PooledObject> _activeObjects = new(64);

        // ── Unity ─────────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (poolRoot == null)
                poolRoot = new GameObject("_PoolRoot").transform;

            poolRoot.SetParent(transform);

            foreach (var def in poolDefinitions)
            {
                InitPool(def.key, def.prefab, def.initialSize);
                if (CatKeeperPoolManager.Instance != null && def.prefab != null)
                {
                    CatKeeperPoolManager.Instance.RegisterPool(def.key, def.prefab, def.initialSize, def.initialSize * 4);
                }
            }
        }

        // ── Public API ────────────────────────────────────────────────────────

        /// <summary>
        /// Retrieves the registered source prefab for a given pool key.
        /// Allows cloning unique non-pooled instances such as boss encounters.
        /// </summary>
        public GameObject GetSourcePrefab(string key)
        {
            if (_pools.TryGetValue(key, out var entry))
                return entry.prefab;
            return null;
        }

        /// <summary>
        /// Pull an active instance from the pool at the given world pose.
        /// Automatically expands if the stack is exhausted.
        /// </summary>
        public GameObject Get(string key, Vector3 position, Quaternion rotation)
        {
            if (!_pools.TryGetValue(key, out var entry))
            {
                if (key == "DataFragment" || key == "DataFragmentPickup")
                {
                    GameObject fallbackPrefab = Resources.Load<GameObject>("DataFragmentPickup");
#if UNITY_EDITOR
                    if (fallbackPrefab == null)
                    {
                        fallbackPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/DataFragmentPickup.prefab");
                    }
#endif
                    if (fallbackPrefab != null)
                    {
                        InitPool(key, fallbackPrefab, 25);
                        return Get(key, position, rotation);
                    }
                }

                Debug.LogError($"[ObjectPooler] Unknown pool key: '{key}'.");
                return null;
            }

            GameObject obj = entry.stack.Count > 0
                ? entry.stack.Pop()
                : Grow(key, entry.prefab);

            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);

            if (obj.TryGetComponent(out PooledObject tag))
            {
                tag.PoolKey = key;
                if (!_activeObjects.Contains(tag))
                    _activeObjects.Add(tag);
            }

            return obj;
        }

        /// <summary>
        /// Return an instance. Call AFTER firing death events and disabling
        /// any heavy components (NavMeshAgent, etc.) to prevent stale frames.
        /// </summary>
        public void Return(string key, GameObject obj)
        {
            if (obj == null) return;

            if (obj.TryGetComponent(out PooledObject tag))
                _activeObjects.Remove(tag);

            obj.SetActive(false);
            obj.transform.SetParent(poolRoot);

            if (_pools.TryGetValue(key, out var entry))
                entry.stack.Push(obj);
            else
            {
                Debug.LogWarning($"[ObjectPooler] Return with unknown key '{key}' — destroying.");
                Destroy(obj);
            }
        }

        /// <summary>
        /// Releases all active instances back to the pool.
        /// </summary>
        public void ReleaseAll()
        {
            for (int i = _activeObjects.Count - 1; i >= 0; i--)
            {
                PooledObject tag = _activeObjects[i];
                if (tag != null && tag.gameObject.activeSelf)
                {
                    tag.gameObject.SetActive(false);
                    tag.transform.SetParent(poolRoot);
                    if (_pools.TryGetValue(tag.PoolKey, out var entry))
                    {
                        entry.stack.Push(tag.gameObject);
                    }
                }
            }
            _activeObjects.Clear();
            CatKeeperPoolManager.Instance?.ReleaseAll();
            Debug.Log("[ObjectPooler] All active pooled objects released.");
        }

        /// <summary>Pre-warm a pool before a wave (avoids first-frame spikes).</summary>
        public void Prewarm(string key, int count)
        {
            if (!_pools.TryGetValue(key, out var entry)) return;
            for (int i = 0; i < count; i++)
            {
                var obj = Grow(key, entry.prefab);
                obj.SetActive(false);
                entry.stack.Push(obj);
            }
        }

        /// <summary>Register a pool at runtime (e.g. a newly unlocked enemy type).</summary>
        public void RegisterPool(string key, GameObject prefab, int initialSize = 4)
        {
            if (!_pools.ContainsKey(key))
                InitPool(key, prefab, initialSize);
        }

        // ── Internal ──────────────────────────────────────────────────────────
        private void InitPool(string key, GameObject prefab, int size)
        {
            if (prefab == null) { Debug.LogError($"[ObjectPooler] Null prefab for key '{key}'."); return; }

            var stack = new Stack<GameObject>(size);
            _pools[key] = (prefab, stack);

            for (int i = 0; i < size; i++)
            {
                var obj = CreateInstance(key, prefab);
                obj.SetActive(false);
                stack.Push(obj);
            }
        }

        private GameObject Grow(string key, GameObject prefab)
            => CreateInstance(key, prefab);

        private GameObject CreateInstance(string key, GameObject prefab)
        {
            var obj = Instantiate(prefab, poolRoot);
            obj.name = key;                             // stable name for profiler

            var tag = obj.GetComponent<PooledObject>() ?? obj.AddComponent<PooledObject>();
            tag.PoolKey = key;

            return obj;
        }
    }

    // ── Lightweight marker placed on every pooled instance ────────────────────
    [DisallowMultipleComponent]
    public sealed class PooledObject : MonoBehaviour
    {
        public string PoolKey { get; internal set; }

        public void ReturnToPool()
        {
            if (ObjectPooler.Instance != null)
                ObjectPooler.Instance.Return(PoolKey, gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}
