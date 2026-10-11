using UnityEngine;
using System.Collections;

namespace CatKeeper
{
    public class BossLootDropper : MonoBehaviour
    {
        [SerializeField] private GameObject orbPrefab;
        [SerializeField] private GameObject minigunPrefab;

        private const string POOL_KEY_ORBS = "EntropyOrb_Boss";
        private static readonly WaitForEndOfFrame _waitFrame = new WaitForEndOfFrame();

        private void Awake()
        {
            PrewarmOrbs();
        }

        private void PrewarmOrbs()
        {
            if (orbPrefab == null) return;
            if (CatKeeperPoolManager.Instance != null && !CatKeeperPoolManager.Instance.HasPool(POOL_KEY_ORBS))
            {
                CatKeeperPoolManager.Instance.RegisterPool(POOL_KEY_ORBS, orbPrefab, 24, 48);
            }
        }

        public void DropBossLoot(Vector3 position)
        {
            Debug.Log("<color=magenta>[CatKeeper]</color> Piñata Quântica estourou! Dropando orbes e Minigun com Stagger.");

            // Spawn Minigun no centro do impacto
            if (minigunPrefab != null)
            {
                Instantiate(minigunPrefab, position + Vector3.up * 1f, Quaternion.identity);
            }
            else
            {
                GameObject prefab = Resources.Load<GameObject>("Weapon_Steampunk_Minigun")
#if UNITY_EDITOR
                                  ?? UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/Weapon_Steampunk_Minigun.prefab")
                                  ?? UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Weapons/TemporaryMinigun_Pickup.prefab")
#endif
                                  ?? Resources.Load<GameObject>("TemporaryMinigun_Pickup");
                if (prefab != null) Instantiate(prefab, position + Vector3.up * 1f, Quaternion.identity);
            }

            // Garante registro do pool antes de iniciar o spawn
            PrewarmOrbs();

            // Roda a Coroutine com runner seguro (se WaveManager existir, usa ele para não morrer com o Boss)
            if (WaveManager.Instance != null)
            {
                WaveManager.Instance.StartCoroutine(StaggeredOrbSpawnRoutine(position, 24));
            }
            else
            {
                StartCoroutine(StaggeredOrbSpawnRoutine(position, 24));
            }
        }

        private IEnumerator StaggeredOrbSpawnRoutine(Vector3 centerPos, int totalOrbs)
        {
            int spawned = 0;
            while (spawned < totalOrbs)
            {
                int batch = Mathf.Min(3, totalOrbs - spawned);
                for (int i = 0; i < batch; i++)
                {
                    Vector3 randomOffset = Random.insideUnitSphere * 2.2f;
                    randomOffset.y = Mathf.Abs(randomOffset.y) + 0.5f;
                    Vector3 spawnPos = centerPos + randomOffset;

                    GameObject orb = null;
                    if (CatKeeperPoolManager.Instance != null && CatKeeperPoolManager.Instance.HasPool(POOL_KEY_ORBS))
                    {
                        orb = CatKeeperPoolManager.Instance.Get(POOL_KEY_ORBS, spawnPos, Quaternion.identity);
                    }

                    if (orb == null && orbPrefab != null)
                    {
                        orb = Instantiate(orbPrefab, spawnPos, Quaternion.identity);
                    }
                    spawned++;
                }
                yield return _waitFrame;
            }
        }
    }
}
