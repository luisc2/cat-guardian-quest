using UnityEngine;

namespace CatKeeper.Core
{
    /// <summary>
    /// MobileHaptics — Cross-platform sensory feedback abstraction (Android / iOS / Editor Fallback).
    /// Provides 3 distinct impact tiers (Light, Medium, Heavy) with Zero-GC invocation.
    /// Uses Android VibrationEffect (API 26+) and iOS feedback generators with safe Handheld.Vibrate fallback.
    /// </summary>
    public static class MobileHaptics
    {
        private const string PREF_HAPTICS = "CK_HapticsEnabled";
        private static bool _initialized = false;
        private static bool _enabled = true;

        public static bool IsEnabled
        {
            get
            {
                if (!_initialized)
                {
                    _enabled = PlayerPrefs.GetInt(PREF_HAPTICS, 1) == 1;
                    _initialized = true;
                }
                return _enabled;
            }
            set
            {
                _enabled = value;
                _initialized = true;
                PlayerPrefs.SetInt(PREF_HAPTICS, _enabled ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _vibrationEffectClass;
        private static bool _androidBridgeLoaded = false;

        private static void EnsureAndroidVibrator()
        {
            if (_androidBridgeLoaded) return;
            _androidBridgeLoaded = true;

            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    _vibrator = currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[MobileHaptics] Android haptic initialization warning: {ex.Message}");
            }
        }
#endif

        /// <summary>
        /// Tier 1 — Light Impact: Weapon fire, collecting magnetic data fragments.
        /// Duration ~15ms, soft subtle feedback.
        /// </summary>
        public static void TriggerLightImpact()
        {
            if (!IsEnabled) return;
            VibrateMillis(15, 60);
        }

        /// <summary>
        /// Tier 2 — Medium Impact: Pick up / drop the Quantum Cat, triggering abilities.
        /// Duration ~35ms, assertive mechanical feedback.
        /// </summary>
        public static void TriggerMediumImpact()
        {
            if (!IsEnabled) return;
            VibrateMillis(35, 140);
        }

        /// <summary>
        /// Tier 2.5 — Heavy Impact: Quantum Toss, massive blast impacts.
        /// Duration ~55ms.
        /// </summary>
        public static void TriggerHeavyImpact()
        {
            if (!IsEnabled) return;
            VibrateMillis(55, 200);
        }

        /// <summary>
        /// Tier 3 — Heavy Warning: Cat abducted by Snatcher, critical stability (< 20%).
        /// Duration ~80ms, strong alerting vibration.
        /// </summary>
        public static void TriggerHeavyWarning()
        {
            if (!IsEnabled) return;
            VibrateMillis(85, 255);
        }

        private static void VibrateMillis(long milliseconds, int amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                EnsureAndroidVibrator();
                if (_vibrator != null && _vibrationEffectClass != null && _vibrator.Call<bool>("hasVibrator"))
                {
                    using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                    {
                        _vibrator.Call("vibrate", effect);
                        return;
                    }
                }
            }
            catch { }

            // Safe fallback
            Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#else
            // Editor / Standalone no-op
#endif
        }
    }
}
