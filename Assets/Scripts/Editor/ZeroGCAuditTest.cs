// ═══════════════════════════════════════════════════════════════════════════
// ZeroGCAuditTest.cs — Automated Zero-GC Memory Leak Audit (1,000 Iterations)
// Follows memory-profiler-expert and mobile-optimization skills.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using CatKeeper.Combat;
using CatKeeper.Audio;
using Debug = UnityEngine.Debug;

namespace CatKeeper.Tests
{
    public static class ZeroGCAuditTest
    {
        [MenuItem("CatKeeper/Tests/Run Zero-GC Memory Leak Audit (1000 Iterations)", false, 202)]
        public static void RunFromMenu()
        {
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
            Debug.Log("<color=cyan>  [CatKeeper QA] INICIANDO AUDITORIA ZERO-GC (1.000 ITERAÇÕES DE COMBATE)</color>");
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");

            try
            {
                Test_ZeroGC_CombatLoop_Audit();
                Debug.Log("<color=green>  [CatKeeper QA] ✅ AUDITORIA ZERO-GC APROVADA! DELTA HEAP < 1 KB</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"  [CatKeeper QA] ❌ FALHA NA AUDITORIA ZERO-GC: {ex.Message}");
            }
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
        }

        [Test]
        public static void Test_ZeroGC_CombatLoop_Audit()
        {
            const int ITERATIONS = 1000;

            // Pre-warmed Zero-GC infrastructure
            ProceduralAudioSynthesizer.PrewarmAll();
            StringBuilder hudBuffer = new StringBuilder(64);
            MaterialPropertyBlock sharedBlock = new MaterialPropertyBlock();
            int flashId = Shader.PropertyToID("_EmissionColor");
            Color flashColor = Color.white;

            // 1. Initial cleanup and JIT warm-up to eliminate one-time static allocations
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            // Warm-up pass
            RunSingleIteration(hudBuffer, sharedBlock, flashId, flashColor, 0);

            // Force clean baseline
            long memStart = GC.GetTotalMemory(true);

            // 2. Execute 1,000 iterations of combat simulation
            for (int i = 0; i < ITERATIONS; i++)
            {
                RunSingleIteration(hudBuffer, sharedBlock, flashId, flashColor, i);
            }

            // Measure memory without forcing collection to see if any GC leak occurred
            long memEnd = GC.GetTotalMemory(false);
            long deltaBytes = memEnd - memStart;

            Debug.Log($"[CatKeeper QA] Zero-GC Audit: 1.000 iterações concluídas. Delta Heap: {deltaBytes} bytes (Limite máximo: 1024 bytes)");

            // Assert strictly less than 1,024 bytes (1 KB)
            Assert.Less(deltaBytes, 1024, $"Zero-GC Violation! Heap allocated {deltaBytes} bytes across 1,000 iterations (Limit: 1,024 bytes).");
        }

        private static void RunSingleIteration(StringBuilder sb, MaterialPropertyBlock mpb, int propId, Color color, int index)
        {
            // 1. Value-type Damage calculation (Zero-GC struct)
            Vector3 hitDir = Vector3.forward;
            DamageData damage = new DamageData(35f, hitDir, 5f, causesForceDrop: (index % 50 == 0));
            _ = damage.Amount + damage.KnockbackForce;

            // 2. Zero-alloc MaterialPropertyBlock property manipulation
            mpb.SetColor(propId, color);

            // 3. Zero-alloc StringBuilder HUD update
            sb.Clear();
            sb.Append("STABILITY: ");
            sb.Append(95);
            sb.Append('%');

            // 4. Zero-alloc cached procedural audio access
            AudioClip rifle = ProceduralAudioSynthesizer.GetBinaryRifleBlast();
            AudioClip orb = ProceduralAudioSynthesizer.GetEntropyOrbPickup();
            _ = rifle.length + orb.length;
        }
    }
}
