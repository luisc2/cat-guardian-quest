namespace CatKeeper
{
    /// <summary>
    /// Lifecycle interface for pooled objects managed by CatKeeperPoolManager.
    /// Provides zero-allocation initialization and teardown hooks.
    /// </summary>
    public interface IPoolable
    {
        /// <summary>Called immediately upon retrieval from pool, before active use.</summary>
        void OnSpawn();

        /// <summary>Called immediately before returning to pool to halt physics, coroutines, and visuals.</summary>
        void OnDespawn();
    }
}
