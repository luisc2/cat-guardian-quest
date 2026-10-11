// ═══════════════════════════════════════════════════════════════════════════
// YieldCache.cs — Zero-GC Reusable Coroutine Yield Instruction Cache
// Follows mobile-optimization & zero-gc rules:
// Eliminates repetitive heap allocations caused by 'new WaitForSeconds()'
// and 'new WaitForSecondsRealtime()' in gameplay and animation loops.
// ═══════════════════════════════════════════════════════════════════════════

using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper.Core
{
    public static class YieldCache
    {
        // ── Standard Instructions ─────────────────────────────────────────────
        public static readonly WaitForFixedUpdate WaitForFixedUpdate = new WaitForFixedUpdate();
        public static readonly WaitForEndOfFrame WaitForEndOfFrame = new WaitForEndOfFrame();

        // ── Common Pre-Warmed Constants (Game Time) ───────────────────────────
        public static readonly WaitForSeconds TenthSecond = new WaitForSeconds(0.1f);
        public static readonly WaitForSeconds QuarterSecond = new WaitForSeconds(0.25f);
        public static readonly WaitForSeconds HalfSecond = new WaitForSeconds(0.5f);
        public static readonly WaitForSeconds OneSecond = new WaitForSeconds(1.0f);
        public static readonly WaitForSeconds TwoSeconds = new WaitForSeconds(2.0f);

        // ── Common Pre-Warmed Constants (Realtime) ────────────────────────────
        public static readonly WaitForSecondsRealtime TenthSecondRealtime = new WaitForSecondsRealtime(0.1f);
        public static readonly WaitForSecondsRealtime QuarterSecondRealtime = new WaitForSecondsRealtime(0.25f);
        public static readonly WaitForSecondsRealtime HalfSecondRealtime = new WaitForSecondsRealtime(0.5f);
        public static readonly WaitForSecondsRealtime OneSecondRealtime = new WaitForSecondsRealtime(1.0f);
        public static readonly WaitForSecondsRealtime TwoSecondsRealtime = new WaitForSecondsRealtime(2.0f);

        // ── Dynamic Instruction Pools (Hashed by Milliseconds) ────────────────
        // Using int ms key guarantees deterministic hash codes and avoids floating-point precision issues.
        private static readonly Dictionary<int, WaitForSeconds> _secondsCache = new Dictionary<int, WaitForSeconds>(64);
        private static readonly Dictionary<int, WaitForSecondsRealtime> _realtimeCache = new Dictionary<int, WaitForSecondsRealtime>(64);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticBuffers()
        {
            _secondsCache.Clear();
            _realtimeCache.Clear();
        }

        /// <summary>
        /// Returns a cached WaitForSeconds for the specified duration.
        /// Reuses previously allocated instances without triggering GC allocations.
        /// </summary>
        public static WaitForSeconds WaitForSeconds(float seconds)
        {
            if (seconds <= 0f) return null;

            int msKey = Mathf.RoundToInt(seconds * 1000f);
            if (!_secondsCache.TryGetValue(msKey, out WaitForSeconds instruction))
            {
                instruction = new WaitForSeconds(seconds);
                _secondsCache[msKey] = instruction;
            }
            return instruction;
        }

        /// <summary>
        /// Returns a cached WaitForSecondsRealtime for the specified duration.
        /// Reuses previously allocated instances without triggering GC allocations.
        /// Note: Safe to reuse in Unity 2021+ / Unity 6.
        /// </summary>
        public static WaitForSecondsRealtime WaitForSecondsRealtime(float seconds)
        {
            if (seconds <= 0f) return null;

            int msKey = Mathf.RoundToInt(seconds * 1000f);
            if (!_realtimeCache.TryGetValue(msKey, out WaitForSecondsRealtime instruction))
            {
                instruction = new WaitForSecondsRealtime(seconds);
                _realtimeCache[msKey] = instruction;
            }
            else
            {
                instruction.waitTime = seconds;
            }
            return instruction;
        }
    }
}
