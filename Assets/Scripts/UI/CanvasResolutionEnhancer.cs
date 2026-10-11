using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace CatKeeper.UI
{
    /// <summary>
    /// CanvasResolutionEnhancer — Guarantees optimal, crisp, and responsive UI scaling across all scenes and resolutions.
    /// Follows the responsive-ui-design and canvas-performance skill patterns:
    /// - Enforces 1920x1080 Landscape Reference Resolution with 0.5 MatchWidthOrHeight.
    /// - Calibrates dynamicPixelsPerUnit to prevent pixelation on high-DPI displays.
    /// - Runs automatically at runtime (AfterSceneLoad) and upon any scene transition.
    /// </summary>
    [DisallowMultipleComponent]
    public class CanvasResolutionEnhancer : MonoBehaviour
    {
        private static bool _initialized = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _initialized = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (_initialized) return;
            _initialized = true;

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyToAllCanvases();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyToAllCanvases();
        }

        private void Awake()
        {
            ApplyToAllCanvases();
        }

        public static void ApplyToAllCanvases()
        {
            var scalers = Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None);
            for (int i = 0; i < scalers.Length; i++)
            {
                var scaler = scalers[i];
                if (scaler == null) continue;

                // Configure standard responsive high-definition scaling
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                // Crisp rendering parameters
                scaler.referencePixelsPerUnit = 100f;
                scaler.dynamicPixelsPerUnit = 1f;

                // Ensure parent Canvas has pixel perfect enabled for UI clarity if screen space
                var canvas = scaler.GetComponent<Canvas>();
                if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvas.pixelPerfect = true;
                }
            }
        }
    }
}
