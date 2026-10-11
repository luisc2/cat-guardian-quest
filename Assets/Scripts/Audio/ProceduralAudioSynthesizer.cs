// ═══════════════════════════════════════════════════════════════════════════
// ProceduralAudioSynthesizer.cs — Real-Time Procedural Waveform Synthesizer
// Zero-GC Mathematical Audio Engine for CatKeeper
// 
// Synthesizes dynamic game audio waveforms at runtime via AudioClip.Create:
// 1. Binary Rifle Blast: Sawtooth wave with rapid 0.08s decay
// 2. Plasma Shotgun: Filtered white noise burst + sub-bass punch
// 3. Quantum Arc Beam: Sinusoidal wave frequency-modulated from 120Hz to 440Hz
// 4. Critical Impact: Sharp 1800Hz pulse with descending pitch bend
// 5. Cat Ejection Alert: Intermittent military bitonal alarm
// 6. Entropy Orb Pickup: Ascending tri-phase sinusoidal arpeggio
// 
// All synthesized clips are cached statically on first access, ensuring 0 GC allocs.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using UnityEngine;

namespace CatKeeper.Audio
{
    public static class ProceduralAudioSynthesizer
    {
        private const int SampleRate = 44100;

        // Static clip caches for zero-allocation runtime playback
        private static AudioClip s_binaryRifleClip;
        private static AudioClip s_shotgunBoomClip;
        private static AudioClip s_quantumArcBeamClip;
        private static AudioClip s_critChimeClip;
        private static AudioClip s_dropCatAlarmClip;
        private static AudioClip s_entropyOrbClip;
        private static AudioClip s_laserHitClip;
        private static AudioClip s_explosionClip;

        // ── Public Accessors with Lazy Pre-Warming ─────────────────────────────

        public static AudioClip GetBinaryRifleBlast()
        {
            if (s_binaryRifleClip == null)
            {
                s_binaryRifleClip = GenerateBinaryRifleBlast();
            }
            return s_binaryRifleClip;
        }

        public static AudioClip GetShotgunBoom()
        {
            if (s_shotgunBoomClip == null)
            {
                s_shotgunBoomClip = GenerateShotgunBoom();
            }
            return s_shotgunBoomClip;
        }

        public static AudioClip GetQuantumArcBeam()
        {
            if (s_quantumArcBeamClip == null)
            {
                s_quantumArcBeamClip = GenerateQuantumArcBeam();
            }
            return s_quantumArcBeamClip;
        }

        public static AudioClip GetCritChime() => GetCriticalImpact();

        public static AudioClip GetCriticalImpact()
        {
            if (s_critChimeClip == null)
            {
                s_critChimeClip = GenerateCriticalImpact();
            }
            return s_critChimeClip;
        }

        public static AudioClip GetDropCatAlarm()
        {
            if (s_dropCatAlarmClip == null)
            {
                s_dropCatAlarmClip = GenerateDropCatAlarm();
            }
            return s_dropCatAlarmClip;
        }

        public static AudioClip GetEntropyOrbPickup()
        {
            if (s_entropyOrbClip == null)
            {
                s_entropyOrbClip = GenerateEntropyOrbPickup();
            }
            return s_entropyOrbClip;
        }

        public static AudioClip GetLaserHit()
        {
            if (s_laserHitClip == null)
            {
                s_laserHitClip = GenerateLaserHit();
            }
            return s_laserHitClip;
        }

        public static AudioClip GetExplosion()
        {
            if (s_explosionClip == null)
            {
                s_explosionClip = GenerateExplosion();
            }
            return s_explosionClip;
        }

        /// <summary>
        /// Pre-warms all procedural waveforms into memory during startup.
        /// </summary>
        public static void PrewarmAll()
        {
            _ = GetBinaryRifleBlast();
            _ = GetShotgunBoom();
            _ = GetQuantumArcBeam();
            _ = GetCriticalImpact();
            _ = GetDropCatAlarm();
            _ = GetEntropyOrbPickup();
            _ = GetLaserHit();
            _ = GetExplosion();
        }

        // ── Waveform Synthesis Math ───────────────────────────────────────────

        /// <summary>
        /// 1. Disparo do Rifle Binário: Onda dente de serra com decay rápido de 0.08s.
        /// Varredura de frequência com harmônicos ricos cortantes.
        /// </summary>
        private static AudioClip GenerateBinaryRifleBlast()
        {
            float duration = 0.08f;
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            double phase = 0.0;
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / duration;

                // Varredura descendente de 980Hz para 220Hz
                float freq = Mathf.Lerp(980f, 220f, progress);
                phase += freq / SampleRate;
                if (phase > 1.0) phase -= Math.Floor(phase);

                // Onda dente de serra (Sawtooth): 2 * phase - 1
                float saw = (float)(2.0 * phase - 1.0);

                // Decay exponencial rápido em 0.08s
                float env = Mathf.Exp(-12.5f * progress) * (1f - progress);
                samples[i] = Mathf.Clamp(saw * env * 0.85f, -1.0f, 1.0f);
            }

            AudioClip clip = AudioClip.Create("Proc_BinaryRifle_Saw", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 2. Disparo da Shotgun de Plasma: Burst de ruído branco com passa-baixa + sub-grave 60Hz.
        /// </summary>
        private static AudioClip GenerateShotgunBoom()
        {
            float duration = 0.32f;
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            double bassPhase = 0.0;
            float noiseFilter = 0f;
            var rng = new System.Random(42);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / duration;

                // Sub-grave 60Hz com decay
                float bassFreq = Mathf.Lerp(120f, 50f, progress);
                bassPhase += 2.0 * Math.PI * bassFreq / SampleRate;
                float bass = Mathf.Sin((float)bassPhase);
                float bassEnv = Mathf.Exp(-7f * progress);

                // Ruído branco filtrado (passa-baixa 1 polo)
                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                noiseFilter = Mathf.Lerp(noiseFilter, rawNoise, 0.20f);
                float noiseEnv = Mathf.Exp(-14f * progress);

                samples[i] = Mathf.Clamp(bass * bassEnv * 0.55f + noiseFilter * noiseEnv * 0.45f, -1.0f, 1.0f);
            }

            AudioClip clip = AudioClip.Create("Proc_PlasmaShotgun", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 3. Laser de Arco Quântico: Onda senoidal modulada em frequência de 120Hz a 440Hz.
        /// </summary>
        private static AudioClip GenerateQuantumArcBeam()
        {
            float duration = 0.22f;
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            double phase = 0.0;
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / duration;

                // Modulação senoidal dinâmica entre 120Hz e 440Hz
                float modLfo = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 18f * t);
                float freq = Mathf.Lerp(120f, 440f, modLfo);
                phase += 2.0 * Math.PI * freq / SampleRate;

                float carrier = Mathf.Sin((float)phase);

                // Adiciona ligeira harmônica de ressonância
                float harmonic = Mathf.Sin((float)(phase * 3.0)) * 0.25f;

                float env = Mathf.Sin(Mathf.PI * progress) * Mathf.Exp(-2.5f * progress);
                samples[i] = Mathf.Clamp((carrier + harmonic) * env * 0.75f, -1.0f, 1.0f);
            }

            AudioClip clip = AudioClip.Create("Proc_QuantumArcBeam", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 4. Impacto Crítico: Pulso agudo de 1800Hz com pitch-bend descendente e decay cristalino.
        /// </summary>
        private static AudioClip GenerateCriticalImpact()
        {
            float duration = 0.24f;
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            double phase = 0.0;
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / duration;

                // Pitch-bend descendente rápido de 1800Hz para 350Hz
                float freq = Mathf.Lerp(1800f, 350f, Mathf.Pow(progress, 0.45f));
                phase += 2.0 * Math.PI * freq / SampleRate;

                float sine = Mathf.Sin((float)phase);
                float subHarmonic = Mathf.Sin((float)(phase * 0.5)) * 0.3f;

                float env = Mathf.Exp(-8f * progress) * (1f - progress);
                samples[i] = Mathf.Clamp((sine + subHarmonic) * env * 0.70f, -1.0f, 1.0f);
            }

            AudioClip clip = AudioClip.Create("Proc_CritImpact_1800Hz", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 5. Alerta de Ejeção Forçada do Gato: Alarme militar bitonal intermitente (850Hz / 620Hz alternados a 12Hz).
        /// </summary>
        private static AudioClip GenerateDropCatAlarm()
        {
            float duration = 0.40f;
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            double phase = 0.0;
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / duration;

                // Alternância bitonal militar rápida a 12Hz
                bool toneHigh = Mathf.Sin(2f * Mathf.PI * 12f * t) > 0f;
                float freq = toneHigh ? 850f : 620f;
                phase += 2.0 * Math.PI * freq / SampleRate;

                // Onda quadrada suavizada para alarme militar cortante
                float squareWave = Mathf.Sign(Mathf.Sin((float)phase)) * 0.8f;

                float env = (1f - progress * 0.4f);
                samples[i] = Mathf.Clamp(squareWave * env * 0.70f, -1.0f, 1.0f);
            }

            AudioClip clip = AudioClip.Create("Proc_CatDropAlarm_Bitonal", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// 6. Coleta de Fragmento/Orbe: Arpeggio senoidal trifásico ascendente (C5 -> E5 -> G5 -> C6).
        /// </summary>
        private static AudioClip GenerateEntropyOrbPickup()
        {
            float duration = 0.28f;
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            // Notas trifásicas ascendentes: 523Hz (C5), 659Hz (E5), 784Hz (G5), 1046Hz (C6)
            float[] notes = new float[] { 523.25f, 659.25f, 783.99f, 1046.50f };
            int stepSamples = totalSamples / notes.Length;

            double phase = 0.0;
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / duration;

                int noteIdx = Mathf.Clamp(i / stepSamples, 0, notes.Length - 1);
                float freq = notes[noteIdx];
                phase += 2.0 * Math.PI * freq / SampleRate;

                float sine = Mathf.Sin((float)phase);
                float octaveShimmer = Mathf.Sin((float)(phase * 2.0)) * 0.35f;

                float env = Mathf.Exp(-5f * progress) * (1f - progress * 0.2f);
                samples[i] = Mathf.Clamp((sine + octaveShimmer) * env * 0.70f, -1.0f, 1.0f);
            }

            AudioClip clip = AudioClip.Create("Proc_EntropyOrb_TriPhase", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Laser Impact Click auxiliar.
        /// </summary>
        private static AudioClip GenerateLaserHit()
        {
            float duration = 0.05f;
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            double phase = 0.0;
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / duration;

                float freq = Mathf.Lerp(1400f, 220f, progress);
                phase += 2.0 * Math.PI * freq / SampleRate;

                float sine = Mathf.Sin((float)phase);
                float env = Mathf.Exp(-14f * progress);
                samples[i] = sine * env * 0.7f;
            }

            AudioClip clip = AudioClip.Create("Proc_LaserHit", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>
        /// Bass Explosion auxiliar.
        /// </summary>
        private static AudioClip GenerateExplosion()
        {
            float duration = 0.40f;
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            var rng = new System.Random(1337);
            float noiseAcc = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float progress = t / duration;

                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                noiseAcc = Mathf.Lerp(noiseAcc, rawNoise, 0.15f);

                float bassSweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 30f, progress) * t);
                float env = Mathf.Exp(-5f * progress) * (1f - progress);

                samples[i] = (noiseAcc * 0.6f + bassSweep * 0.5f) * env * 0.85f;
            }

            AudioClip clip = AudioClip.Create("Proc_Explosion", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
