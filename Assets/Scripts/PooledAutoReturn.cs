using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// Component for pooled VFX/projectiles that automatically returns the GameObject
    /// to CatKeeperPoolManager after a specified lifetime without allocating Coroutines or Invokes.
    /// </summary>
    [DisallowMultipleComponent]
    public class PooledAutoReturn : MonoBehaviour
    {
        [Header("Lifetime Settings")]
        [SerializeField] private float lifetime = 1f;
        [SerializeField] private string poolKey = "";

        public float Lifetime { get => lifetime; set => lifetime = value; }
        public string PoolKey { get => poolKey; set => poolKey = value; }

        private float _returnAt;
        private ParticleSystem _particleSystem;

        private void Awake()
        {
            _particleSystem = GetComponent<ParticleSystem>();
        }

        private void OnEnable()
        {
            _returnAt = Time.time + lifetime;
            if (_particleSystem != null)
            {
                _particleSystem.Clear();
                _particleSystem.Play();
            }
        }

        private void Update()
        {
            if (Time.time >= _returnAt)
            {
                CatKeeperPoolManager.Return(gameObject);
            }
        }
    }
}
