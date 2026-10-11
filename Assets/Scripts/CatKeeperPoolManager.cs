using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;
using VContainer.Unity;

namespace CatKeeper
{
    /// <summary>
    /// High-performance native object pooling manager built on UnityEngine.Pool.ObjectPool<GameObject>.
    /// Provides zero-GC runtime pooling for enemies, projectiles, tracers, floating numbers, and pickups.
    /// Includes comprehensive ReleaseAll() functionality for clean inter-wave and session resets.
    /// </summary>
    [DisallowMultipleComponent]
    public class CatKeeperPoolManager : MonoBehaviour
    {
                private static CatKeeperPoolManager _instance;
        public static CatKeeperPoolManager Instance
        {
            get
            {
                if (_instance == null) _instance = UnityEngine.Object.FindFirstObjectByType<CatKeeperPoolManager>();
                return _instance;
            }
            private set => _instance = value;
        }

        private IObjectResolver _resolver;

        [Inject]
        public void Construct(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        [System.Serializable]
        public struct PoolConfig
        {
            public string key;
            public GameObject prefab;
            public int defaultCapacity;
            public int maxSize;
        }

        [Header("Pool Configurations")]
        [SerializeField] private List<PoolConfig> poolConfigs = new List<PoolConfig>();
        [SerializeField] private Transform poolRoot;

        // Internal native pool wrapper
        private class PoolEntry
        {
            public string Key;
            public GameObject Prefab;
            public ObjectPool<GameObject> NativePool;
            public readonly List<GameObject> ActiveObjects = new List<GameObject>(64);
            public IObjectResolver Resolver;
        }

        private readonly Dictionary<string, PoolEntry> _entries = new Dictionary<string, PoolEntry>(32);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (poolRoot == null)
            {
                var go = new GameObject("_NativePoolRoot");
                go.transform.SetParent(transform);
                poolRoot = go.transform;
            }

            foreach (var cfg in poolConfigs)
            {
                if (cfg.prefab != null && !string.IsNullOrEmpty(cfg.key))
                {
                    RegisterPool(cfg.key, cfg.prefab, cfg.defaultCapacity > 0 ? cfg.defaultCapacity : 20, cfg.maxSize > 0 ? cfg.maxSize : 100);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Registers or replaces a native pool with custom capacity.
        /// </summary>
        public void RegisterPool(string key, GameObject prefab, int defaultCapacity = 20, int maxSize = 100)
        {
            if (string.IsNullOrEmpty(key) || prefab == null) return;
            if (_entries.ContainsKey(key)) return;

            var entry = new PoolEntry
            {
                Key = key,
                Prefab = prefab,
                Resolver = _resolver
            };

            entry.NativePool = new ObjectPool<GameObject>(
                createFunc: () =>
                {
                    GameObject go = Instantiate(entry.Prefab, poolRoot);
                    if (entry.Resolver != null) entry.Resolver.InjectGameObject(go);
                    go.name = $"{entry.Key}_Pooled";
                    go.SetActive(false);
                    return go;
                },
                actionOnGet: (go) =>
                {
                    if (go == null) return;
                    go.SetActive(true);
                    if (go.TryGetComponent(out IPoolable poolable))
                    {
                        poolable.OnSpawn();
                    }
                },
                actionOnRelease: (go) =>
                {
                    if (go == null) return;
                    if (go.TryGetComponent(out IPoolable poolable))
                    {
                        poolable.OnDespawn();
                    }
                    go.SetActive(false);
                    go.transform.SetParent(poolRoot);
                },
                actionOnDestroy: (go) =>
                {
                    if (go != null) Destroy(go);
                },
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize
            );

            _entries[key] = entry;
        }

        /// <summary>
        /// Retrieves a pooled object at the specified position and rotation.
        /// </summary>
        public GameObject Get(string key, Vector3 position, Quaternion rotation)
        {
            if (!_entries.TryGetValue(key, out PoolEntry entry))
            {
                // Fallback to legacy ObjectPooler if key exists there
                if (ObjectPooler.Instance != null)
                {
                    GameObject legacyObj = ObjectPooler.Instance.Get(key, position, rotation);
                    if (legacyObj != null) return legacyObj;
                }
                Debug.LogWarning($"[CatKeeperPoolManager] Key '{key}' not registered in native pool!");
                return null;
            }

            GameObject obj = entry.NativePool.Get();
            if (obj != null)
            {
                obj.transform.SetPositionAndRotation(position, rotation);
                entry.ActiveObjects.Add(obj);
            }
            return obj;
        }

        /// <summary>
        /// Releases a pooled object back into its native pool.
        /// </summary>
        public void Release(string key, GameObject obj)
        {
            if (obj == null) return;

            if (_entries.TryGetValue(key, out PoolEntry entry))
            {
                entry.ActiveObjects.Remove(obj);
                entry.NativePool.Release(obj);
            }
            else
            {
                // Fallback to legacy ObjectPooler if known there
                if (ObjectPooler.Instance != null)
                {
                    ObjectPooler.Instance.Return(key, obj);
                    return;
                }
                obj.SetActive(false);
            }
        }
        public static void Return(GameObject obj)
        {
            if (obj == null) return;
            if (Instance != null) Instance.Release(obj);
            else obj.SetActive(false);
        }

        public void Release(GameObject obj)
        {
            if (obj == null) return;

            if (obj.TryGetComponent(out PooledAutoReturn autoReturn) && !string.IsNullOrEmpty(autoReturn.PoolKey))
            {
                Release(autoReturn.PoolKey, obj);
                return;
            }

            if (obj.TryGetComponent(out PooledObject po) && !string.IsNullOrEmpty(po.PoolKey))
            {
                Release(po.PoolKey, obj);
                return;
            }

            foreach (var kvp in _entries)
            {
                if (kvp.Value.ActiveObjects.Contains(obj))
                {
                    Release(kvp.Key, obj);
                    return;
                }
            }

            obj.SetActive(false);
        }

        /// <summary>
        /// Releases all active instances across all registered pools.
        /// Essential for atomic session resets and clean map transitions.
        /// </summary>
        public void ReleaseAll()
        {
            foreach (var kvp in _entries)
            {
                var entry = kvp.Value;
                for (int i = entry.ActiveObjects.Count - 1; i >= 0; i--)
                {
                    GameObject obj = entry.ActiveObjects[i];
                    if (obj != null && obj.activeSelf)
                    {
                        entry.NativePool.Release(obj);
                    }
                }
                entry.ActiveObjects.Clear();
            }
            Debug.Log("[CatKeeperPoolManager] ReleaseAll() completed. All pools returned to dormant state.");
        }

        /// <summary>
        /// Explicit semantic alias for ReleaseAll() enforcing zero-allocation cleanup of all active entities.
        /// </summary>
        public void ReleaseAllActive() => ReleaseAll();

        /// <summary>
        /// Releases all active instances for a specific pool key.
        /// </summary>
        public void ReleaseAll(string key)
        {
            if (_entries.TryGetValue(key, out PoolEntry entry))
            {
                for (int i = entry.ActiveObjects.Count - 1; i >= 0; i--)
                {
                    GameObject obj = entry.ActiveObjects[i];
                    if (obj != null && obj.activeSelf)
                    {
                        entry.NativePool.Release(obj);
                    }
                }
                entry.ActiveObjects.Clear();
            }
        }

        /// <summary>
        /// Retrieves the registered source prefab for cloning or inspection.
        /// </summary>
        public GameObject GetSourcePrefab(string key)
        {
            if (_entries.TryGetValue(key, out PoolEntry entry))
                return entry.Prefab;
            return null;
        }

        /// <summary>
        /// Checks if a pool key is registered.
        /// </summary>
        public bool HasPool(string key) => _entries.ContainsKey(key);
    }
}
