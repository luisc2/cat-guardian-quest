using UnityEngine;

namespace CatKeeper.Core
{
    /// <summary>
    /// MobileQualityBootstrap — High-performance startup bootstrapper for mobile devices (Android/iOS).
    /// Enforces continuous 60 FPS, disables VSync overriding, prevents screen sleep during gameplay,
    /// and hooks into OS low-memory callbacks to reclaim pooled resources.
    /// </summary>
    public static class MobileQualityBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeMobileSettings()
        {
            // 1. Enforce 60 FPS target on mobile platforms (Unity defaults to 30 FPS otherwise)
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            // 2. Prevent screen timeout during gameplay survival runs
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // 3. Register OS low memory callback to trim pooled instances
            Application.lowMemory -= HandleLowMemory;
            Application.lowMemory += HandleLowMemory;

            Debug.Log("[MobileQualityBootstrap] Mobile profile initialized: 60 FPS target, vSync disabled, SleepTimeout disabled.");
        }

        private static void HandleLowMemory()
        {
            Debug.LogWarning("[MobileQualityBootstrap] OS Low Memory Warning received! Trimming inactive pooled assets.");

            // Clear legacy pooler inactive objects if present
            if (ObjectPooler.Instance != null)
            {
                ObjectPooler.Instance.ReleaseAll();
            }

            // Unload unused assets asynchronously to relieve memory pressure
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
        }
    }
}
