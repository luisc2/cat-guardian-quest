// ═══════════════════════════════════════════════════════════════════════════
// PerformanceStressTest.cs — Automated 40-Voidling Performance Stress Test
// Follows automated-unit-testing and mobile-optimization skills.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace CatKeeper.Tests
{
    public static class PerformanceStressTest
    {
        [MenuItem("CatKeeper/Tests/Run Performance Stress Test (40 Voidlings)", false, 201)]
        public static void RunFromMenu()
        {
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
            Debug.Log("<color=cyan>  [CatKeeper QA] INICIANDO TESTE DE STRESS DE PERFORMANCE (40 VOIDLINGS)</color>");
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");

            try
            {
                Test_Performance_40Voidlings_Stress();
                Debug.Log("<color=green>  [CatKeeper QA] ✅ TESTE DE STRESS CONCLUÍDO COM SUCESSO! TAXA > 55 FPS</color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"  [CatKeeper QA] ❌ FALHA NO TESTE DE STRESS: {ex.Message}");
            }
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
        }

        [Test]
        public static void Test_Performance_40Voidlings_Stress()
        {
            const int VOIDLING_COUNT = 40;
            const int SIMULATED_FRAMES = 120;

            List<GameObject> spawnedVoidlings = new List<GameObject>(VOIDLING_COUNT);
            GameObject playerMock = new GameObject("PlayerMock_StressTest");
            playerMock.transform.position = Vector3.zero;

            try
            {
                // 1. Instantiate 40 simulated Voidlings around the arena
                for (int i = 0; i < VOIDLING_COUNT; i++)
                {
                    float angle = (i / (float)VOIDLING_COUNT) * Mathf.PI * 2f;
                    float radius = 12f + (i % 5) * 2f;
                    Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

                    GameObject voidling = new GameObject($"VoidlingMock_{i:D2}");
                    voidling.transform.position = pos;
                    var col = voidling.AddComponent<SphereCollider>();
                    col.radius = 0.5f;

                    spawnedVoidlings.Add(voidling);
                }

                // Pre-allocated non-alloc buffer for physics queries (Zero-GC)
                Collider[] overlapBuffer = new Collider[16];

                // Warm up simulation
                for (int i = 0; i < VOIDLING_COUNT; i++)
                {
                    Vector3 toPlayer = (playerMock.transform.position - spawnedVoidlings[i].transform.position).normalized;
                    spawnedVoidlings[i].transform.position += toPlayer * 0.05f;
                }

                // 2. Measure execution time across frames
                Stopwatch sw = Stopwatch.StartNew();

                for (int frame = 0; frame < SIMULATED_FRAMES; frame++)
                {
                    Vector3 playerPos = playerMock.transform.position;

                    for (int i = 0; i < VOIDLING_COUNT; i++)
                    {
                        GameObject voidling = spawnedVoidlings[i];
                        Vector3 currentPos = voidling.transform.position;

                        // AI steering vector to player
                        Vector3 dir = (playerPos - currentPos).normalized;

                        // Non-alloc physics neighbor avoidance query
                        int hits = Physics.OverlapSphereNonAlloc(currentPos, 1.2f, overlapBuffer);
                        Vector3 separation = Vector3.zero;
                        for (int h = 0; h < hits; h++)
                        {
                            if (overlapBuffer[h].gameObject != voidling)
                            {
                                separation += (currentPos - overlapBuffer[h].transform.position).normalized;
                            }
                        }

                        Vector3 moveStep = (dir * 0.7f + separation * 0.3f).normalized * 0.05f;
                        voidling.transform.position += moveStep;
                    }
                }

                sw.Stop();

                double totalMs = sw.Elapsed.TotalMilliseconds;
                double avgFrameTimeMs = totalMs / SIMULATED_FRAMES;
                double simulatedFps = 1000.0 / Math.Max(0.001, avgFrameTimeMs);

                Debug.Log($"[CatKeeper QA] 40 Voidlings Stress: {SIMULATED_FRAMES} frames em {totalMs:F2}ms | Média por frame: {avgFrameTimeMs:F3}ms | FPS Teórico: {simulatedFps:F1} FPS");

                // Assert that frame time allows smooth 55+ FPS (< 18.18ms per frame)
                Assert.Less(avgFrameTimeMs, 18.18, $"Frame time of {avgFrameTimeMs:F2}ms exceeds 18.18ms threshold (target > 55 FPS)!");
                Assert.Greater(simulatedFps, 55.0, $"Simulated FPS of {simulatedFps:F1} is below target 55 FPS!");
            }
            finally
            {
                foreach (var go in spawnedVoidlings)
                {
                    if (go != null) UnityEngine.Object.DestroyImmediate(go);
                }
                if (playerMock != null) UnityEngine.Object.DestroyImmediate(playerMock);
            }
        }
    }
}
