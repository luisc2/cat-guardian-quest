using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper.Core
{
    public interface IMapAnchors
    {
        Transform ActivePlayer { get; }
        Transform PedestalAnchor { get; }
        Camera ActiveCamera { get; }
        IReadOnlyList<Transform> MapSpawnPoints { get; }
    }

    public interface ISessionState
    {
        void ResetSessionState();
    }

    public interface ICatSystem
    {
        float CurrentStability { get; }
        float MaxStability { get; }
        Transform CatWorldTransform { get; }
        Transform transform { get; }
        
        void TakeStabilityDamage(float amount);
        void RestoreStability(float amount);
        void ExpandMaxStability(float amount);
        void ResetCatToPedestal();
    }

    public interface IAudioService
    {
        void PlaySFX(AudioClip clip, Vector3 position, float volumeMultiplier = 1f, float minPitch = 0.95f, float maxPitch = 1.05f);
        void PlayUI(AudioClip clip, float volumeMultiplier = 1f, float minPitch = 1f, float maxPitch = 1f);
    }

    public interface ISaveService
    {
        int HighestWave { get; }
        int TotalFragments { get; }
        int HighScore { get; }

        int GetTotalResonanceData();
        void AddResonanceData(int amount);
        bool TrySpendResonanceData(int amount);
        int GetUpgradeLevel(string upgradeId);
        void SetUpgradeLevel(string upgradeId, int level);
        void Save();
    }

    public interface IMatchStatsService
    {
        int EnemiesKilled { get; }
        int BossesKilled { get; }
        int WavesCleared { get; }
        int FragmentsCollected { get; }
        float Accuracy { get; }

        int CalculateFinalScore();
        MatchStatsTracker.MatchResult GetCurrentResult(bool isVictory);
    }
}
