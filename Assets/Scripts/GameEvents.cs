using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// Pure C# Event-Driven Observer bus for UI and decoupled subsystems.
    /// Strictly uses primitive types (float, int, bool, string) to eliminate coupling
    /// and prevent heap allocations or singleton polling in Update loops.
    /// </summary>
    public static class GameEvents
    {
        // ── Core Anchor & Player Vitality ─────────────────────────────────────
        /// <summary>Fired when Anchor stability changes: (currentStability, maxStability).</summary>
        public static event Action<float, float> OnStabilityChanged;
        public static void RaiseStabilityChanged(float current, float max) => OnStabilityChanged?.Invoke(current, max);

        /// <summary>Fired when Fury gauge updates: (currentFury, maxFury).</summary>
        public static event Action<float, float> OnFuryChanged;
        public static void RaiseFuryChanged(float current, float max) => OnFuryChanged?.Invoke(current, max);

        /// <summary>Fired when Fury Overdrive toggles active/inactive: (isActive).</summary>
        public static event Action<bool> OnFuryStateToggled;
        public static void RaiseFuryStateToggled(bool active) => OnFuryStateToggled?.Invoke(active);

        // ── Combat & Weapons ──────────────────────────────────────────────────
        /// <summary>Fired when ammunition count updates: (currentAmmo, maxAmmo).</summary>
        public static event Action<int, int> OnAmmoChanged;
        public static void RaiseAmmoChanged(int current, int max) => OnAmmoChanged?.Invoke(current, max);

        /// <summary>Fired when equipped weapon changes: (weaponDisplayName).</summary>
        public static event Action<string> OnActiveWeaponChanged;
        public static void RaiseActiveWeaponChanged(string weaponName) => OnActiveWeaponChanged?.Invoke(weaponName);

        /// <summary>Fired when reload state starts or finishes: (isReloading).</summary>
        public static event Action<bool> OnReloadStateChanged;
        public static void RaiseReloadStateChanged(bool isReloading) => OnReloadStateChanged?.Invoke(isReloading);

        // ── Infinite Waves & Timers ───────────────────────────────────────────
        /// <summary>Fired when a new wave begins: (waveNumber).</summary>
        public static event Action<int> OnWaveAdvanced;
        public static void RaiseWaveAdvanced(int wave) => OnWaveAdvanced?.Invoke(wave);

        /// <summary>Fired when active enemies count changes: (remainingCount).</summary>
        public static event Action<int> OnEnemiesRemainingChanged;
        public static void RaiseEnemiesRemainingChanged(int count) => OnEnemiesRemainingChanged?.Invoke(count);

        /// <summary>Fired on every second of inter-wave shop countdown: (secondsLeft).</summary>
        public static event Action<int> OnCountdownTicked;
        public static void RaiseCountdownTicked(int seconds) => OnCountdownTicked?.Invoke(seconds);

        /// <summary>Fired when inter-wave countdown starts: (totalSeconds).</summary>
        public static event Action<int> OnInterWaveStarted;
        public static void RaiseInterWaveStarted(int totalSeconds) => OnInterWaveStarted?.Invoke(totalSeconds);

        // ── Currency & Progression ────────────────────────────────────────────
        /// <summary>Fired when total Data Fragments change: (totalFragments).</summary>
        public static event Action<int> OnFragmentsUpdated;
        public static void RaiseFragmentsUpdated(int count) => OnFragmentsUpdated?.Invoke(count);

        /// <summary>Fired when running match score updates: (currentScore).</summary>
        public static event Action<int> OnScoreUpdated;
        public static void RaiseScoreUpdated(int score) => OnScoreUpdated?.Invoke(score);

        // ── Match State ───────────────────────────────────────────────────────
        /// <summary>Fired when match ends: (isVictory).</summary>
        public static event Action<bool> OnMatchEnded;
        public static void RaiseMatchEnded(bool isVictory) => OnMatchEnded?.Invoke(isVictory);

        // ── Abilities & Modular Skills ───────────────────────────────────────
        /// <summary>Fired when an ability cooldown updates: (abilityId, remainingFraction01).</summary>
        public static event Action<string, float> OnAbilityCooldownUpdated;
        public static void RaiseAbilityCooldownUpdated(string abilityId, float remainingFraction) => OnAbilityCooldownUpdated?.Invoke(abilityId, remainingFraction);

        /// <summary>Fired when an ability is triggered: (abilityId).</summary>
        public static event Action<string> OnAbilityTriggered;
        public static void RaiseAbilityTriggered(string abilityId) => OnAbilityTriggered?.Invoke(abilityId);

        /// <summary>Fired when an ability completes cooldown and becomes ready: (abilityId).</summary>
        public static event Action<string> OnAbilityReady;
        public static void RaiseAbilityReady(string abilityId) => OnAbilityReady?.Invoke(abilityId);

        // ── Scavenge Phase (Risk-Reward Inter-Wave) ───────────────────────────
        /// <summary>Fired when inter-wave scavenge phase begins with bonus multiplier: (durationSeconds).</summary>
        public static event Action<float> OnScavengePhaseStarted;
        public static void RaiseScavengePhaseStarted(float duration) => OnScavengePhaseStarted?.Invoke(duration);

        /// <summary>Fired when inter-wave scavenge phase ends and wave begins.</summary>
        public static event Action OnScavengePhaseEnded;
        public static void RaiseScavengePhaseEnded() => OnScavengePhaseEnded?.Invoke();

        // ── Session Lifecycle & Interruption ──────────────────────────────────
        /// <summary>Fired when game pause state toggles: (isPaused).</summary>
        public static event Action<bool> OnGamePaused;
        public static void RaiseGamePaused(bool isPaused) => OnGamePaused?.Invoke(isPaused);

        /// <summary>Fired when resume countdown updates: (secondsRemaining 3..2..1..0).</summary>
        public static event Action<int> OnResumeCountdownTicked;
        public static void RaiseResumeCountdownTicked(int seconds) => OnResumeCountdownTicked?.Invoke(seconds);

        /// <summary>Fired when session resets or restarts.</summary>
        public static event Action OnSessionReset;
        public static void RaiseSessionReset() => OnSessionReset?.Invoke();

        // ── Settings & Options ──────────────────────────────────────────────
        /// <summary>Fired when Music Volume is changed in Options: (volume 0..1).</summary>
        public static event Action<float> OnMusicVolumeChanged;
        public static void RaiseMusicVolumeChanged(float volume) => OnMusicVolumeChanged?.Invoke(volume);

        /// <summary>Fired when SFX Volume is changed in Options: (volume 0..1).</summary>
        public static event Action<float> OnSFXVolumeChanged;
        public static void RaiseSFXVolumeChanged(float volume) => OnSFXVolumeChanged?.Invoke(volume);

        /// <summary>Fired when Graphics Quality is changed: (qualityLevel).</summary>
        public static event Action<int> OnGraphicsQualityChanged;
        public static void RaiseGraphicsQualityChanged(int qualityLevel) => OnGraphicsQualityChanged?.Invoke(qualityLevel);

        // ── Feedback & Camera ─────────────────────────────────────────────
        /// <summary>Fired when camera shake is requested: (intensity, duration).</summary>
        public static event Action<float, float> OnCameraShakeRequested;
        public static void RaiseCameraShakeRequested(float intensity, float duration) => OnCameraShakeRequested?.Invoke(intensity, duration);

        // ── Quantum Cat Archetypes & Containment ──────────────────────────────
        /// <summary>Fired when containment links update: (currentLinks, maxLinks).</summary>
        public static event Action<int, int> OnContainmentLinksChanged;
        public static void RaiseContainmentLinksChanged(int current, int max) => OnContainmentLinksChanged?.Invoke(current, max);

        /// <summary>Fired when the cat is violently ejected from player arms: (worldPosition).</summary>
        public static event Action<Vector3> OnCatEjected;
        public static void RaiseCatEjected(Vector3 position) => OnCatEjected?.Invoke(position);

        /// <summary>Fired when the cat lands after a Quantum Toss or drop: (landingPosition).</summary>
        public static event Action<Vector3> OnCatLanded;
        public static void RaiseCatLanded(Vector3 position) => OnCatLanded?.Invoke(position);

        /// <summary>Fired when Bastet shield capacity updates: (currentShield, maxShield).</summary>
        public static event Action<float, float> OnShieldStateChanged;
        public static void RaiseShieldStateChanged(float current, float max) => OnShieldStateChanged?.Invoke(current, max);

        /// <summary>Fired when Bastet shield absorbs a hit: (absorbedAmount, remainingShield).</summary>
        public static event Action<float, float> OnShieldHitAbsorbed;
        public static void RaiseShieldHitAbsorbed(float absorbedAmount, float remainingShield) => OnShieldHitAbsorbed?.Invoke(absorbedAmount, remainingShield);

        /// <summary>Fired when Bastet shield pool is fully exhausted.</summary>
        public static event Action OnShieldExhausted;
        public static void RaiseShieldExhausted() => OnShieldExhausted?.Invoke();

        /// <summary>Fired when Tauriel resonance kill progress updates: (currentKills, requiredKills).</summary>
        public static event Action<int, int> OnPulseProgressChanged;
        public static void RaisePulseProgressChanged(int currentKills, int requiredKills) => OnPulseProgressChanged?.Invoke(currentKills, requiredKills);

        /// <summary>Fired when Tauriel resonance shockwave triggers: (worldPosition).</summary>
        public static event Action<Vector3> OnResonancePulseTriggered;
        public static void RaiseResonancePulseTriggered(Vector3 position) => OnResonancePulseTriggered?.Invoke(position);

        /// <summary>Fired when Nikola weapon infusion toggles: (isActive).</summary>
        public static event Action<bool> OnNikolaInfusionChanged;
        public static void RaiseNikolaInfusionChanged(bool isActive) => OnNikolaInfusionChanged?.Invoke(isActive);

        // ── Navegação ─────────────────────────────────────────────────────
        public static event Action OnReturnedToMainMenu;
        public static void RaiseReturnedToMainMenu() => OnReturnedToMainMenu?.Invoke();
    }
}
