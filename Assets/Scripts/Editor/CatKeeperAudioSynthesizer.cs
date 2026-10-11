using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatKeeper.Editor
{
    /// <summary>
    /// Procedural audio synthesizer for CatKeeper.
    /// Generates 16-bit 44.1kHz mono WAV files with retro sci-fi / cyberpunk aesthetics.
    /// Accessible via menu: Tools > CatKeeper > Generate All SFX Clips.
    /// </summary>
    public static class CatKeeperAudioSynthesizer
    {
        private const int SAMPLE_RATE = 44100;
        private const string AUDIO_DIR = "Assets/Audio/SFX";

        [MenuItem("Tools/CatKeeper/Generate All SFX Clips")]
        public static void GenerateAllSFX()
        {
            string absoluteDir = Path.Combine(Application.dataPath, "Audio", "SFX");
            if (!Directory.Exists(absoluteDir))
            {
                Directory.CreateDirectory(absoluteDir);
            }

            GenerateLaserFire(Path.Combine(absoluteDir, "sfx_laser_fire.wav"));
            GenerateLaserHit(Path.Combine(absoluteDir, "sfx_laser_hit.wav"));
            GenerateReloadStart(Path.Combine(absoluteDir, "sfx_reload_start.wav"));
            GenerateReloadFinish(Path.Combine(absoluteDir, "sfx_reload_finish.wav"));
            GenerateCatHappy(Path.Combine(absoluteDir, "sfx_cat_meow_happy.wav"));
            GenerateCatDistress(Path.Combine(absoluteDir, "sfx_cat_meow_distress.wav"));
            GenerateFuryActivate(Path.Combine(absoluteDir, "sfx_fury_activate.wav"));
            GenerateEnemyExplode(Path.Combine(absoluteDir, "sfx_enemy_explode.wav"));
            GenerateFragmentPickup(Path.Combine(absoluteDir, "sfx_fragment_pickup.wav"));
            GenerateShopPurchase(Path.Combine(absoluteDir, "sfx_shop_purchase.wav"));
            GenerateShopFail(Path.Combine(absoluteDir, "sfx_shop_fail.wav"));
            GenerateWaveHorn(Path.Combine(absoluteDir, "sfx_wave_horn.wav"));

            // ── New Tactical & Ability SFX ───────────────────────────────────
            GenerateEmpBlast(Path.Combine(absoluteDir, "sfx_emp_blast.wav"));
            GenerateDashPhase(Path.Combine(absoluteDir, "sfx_dash_phase.wav"));
            GenerateSlowField(Path.Combine(absoluteDir, "sfx_slow_field.wav"));
            GenerateTitanSlam(Path.Combine(absoluteDir, "sfx_titan_slam.wav"));
            GenerateTelegraphWarning(Path.Combine(absoluteDir, "sfx_telegraph_warning.wav"));
            GenerateCritImpact(Path.Combine(absoluteDir, "sfx_crit_impact.wav"));
            GenerateWolfGrowl(Path.Combine(absoluteDir, "sfx_wolf_growl.wav"));
            GenerateWaveClear(Path.Combine(absoluteDir, "sfx_wave_clear.wav"));
            GenerateCountdownTick(Path.Combine(absoluteDir, "sfx_countdown_tick.wav"));

            // ── Arsenal & Shield SFX ─────────────────────────────────────────
            GenerateShotgunFire(Path.Combine(absoluteDir, "sfx_shotgun_fire.wav"));
            GenerateArcFire(Path.Combine(absoluteDir, "sfx_arc_fire.wav"));
            GenerateArcChain(Path.Combine(absoluteDir, "sfx_arc_chain.wav"));
            GenerateAegisActivate(Path.Combine(absoluteDir, "sfx_aegis_activate.wav"));
            GenerateAegisDeflect(Path.Combine(absoluteDir, "sfx_aegis_deflect.wav"));
            GenerateAegisBreak(Path.Combine(absoluteDir, "sfx_aegis_break.wav"));

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[CatKeeperAudioSynthesizer] Successfully generated 27 WAV SFX in {AUDIO_DIR}/");
        }

        // ── 1. Laser Fire (0.13s) ─────────────────────────────────────────────
        private static void GenerateLaserFire(string path)
        {
            float duration = 0.13f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float progress = t / duration;

                // Frequency drops rapidly from 980Hz down to 180Hz
                float freq = Mathf.Lerp(980f, 180f, Mathf.Pow(progress, 0.45f));
                float phase = 2f * Mathf.PI * freq * t;

                // Sine + slight triangle bite
                float s = Mathf.Sin(phase) * 0.75f + (Mathf.PingPong(phase / Mathf.PI, 1f) - 0.5f) * 0.25f;

                // Envelope: immediate attack, exponential decay
                float env = Mathf.Exp(-7f * progress);
                samples[i] = s * env * 0.9f;
            }

            WriteWav(path, samples);
        }

        // ── 2. Laser Hit (0.08s) ──────────────────────────────────────────────
        private static void GenerateLaserHit(string path)
        {
            float duration = 0.08f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            System.Random rand = new System.Random(42);

            for (int i = 0; i < numSamples; i++)
            {
                float progress = (float)i / numSamples;
                float noise = ((float)rand.NextDouble() * 2f - 1f) * 0.6f;
                float tone = Mathf.Sin(2f * Mathf.PI * 450f * ((float)i / SAMPLE_RATE)) * 0.4f;

                float env = (1f - progress) * (1f - progress);
                samples[i] = (noise + tone) * env * 0.85f;
            }

            WriteWav(path, samples);
        }

        // ── 3. Reload Start (0.26s) ───────────────────────────────────────────
        private static void GenerateReloadStart(string path)
        {
            float duration = 0.26f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            System.Random rand = new System.Random(101);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float s = 0f;

                // Click 1 at t ~ 0.03s
                if (t >= 0.02f && t < 0.06f)
                {
                    float clickT = (t - 0.02f) / 0.04f;
                    s += ((float)rand.NextDouble() * 2f - 1f) * Mathf.Sin(clickT * Mathf.PI) * 0.7f;
                }

                // Smooth mechanical pitch slide (320Hz to 620Hz) between 0.08s and 0.22s
                if (t >= 0.08f && t < 0.22f)
                {
                    float slideT = (t - 0.08f) / 0.14f;
                    float freq = Mathf.Lerp(320f, 620f, slideT);
                    float env = Mathf.Sin(slideT * Mathf.PI);
                    s += Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.5f;
                }

                samples[i] = Mathf.Clamp(s, -1f, 1f);
            }

            WriteWav(path, samples);
        }

        // ── 4. Reload Finish (0.24s) ──────────────────────────────────────────
        private static void GenerateReloadFinish(string path)
        {
            float duration = 0.24f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            System.Random rand = new System.Random(202);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float s = 0f;

                // Latch click at t ~ 0.02s
                if (t >= 0.01f && t < 0.08f)
                {
                    float clickT = (t - 0.01f) / 0.07f;
                    s += ((float)rand.NextDouble() * 2f - 1f) * Mathf.Exp(-clickT * 10f) * 0.8f;
                }

                // Confirmation high-tech beep (1046.5Hz) from 0.07s
                if (t >= 0.07f)
                {
                    float beepT = (t - 0.07f) / (duration - 0.07f);
                    float tone = Mathf.Sin(2f * Mathf.PI * 1046.5f * t);
                    s += tone * Mathf.Exp(-beepT * 8f) * 0.6f;
                }

                samples[i] = Mathf.Clamp(s, -1f, 1f);
            }

            WriteWav(path, samples);
        }

        // ── 5. Cat Happy Meow (0.44s) ─────────────────────────────────────────
        private static void GenerateCatHappy(string path)
        {
            float duration = 0.44f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Frequency curve: 560Hz -> 860Hz peak at p=0.4 -> 680Hz
                float baseFreq = p < 0.4f
                    ? Mathf.Lerp(560f, 860f, p / 0.4f)
                    : Mathf.Lerp(860f, 680f, (p - 0.4f) / 0.6f);

                // Gentle vibrato at 6.5 Hz
                float vibrato = Mathf.Sin(2f * Mathf.PI * 6.5f * t) * 22f;
                float freq = baseFreq + vibrato;

                float phase = 2f * Mathf.PI * freq * t;
                // Add soft 2nd harmonic (warmth)
                float s = Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2f) * 0.25f;

                // Bell-shaped ADSR envelope
                float env = Mathf.Sin(p * Mathf.PI);
                samples[i] = s * env * 0.85f;
            }

            WriteWav(path, samples);
        }

        // ── 6. Cat Distress Meow (0.36s) ──────────────────────────────────────
        private static void GenerateCatDistress(string path)
        {
            float duration = 0.36f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Higher, sharper, dropping pitch: 1050Hz -> 760Hz
                float baseFreq = Mathf.Lerp(1050f, 760f, Mathf.Pow(p, 0.7f));

                // Urgent tremble vibrato at 14 Hz
                float vibrato = Mathf.Sin(2f * Mathf.PI * 14f * t) * 45f;
                float freq = baseFreq + vibrato;

                float phase = 2f * Mathf.PI * freq * t;
                float s = Mathf.Sin(phase) * 0.65f + Mathf.Sin(phase * 2f) * 0.3f;

                // Fast attack, trembling decay
                float attack = Mathf.Clamp01(p / 0.05f);
                float decay = Mathf.Exp(-4f * p);
                samples[i] = s * attack * decay * 0.9f;
            }

            WriteWav(path, samples);
        }

        // ── 7. Fury Activate (0.72s) ──────────────────────────────────────────
        private static void GenerateFuryActivate(string path)
        {
            float duration = 0.72f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Sub-bass sweep: 60Hz up to 260Hz
                float subFreq = Mathf.Lerp(60f, 260f, Mathf.Pow(p, 2f));
                float sub = Mathf.Sin(2f * Mathf.PI * subFreq * t) * 0.6f;

                // Synth saw riser (120Hz to 520Hz)
                float sawFreq = Mathf.Lerp(120f, 520f, Mathf.Pow(p, 1.5f));
                float sawPhase = (sawFreq * t) % 1f;
                float saw = (sawPhase * 2f - 1f) * 0.35f;

                // Volume crescendo with hard release
                float env = Mathf.Pow(p, 0.8f);
                if (p > 0.85f) env *= (1f - (p - 0.85f) / 0.15f);

                samples[i] = Mathf.Clamp((sub + saw) * env, -1f, 1f) * 0.95f;
            }

            WriteWav(path, samples);
        }

        // ── 8. Enemy Explode (0.42s) ──────────────────────────────────────────
        private static void GenerateEnemyExplode(string path)
        {
            float duration = 0.42f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            System.Random rand = new System.Random(303);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Sub boom dropping from 90Hz to 32Hz
                float subFreq = Mathf.Lerp(90f, 32f, p);
                float sub = Mathf.Sin(2f * Mathf.PI * subFreq * t) * 0.65f;

                // Disintegrating white noise burst
                float noise = ((float)rand.NextDouble() * 2f - 1f) * 0.45f;

                float env = Mathf.Exp(-6f * p);
                samples[i] = Mathf.Clamp((sub + noise) * env, -1f, 1f) * 0.9f;
            }

            WriteWav(path, samples);
        }

        // ── 9. Fragment Pickup (0.26s) ────────────────────────────────────────
        private static void GenerateFragmentPickup(string path)
        {
            float duration = 0.26f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            // 3-note ascending arpeggio: C6 (1046.5Hz), E6 (1318.5Hz), G6 (1568.0Hz)
            float[] noteFreqs = { 1046.5f, 1318.5f, 1568.0f };
            float noteDelay = 0.055f;

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float s = 0f;

                for (int n = 0; n < noteFreqs.Length; n++)
                {
                    float noteStart = n * noteDelay;
                    if (t >= noteStart)
                    {
                        float noteT = t - noteStart;
                        float env = Mathf.Exp(-14f * noteT);
                        s += Mathf.Sin(2f * Mathf.PI * noteFreqs[n] * noteT) * env * 0.4f;
                    }
                }

                samples[i] = Mathf.Clamp(s, -1f, 1f);
            }

            WriteWav(path, samples);
        }

        // ── 10. Shop Purchase (0.34s) ─────────────────────────────────────────
        private static void GenerateShopPurchase(string path)
        {
            float duration = 0.34f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            // 2-tone melodic confirmation: E5 (659.25Hz) -> A5 (880.0Hz)
            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float s = 0f;

                if (t < 0.12f)
                {
                    float p = t / 0.12f;
                    s = Mathf.Sin(2f * Mathf.PI * 659.25f * t) * Mathf.Sin(p * Mathf.PI) * 0.6f;
                }
                else
                {
                    float p = (t - 0.12f) / (duration - 0.12f);
                    float tone = Mathf.Sin(2f * Mathf.PI * 880f * t);
                    float harmonic = Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.25f;
                    s = (tone + harmonic) * Mathf.Exp(-6f * p) * 0.7f;
                }

                samples[i] = Mathf.Clamp(s, -1f, 1f);
            }

            WriteWav(path, samples);
        }

        // ── 11. Shop Fail (0.22s) ─────────────────────────────────────────────
        private static void GenerateShopFail(string path)
        {
            float duration = 0.22f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            // Low double blip: 160Hz
            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float s = 0f;

                bool blip1 = (t >= 0.01f && t < 0.08f);
                bool blip2 = (t >= 0.11f && t < 0.18f);

                if (blip1 || blip2)
                {
                    float tone = Mathf.Sin(2f * Mathf.PI * 160f * t);
                    s = tone * 0.5f;
                }

                samples[i] = Mathf.Clamp(s, -1f, 1f);
            }

            WriteWav(path, samples);
        }

        // ── 12. Wave Horn (0.68s) ─────────────────────────────────────────────
        private static void GenerateWaveHorn(string path)
        {
            float duration = 0.68f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            // Cyber brass horn: detuned saw waves at 220Hz and 223Hz
            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                float saw1 = ((220f * t) % 1f) * 2f - 1f;
                float saw2 = ((223f * t) % 1f) * 2f - 1f;
                float sub = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.5f;

                // Swell envelope: attack in 0.1s, sustain, fade out at end
                float env;
                if (p < 0.15f) env = p / 0.15f;
                else if (p > 0.75f) env = 1f - (p - 0.75f) / 0.25f;
                else env = 1f;

                samples[i] = Mathf.Clamp((saw1 * 0.35f + saw2 * 0.35f + sub) * env, -1f, 1f) * 0.85f;
            }

            WriteWav(path, samples);
        }

        // ── 13. EMP Shockwave (0.55s) ──────────────────────────────────────────
        private static void GenerateEmpBlast(string path)
        {
            float duration = 0.55f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            var rand = new System.Random(777);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Sub-bass sweep downwards from 160Hz to 38Hz
                float freq = Mathf.Lerp(160f, 38f, Mathf.Pow(p, 0.4f));
                float sub = Mathf.Sin(2f * Mathf.PI * freq * t);

                // Initial electric noise discharge in the first 0.18s
                float noise = ((float)rand.NextDouble() * 2f - 1f) * Mathf.Max(0f, 1f - p * 5f);
                float ringMod = Mathf.Sin(2f * Mathf.PI * 440f * t) * noise * 0.4f;

                // Envelope: immediate punch, long smooth decay
                float env = Mathf.Exp(-5.5f * p);
                samples[i] = Mathf.Clamp((sub * 0.75f + noise * 0.35f + ringMod) * env, -1f, 1f) * 0.95f;
            }

            WriteWav(path, samples);
        }

        // ── 14. Dash Phase (0.24s) ────────────────────────────────────────────
        private static void GenerateDashPhase(string path)
        {
            float duration = 0.24f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Swoop up then down
                float freq = 350f + Mathf.Sin(p * Mathf.PI) * 1400f;
                float phase = 2f * Mathf.PI * freq * t;
                float s = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 1.5f + p * 4f) * 0.4f;

                // Bell-shaped envelope
                float env = Mathf.Sin(p * Mathf.PI);
                samples[i] = s * env * 0.85f;
            }

            WriteWav(path, samples);
        }

        // ── 15. Slow Field / Gravitational Hum (0.65s) ────────────────────────
        private static void GenerateSlowField(string path)
        {
            float duration = 0.65f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Pulsing low hum with harmonics
                float tremolo = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 8f * t);
                float fundamental = Mathf.Sin(2f * Mathf.PI * 72f * t) * tremolo;
                float harmonic = Mathf.Sin(2f * Mathf.PI * 144f * t + 0.5f) * 0.35f;
                float shimmer = Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.15f * (1f - p);

                float env = Mathf.Sin(p * Mathf.PI);
                samples[i] = (fundamental + harmonic + shimmer) * env * 0.8f;
            }

            WriteWav(path, samples);
        }

        // ── 16. Titan Slam (0.50s) ────────────────────────────────────────────
        private static void GenerateTitanSlam(string path)
        {
            float duration = 0.50f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            var rand = new System.Random(888);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Heavy sub-bass thud (70Hz decaying to 30Hz)
                float freq = Mathf.Lerp(70f, 30f, p);
                float sub = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.8f;

                // Crunchy grit burst
                float grit = ((float)rand.NextDouble() * 2f - 1f) * Mathf.Max(0f, 1f - p * 4f) * 0.5f;

                float env = Mathf.Exp(-6f * p);
                samples[i] = Mathf.Clamp((sub + grit) * env, -1f, 1f) * 0.98f;
            }

            WriteWav(path, samples);
        }

        // ── 17. Telegraph Warning (0.24s) ─────────────────────────────────────
        private static void GenerateTelegraphWarning(string path)
        {
            float duration = 0.24f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Dual ping: beep 1 at 1200Hz, beep 2 at 1650Hz
                float tone;
                if (p < 0.45f)
                {
                    tone = Mathf.Sin(2f * Mathf.PI * 1200f * t);
                }
                else if (p > 0.55f)
                {
                    tone = Mathf.Sin(2f * Mathf.PI * 1650f * t);
                }
                else
                {
                    tone = 0f; // tiny silence gap between beeps
                }

                // Add slight square bite
                tone = Mathf.Clamp(tone * 1.3f, -1f, 1f);
                float env = 0.8f * (1f - p * 0.5f);
                samples[i] = tone * env;
            }

            WriteWav(path, samples);
        }

        // ── 18. Crit Impact (0.16s) ───────────────────────────────────────────
        private static void GenerateCritImpact(string path)
        {
            float duration = 0.16f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            var rand = new System.Random(999);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // High pitch metallic chime + punchy burst
                float chime = Mathf.Sin(2f * Mathf.PI * 2200f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 3300f * t) * 0.3f;
                float noise = ((float)rand.NextDouble() * 2f - 1f) * 0.4f;

                float env = Mathf.Exp(-12f * p);
                samples[i] = (chime + noise) * env * 0.9f;
            }

            WriteWav(path, samples);
        }

        // ── 19. Wolf Growl (0.38s) ────────────────────────────────────────────
        private static void GenerateWolfGrowl(string path)
        {
            float duration = 0.38f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Guttural saw wave with pitch modulation
                float vibrato = 1f + 0.15f * Mathf.Sin(2f * Mathf.PI * 18f * t);
                float freq = (145f + 40f * Mathf.Sin(p * Mathf.PI)) * vibrato;
                float saw = ((freq * t) % 1f) * 2f - 1f;

                float env = Mathf.Sin(p * Mathf.PI);
                samples[i] = saw * env * 0.75f;
            }

            WriteWav(path, samples);
        }

        // ── 20. Wave Clear (0.60s) ────────────────────────────────────────────
        private static void GenerateWaveClear(string path)
        {
            float duration = 0.60f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            // Rising 4-tone crystal chord: C5 (523), E5 (659), G5 (784), C6 (1046)
            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float toneDuration = duration / freqs.Length;

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                int toneIdx = Mathf.Clamp((int)(t / toneDuration), 0, freqs.Length - 1);
                float localT = t - toneIdx * toneDuration;
                float localP = localT / toneDuration;

                float s = Mathf.Sin(2f * Mathf.PI * freqs[toneIdx] * t) * 0.7f +
                          Mathf.Sin(2f * Mathf.PI * freqs[toneIdx] * 2f * t) * 0.25f;

                float env = Mathf.Sin(localP * Mathf.PI) * (1f - (float)toneIdx * 0.1f);
                samples[i] = s * env * 0.85f;
            }

            WriteWav(path, samples);
        }

        // ── 21. Countdown Tick (0.06s) ────────────────────────────────────────
        private static void GenerateCountdownTick(string path)
        {
            float duration = 0.06f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                float s = Mathf.Sin(2f * Mathf.PI * 960f * t);
                float env = (1f - p) * (1f - p);
                samples[i] = s * env * 0.7f;
            }

            WriteWav(path, samples);
        }

        // ── 22. Shotgun Blast (0.28s) ─────────────────────────────────────────
        private static void GenerateShotgunFire(string path)
        {
            float duration = 0.28f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            var rand = new System.Random(777);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Sub-bass heavy thump: 140Hz sliding down to 42Hz
                float bassFreq = Mathf.Lerp(140f, 42f, Mathf.Pow(p, 0.4f));
                float bass = Mathf.Sin(2f * Mathf.PI * bassFreq * t);

                // Fiery white noise burst + crunchy distortion
                float noise = ((float)rand.NextDouble() * 2f - 1f);
                float crackle = ((float)rand.NextDouble() * 2f - 1f) * Mathf.Sin(2f * Mathf.PI * 400f * t);

                // Mixed explosive signal
                float raw = bass * 0.6f + noise * 0.45f + crackle * 0.25f;
                // Soft saturation clamp
                float saturated = Mathf.Clamp(raw * 1.5f, -1f, 1f);

                // Sharp punchy envelope with exponential decay
                float env = Mathf.Exp(-9.5f * p);
                samples[i] = saturated * env * 0.95f;
            }

            WriteWav(path, samples);
        }

        // ── 23. Quantum Arc Fire (0.18s) ──────────────────────────────────────
        private static void GenerateArcFire(string path)
        {
            float duration = 0.18f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            var rand = new System.Random(888);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // High-voltage FM electrical discharge: Carrier 720Hz, Modulator 125Hz
                float mod = Mathf.Sin(2f * Mathf.PI * 125f * t) * 3.2f;
                float carrier = Mathf.Sin(2f * Mathf.PI * (720f + mod * 120f) * t);

                // Electrical buzz / spark noise
                float spark = ((float)rand.NextDouble() * 2f - 1f) * (Mathf.Sin(2f * Mathf.PI * 60f * t) > 0f ? 0.35f : 0.05f);

                float signal = carrier * 0.7f + spark * 0.3f;
                float env = Mathf.Exp(-8f * p);
                samples[i] = Mathf.Clamp(signal * env * 0.9f, -1f, 1f);
            }

            WriteWav(path, samples);
        }

        // ── 24. Quantum Arc Chain Snap (0.12s) ────────────────────────────────
        private static void GenerateArcChain(string path)
        {
            float duration = 0.12f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            var rand = new System.Random(999);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Fast lightning dive: 1600Hz down to 450Hz
                float freq = Mathf.Lerp(1600f, 450f, Mathf.Pow(p, 0.35f));
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
                float crackle = ((float)rand.NextDouble() * 2f - 1f) * 0.3f;

                float env = Mathf.Exp(-14f * p);
                samples[i] = (wave + crackle) * env * 0.85f;
            }

            WriteWav(path, samples);
        }

        // ── 25. Temporal Aegis Activate (0.45s) ────────────────────────────────
        private static void GenerateAegisActivate(string path)
        {
            float duration = 0.45f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Ascending triple-harmonic chord (280Hz, 560Hz, 840Hz) with smooth frequency glide
                float f1 = Mathf.Lerp(240f, 480f, Mathf.SmoothStep(0f, 1f, p));
                float f2 = f1 * 2f;
                float f3 = f1 * 3f;

                float s = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.45f +
                          Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.30f +
                          Mathf.Sin(2f * Mathf.PI * f3 * t) * 0.15f;

                // Smooth bell-shaped envelope with shimmering tail
                float env = Mathf.Sin(p * Mathf.PI) * (1f - p * 0.3f);
                samples[i] = s * env * 0.9f;
            }

            WriteWav(path, samples);
        }

        // ── 26. Temporal Aegis Deflect Hit (0.20s) ────────────────────────────
        private static void GenerateAegisDeflect(string path)
        {
            float duration = 0.20f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Resonant crystalline chime ping (820Hz & 1640Hz) + low sub-bass absorption thump (135Hz)
                float ping = Mathf.Sin(2f * Mathf.PI * 820f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1640f * t) * 0.25f;
                float thump = Mathf.Sin(2f * Mathf.PI * 135f * t) * 0.55f;

                float envPing = Mathf.Exp(-12f * p);
                float envThump = Mathf.Exp(-8f * p);

                samples[i] = (ping * envPing + thump * envThump) * 0.9f;
            }

            WriteWav(path, samples);
        }

        // ── 27. Temporal Aegis Shield Break (0.35s) ───────────────────────────
        private static void GenerateAegisBreak(string path)
        {
            float duration = 0.35f;
            int numSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[numSamples];
            var rand = new System.Random(1234);

            for (int i = 0; i < numSamples; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float p = t / duration;

                // Descending dissonant collapse tone: 600Hz down to 80Hz
                float freq = Mathf.Lerp(600f, 80f, Mathf.Pow(p, 0.5f));
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * (freq * 1.414f) * t) * 0.3f;
                // Crystal shattering fizzle
                float noise = ((float)rand.NextDouble() * 2f - 1f) * (1f - p);

                float env = Mathf.Exp(-5f * p);
                samples[i] = (tone * 0.6f + noise * 0.4f) * env * 0.85f;
            }

            WriteWav(path, samples);
        }

        // ── WAV Binary Writer ─────────────────────────────────────────────────
        private static void WriteWav(string filePath, float[] samples)
        {
            using (var stream = new FileStream(filePath, FileMode.Create))
            using (var writer = new BinaryWriter(stream))
            {
                int numChannels = 1;
                short bitsPerSample = 16;
                int byteRate = SAMPLE_RATE * numChannels * (bitsPerSample / 8);
                short blockAlign = (short)(numChannels * (bitsPerSample / 8));
                int dataSize = samples.Length * (bitsPerSample / 8);

                // RIFF chunk
                writer.Write(new char[4] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + dataSize);
                writer.Write(new char[4] { 'W', 'A', 'V', 'E' });

                // fmt chunk
                writer.Write(new char[4] { 'f', 'm', 't', ' ' });
                writer.Write(16); // PCM header size
                writer.Write((short)1); // PCM format
                writer.Write((short)numChannels);
                writer.Write(SAMPLE_RATE);
                writer.Write(byteRate);
                writer.Write(blockAlign);
                writer.Write(bitsPerSample);

                // data chunk
                writer.Write(new char[4] { 'd', 'a', 't', 'a' });
                writer.Write(dataSize);

                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)Mathf.Clamp(samples[i] * 32767f, -32768f, 32767f);
                    writer.Write(val);
                }
            }
        }
    }
}
