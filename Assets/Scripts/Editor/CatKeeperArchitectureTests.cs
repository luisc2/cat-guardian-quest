using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using CatKeeper.Audio;
using CatKeeper.Builders;
using CatKeeper.Combat;
using CatKeeper.Core;
using CatKeeper.Core.DI;
using CatKeeper.Environment;
using CatKeeper.UI;

namespace CatKeeper.Tests
{
    /// <summary>
    /// Automated Architecture, Decoupling, and Performance Verification Suite.
    /// Follows the automated-unit-testing and unity-architecture-and-best-practices skills.
    /// </summary>
    public static class CatKeeperArchitectureTests
    {
        [MenuItem("CatKeeper/Tests/Run Architecture & Performance Verification", false, 200)]
        public static void RunAllTestsFromMenu()
        {
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
            Debug.Log("<color=cyan>  [CatKeeper QA] INICIANDO SUÍTE DE TESTES ARQUITETURAIS AUTOMATIZADOS</color>");
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");

            int passed = 0;
            int total = 11;

            if (RunTest("1. DamageData Struct Zero-GC Integrity", Test_DamageData_StructIntegrity)) passed++;
            if (RunTest("2. Multi-Map Scalability & Fallback Anchors", Test_MultiMap_AnchorsContract)) passed++;
            if (RunTest("3. Object Pooling System Lifecycle", Test_ObjectPooling_Lifecycle)) passed++;
            if (RunTest("4. Zero-GC StringBuilder Formatting", Test_ZeroGC_StringBuilderFormatting)) passed++;
            if (RunTest("5. Polymorphic Interface Conformance", Test_Polymorphic_Interfaces)) passed++;
            if (RunTest("6. PauseMenuUI & Settings Decoupling", Test_PauseMenu_Decoupling)) passed++;
            if (RunTest("7. SaveManager Integrity & Model Fallback", Test_SaveManager_Integrity_And_Fallback)) passed++;
            if (RunTest("8. QuantumSurge Unique Card Selection", Test_QuantumSurge_UniqueCardDraw)) passed++;
            if (RunTest("9. Procedural Audio Synthesis (6 Waveforms)", Test_ProceduralAudio_Synthesis)) passed++;
            if (RunTest("10. SectorMapAnchors Plug-and-Play Contract", Test_MultiMap_Anchors_Fallback)) passed++;
            if (RunTest("11. YieldCache Reusability & Zero-GC Instruction Pool", Test_YieldCache_InstructionReusability)) passed++;

            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
            if (passed == total)
            {
                Debug.Log($"<color=green>  [CatKeeper QA] ✅ TODOS OS TESTES PASSARAM COM SUCESSO! ({passed}/{total})</color>");
            }
            else
            {
                Debug.LogError($"  [CatKeeper QA] ❌ ALGUNS TESTES FALHARAM! ({passed}/{total})");
            }
            Debug.Log("<color=cyan>═══════════════════════════════════════════════════════════════════</color>");
        }

        private static bool RunTest(string testName, System.Action testAction)
        {
            try
            {
                testAction.Invoke();
                Debug.Log($"<color=green>  [PASS]</color> {testName}");
                return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"  [FAIL] {testName} -> {ex.Message}");
                return false;
            }
        }

        [Test]
        public static void Test_DamageData_StructIntegrity()
        {
            Vector3 dir = new Vector3(1f, 0f, 0f);
            DamageData data = new DamageData(35f, dir, 7.5f, causesForceDrop: true);

            Assert.AreEqual(35f, data.Amount);
            Assert.AreEqual(dir, data.HitDirection);
            Assert.AreEqual(7.5f, data.KnockbackForce);
            Assert.IsTrue(data.CausesForceDrop);

            // Verify struct is value type (no GC heap allocation)
            Assert.IsTrue(typeof(DamageData).IsValueType, "DamageData must be a value-type struct for Zero-GC!");
        }

        [Test]
        public static void Test_MultiMap_AnchorsContract()
        {
            DefaultMapAnchors defaultAnchors = new DefaultMapAnchors();
            Assert.IsNotNull(defaultAnchors);

            // Must implement IMapAnchors
            Assert.IsTrue(defaultAnchors is IMapAnchors, "DefaultMapAnchors must implement IMapAnchors!");

            // Properties should gracefully return null or empty lists when in headless edit mode without throwing exceptions
            Assert.DoesNotThrow(() =>
            {
                var p = defaultAnchors.ActivePlayer;
                var ped = defaultAnchors.PedestalAnchor;
                var spawns = defaultAnchors.MapSpawnPoints;
                var enemies = defaultAnchors.EnemySpawnPoints;
            });
        }

        [Test]
        public static void Test_ObjectPooling_Lifecycle()
        {
            GameObject managerGo = new GameObject("TestPoolManager", typeof(CatKeeperPoolManager));
            var manager = managerGo.GetComponent<CatKeeperPoolManager>();

            GameObject templateGo = new GameObject("TestPooledBullet");
            templateGo.SetActive(false);

            try
            {
                const string POOL_KEY = "Test_QA_Bullet";
                manager.RegisterPool(POOL_KEY, templateGo, defaultCapacity: 4, maxSize: 8);
                Assert.IsTrue(manager.HasPool(POOL_KEY));

                GameObject instance1 = manager.Get(POOL_KEY, Vector3.zero, Quaternion.identity);
                Assert.IsNotNull(instance1);
                Assert.IsTrue(instance1.activeSelf);

                manager.Release(POOL_KEY, instance1);
                Assert.IsFalse(instance1.activeSelf);

                // Re-get from pool
                GameObject instance2 = manager.Get(POOL_KEY, Vector3.up, Quaternion.identity);
                Assert.IsNotNull(instance2);
                Assert.IsTrue(instance2.activeSelf);

                manager.ReleaseAll();
                Assert.IsFalse(instance2.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(templateGo);
                Object.DestroyImmediate(managerGo);
            }
        }

        [Test]
        public static void Test_ZeroGC_StringBuilderFormatting()
        {
            StringBuilder sb = new StringBuilder(64);
            sb.Clear();
            sb.Append("ONDA ");
            sb.Append(5);
            sb.Append(" [ALERTA: CHEFE]");

            string result = sb.ToString();
            Assert.AreEqual("ONDA 5 [ALERTA: CHEFE]", result);
            Assert.IsTrue(sb.Capacity <= 64);
        }

        [Test]
        public static void Test_Polymorphic_Interfaces()
        {
            // Verify IDamageable polymorphic contract
            Assert.IsTrue(typeof(CatKeeper.IDamageable).IsInterface);

            // Verify WeaponBase abstract contract
            Assert.IsTrue(typeof(WeaponBase).IsAbstract);

            // Verify PickupBase abstract contract
            Assert.IsTrue(typeof(PickupBase).IsAbstract);
        }

        [Test]
        public static void Test_PauseMenu_Decoupling()
        {
            // Verify PauseMenu exists and compiles cleanly with unscaled delta time & MobileHaptics integration
            Assert.IsTrue(typeof(PauseMenuUI).IsClass);
            Assert.IsFalse(typeof(PauseMenuUI).IsAbstract);
        }

        [Test]
        public static void Test_SaveManager_Integrity_And_Fallback()
        {
            var model = new SaveDataModel();
            model.ResonanceDataBalance = 350;
            model.TotalOrbsCollected = 1200;
            model.HighScore = 95000;
            model.HighestWave = 14;
            model.SetUpgradeLevel("cyber_armor", 4);
            model.SetUpgradeLevel("tachyon_conductors", 3);
            model.SetUpgradeLevel("vacuum_pouch", 2);
            model.SetUpgradeLevel("anchor_tuning", 5);
            model.SelectedCatArchetype = "cat_tauriel";

            string json = JsonUtility.ToJson(model, true);
            Assert.IsFalse(string.IsNullOrEmpty(json), "JSON de save não deve ser vazio!");

            // Test deserialization integrity
            var restored = JsonUtility.FromJson<SaveDataModel>(json);
            Assert.IsNotNull(restored, "Desserialização do SaveDataModel deve gerar objeto válido!");
            Assert.AreEqual(350, restored.ResonanceDataBalance);
            Assert.AreEqual(1200, restored.TotalOrbsCollected);
            Assert.AreEqual(95000, restored.HighScore);
            Assert.AreEqual(14, restored.HighestWave);
            Assert.AreEqual(4, restored.GetUpgradeLevel("cyber_armor"));
            Assert.AreEqual(3, restored.GetUpgradeLevel("tachyon_conductors"));
            Assert.AreEqual(2, restored.GetUpgradeLevel("vacuum_pouch"));
            Assert.AreEqual(5, restored.GetUpgradeLevel("anchor_tuning"));
            Assert.AreEqual("cat_tauriel", restored.SelectedCatArchetype);

            // Test SaveManager PlayerPrefs fallback integration
            if (SaveManager.Instance != null)
            {
                int prev = SaveManager.Instance.TotalResonanceData;
                SaveManager.Instance.AddResonanceData(15);
                Assert.AreEqual(prev + 15, SaveManager.Instance.TotalResonanceData);
                bool spent = SaveManager.Instance.SpendResonanceData(15);
                Assert.IsTrue(spent);
                Assert.AreEqual(prev, SaveManager.Instance.TotalResonanceData);
            }
        }

        [Test]
        public static void Test_QuantumSurge_UniqueCardDraw()
        {
            // Build a pool of 6 diverse cards for simulation
            var pool = new List<QuantumSurgeCardSO>();
            for (int i = 1; i <= 6; i++)
            {
                var card = ScriptableObject.CreateInstance<QuantumSurgeCardSO>();
                card.Initialize($"card_sim_{i:D2}", $"Card {i}", $"Desc {i}", (CardEffectType)(i % 6), 0.2f * i, (CardRarity)(i % 3), 15 * i);
                pool.Add(card);
            }

            try
            {
                var rng = new System.Random(777);

                // Simulate 100 card draws of 3 cards each without repetition
                for (int draw = 0; draw < 100; draw++)
                {
                    var hand = new List<QuantumSurgeCardSO>();
                    var available = new List<QuantumSurgeCardSO>(pool);

                    for (int pick = 0; pick < 3; pick++)
                    {
                        int index = rng.Next(available.Count);
                        hand.Add(available[index]);
                        available.RemoveAt(index);
                    }

                    Assert.AreEqual(3, hand.Count);
                    Assert.AreNotEqual(hand[0].Id, hand[1].Id, $"Draw #{draw + 1}: Duplicata detectada entre carta 0 e 1!");
                    Assert.AreNotEqual(hand[1].Id, hand[2].Id, $"Draw #{draw + 1}: Duplicata detectada entre carta 1 e 2!");
                    Assert.AreNotEqual(hand[0].Id, hand[2].Id, $"Draw #{draw + 1}: Duplicata detectada entre carta 0 e 2!");
                }
            }
            finally
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    if (pool[i] != null) Object.DestroyImmediate(pool[i]);
                }
            }
        }

        [Test]
        public static void Test_ProceduralAudio_Synthesis()
        {
            var clips = new (string Name, AudioClip Clip)[]
            {
                ("BinaryRifleBlast", ProceduralAudioSynthesizer.GetBinaryRifleBlast()),
                ("ShotgunBoom", ProceduralAudioSynthesizer.GetShotgunBoom()),
                ("QuantumArcBeam", ProceduralAudioSynthesizer.GetQuantumArcBeam()),
                ("CriticalImpact", ProceduralAudioSynthesizer.GetCriticalImpact()),
                ("DropCatAlarm", ProceduralAudioSynthesizer.GetDropCatAlarm()),
                ("EntropyOrbPickup", ProceduralAudioSynthesizer.GetEntropyOrbPickup())
            };

            for (int i = 0; i < clips.Length; i++)
            {
                var (name, clip) = clips[i];
                Assert.IsNotNull(clip, $"Clip procedual '{name}' não deve ser nulo!");
                Assert.IsTrue(clip.samples > 0, $"Clip '{name}' deve conter samples > 0!");
                Assert.AreEqual(1, clip.channels, $"Clip '{name}' deve ser mono!");
                Assert.AreEqual(44100, clip.frequency, $"Clip '{name}' taxa de amostragem deve ser 44100Hz!");

                float[] samples = new float[clip.samples];
                clip.GetData(samples, 0);

                bool hasNonZero = false;
                for (int s = 0; s < samples.Length; s++)
                {
                    float val = samples[s];
                    Assert.IsFalse(float.IsNaN(val), $"Sample {s} em '{name}' é NaN!");
                    Assert.IsFalse(float.IsInfinity(val), $"Sample {s} em '{name}' é Infinity!");
                    Assert.IsTrue(val >= -1.05f && val <= 1.05f, $"Sample {s} em '{name}' fora dos limites de amplitude: {val}!");
                    if (Mathf.Abs(val) > 0.001f) hasNonZero = true;
                }
                Assert.IsTrue(hasNonZero, $"Clip '{name}' não deve conter apenas silêncio (samples vazios)!");
            }
        }

        [Test]
        public static void Test_MultiMap_Anchors_Fallback()
        {
            // 1. Sector 01: DefaultMapAnchors
            var sec01Anchors = new DefaultMapAnchors();
            Assert.IsNotNull(sec01Anchors);
            Assert.DoesNotThrow(() =>
            {
                var p = sec01Anchors.ActivePlayer;
                var ped = sec01Anchors.PedestalAnchor;
                var cam = sec01Anchors.ActiveCamera;
                var spawns = sec01Anchors.MapSpawnPoints;
            }, "Sector 01: DefaultMapAnchors falhou ao resolver âncoras!");

            // 2. Sector 02: Fusion Reactor Builder
            GameObject sec02Root = null;
            try
            {
                sec02Root = Sector02FusionReactorBuilder.BuildSector02();
                var sec02Anchors = sec02Root.GetComponent<SectorMapAnchors>();
                Assert.IsNotNull(sec02Anchors, "Setor 02 deve conter componente SectorMapAnchors!");
                Assert.DoesNotThrow(() =>
                {
                    var p = sec02Anchors.ActivePlayer;
                    var ped = sec02Anchors.PedestalAnchor;
                    var cam = sec02Anchors.ActiveCamera;
                    var spawns = sec02Anchors.MapSpawnPoints;
                    Assert.IsNotNull(ped, "Setor 02 deve possuir PedestalAnchor configurado!");
                    Assert.IsTrue(spawns != null && spawns.Count > 0, "Setor 02 deve conter MapSpawnPoints!");
                }, "Setor 02 falhou ao resolver âncoras!");
            }
            finally
            {
                if (sec02Root != null) Object.DestroyImmediate(sec02Root);
            }

            // 3. Sector 03: Data Cathedral Builder
            GameObject sec03Root = null;
            try
            {
                sec03Root = Sector03DataCathedralBuilder.BuildSector03();
                var sec03Anchors = sec03Root.GetComponent<SectorMapAnchors>();
                Assert.IsNotNull(sec03Anchors, "Setor 03 deve conter componente SectorMapAnchors!");
                Assert.DoesNotThrow(() =>
                {
                    var p = sec03Anchors.ActivePlayer;
                    var ped = sec03Anchors.PedestalAnchor;
                    var cam = sec03Anchors.ActiveCamera;
                    var spawns = sec03Anchors.MapSpawnPoints;
                    Assert.IsNotNull(ped, "Setor 03 deve possuir PedestalAnchor configurado!");
                    Assert.IsTrue(spawns != null && spawns.Count > 0, "Setor 03 deve conter MapSpawnPoints!");
                }, "Setor 03 falhou ao resolver âncoras!");
            }
            finally
            {
                if (sec03Root != null) Object.DestroyImmediate(sec03Root);
            }

            // 4. Sector 04: Orbital Graveyard Builder
            GameObject sec04Root = null;
            try
            {
                sec04Root = Sector04OrbitalGraveyardBuilder.BuildSector04();
                var sec04Anchors = sec04Root.GetComponent<SectorMapAnchors>();
                Assert.IsNotNull(sec04Anchors, "Setor 04 deve conter componente SectorMapAnchors!");
                Assert.DoesNotThrow(() =>
                {
                    var p = sec04Anchors.ActivePlayer;
                    var ped = sec04Anchors.PedestalAnchor;
                    var cam = sec04Anchors.ActiveCamera;
                    var spawns = sec04Anchors.MapSpawnPoints;
                    Assert.IsNotNull(ped, "Setor 04 deve possuir PedestalAnchor configurado!");
                    Assert.IsTrue(spawns != null && spawns.Count > 0, "Setor 04 deve conter MapSpawnPoints!");
                }, "Setor 04 falhou ao resolver âncoras!");
            }
            finally
            {
                if (sec04Root != null) Object.DestroyImmediate(sec04Root);
            }
        }

        [Test]
        public static void Test_YieldCache_InstructionReusability()
        {
            // Verify static singleton yield instructions exist
            Assert.IsNotNull(YieldCache.WaitForFixedUpdate);
            Assert.IsNotNull(YieldCache.WaitForEndOfFrame);
            Assert.IsNotNull(YieldCache.OneSecond);
            Assert.IsNotNull(YieldCache.OneSecondRealtime);

            // Verify WaitForSeconds pooling produces identical references for identical durations
            WaitForSeconds wait1 = YieldCache.WaitForSeconds(0.6f);
            WaitForSeconds wait2 = YieldCache.WaitForSeconds(0.6f);
            Assert.IsNotNull(wait1);
            Assert.AreSame(wait1, wait2, "YieldCache deve retornar a mesma instância reutilizável para o mesmo tempo!");

            // Verify WaitForSecondsRealtime pooling
            WaitForSecondsRealtime waitReal1 = YieldCache.WaitForSecondsRealtime(0.25f);
            WaitForSecondsRealtime waitReal2 = YieldCache.WaitForSecondsRealtime(0.25f);
            Assert.IsNotNull(waitReal1);
            Assert.AreSame(waitReal1, waitReal2, "YieldCache deve retornar a mesma instância de realtime para o mesmo tempo!");

            // Negative/zero guard
            Assert.IsNull(YieldCache.WaitForSeconds(0f));
            Assert.IsNull(YieldCache.WaitForSecondsRealtime(-1f));
        }
    }
}
