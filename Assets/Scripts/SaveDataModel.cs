using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper
{
    [Serializable]
    public class UpgradeSaveEntry
    {
        public string UpgradeId;
        public int Level;

        public UpgradeSaveEntry() { }
        public UpgradeSaveEntry(string id, int lvl)
        {
            UpgradeId = id;
            Level = lvl;
        }
    }

    /// <summary>
    /// SaveDataModel — DTO serializável que encapsula todo o estado permanente do jogador.
    /// WebGL-Safe para serialização direta em JSON e espelhamento em PlayerPrefs (IndexedDB).
    /// </summary>
    [Serializable]
    public class SaveDataModel
    {
        [Header("Meta-Currencies")]
        public int ResonanceCrystals = 0; // Entropia Pura / Cristais de Ressonância
        public int TotalFragments = 0;

        public int ResonanceDataBalance { get => ResonanceCrystals; set => ResonanceCrystals = value; }
        public int TotalOrbsCollected { get => TotalFragments; set => TotalFragments = value; }

        [Header("Lifetime Statistics")]
        public int HighScore = 0;
        public int HighestWave = 1;
        public int TotalKills = 0;
        public int TotalVictories = 0;
        public int TotalDefeats = 0;
        public float BestAccuracy = 0f;

        [Header("Permanent Resonance Upgrades")]
        public int CyberneticArmorLevel = 0;    // +HP inicial do Player
        public int TachyonConductorsLevel = 0;   // +Velocidade de movimento base
        public int VacuumPouchLevel = 0;         // +Capacidade de absorção de dano da estabilidade
        public int AnchorTuningLevel = 0;        // Reduz tempo/aumenta raio para acoplamento do gato

        public List<UpgradeSaveEntry> CustomUpgrades = new List<UpgradeSaveEntry>();

        [Header("Feline Archetypes")]
        public string SelectedCatArchetype = "cat_tauriel";
        public List<string> UnlockedCatArchetypes = new List<string> { "cat_tauriel" };

        [Header("Player Settings")]
        public float MasterVolume = 1.0f;
        public float SfxVolume = 1.0f;
        public float MusicVolume = 0.8f;
        public bool HapticsEnabled = true;

        [Header("Metadata")]
        public long LastSaveTimestamp = 0;
        public int SaveVersion = 2;

        public int GetUpgradeLevel(string upgradeId)
        {
            return upgradeId switch
            {
                "cyber_armor" => CyberneticArmorLevel,
                "tachyon_conductors" => TachyonConductorsLevel,
                "vacuum_pouch" => VacuumPouchLevel,
                "anchor_tuning" => AnchorTuningLevel,
                _ => GetCustomUpgradeLevel(upgradeId)
            };
        }

        public void SetUpgradeLevel(string upgradeId, int level)
        {
            switch (upgradeId)
            {
                case "cyber_armor": CyberneticArmorLevel = level; break;
                case "tachyon_conductors": TachyonConductorsLevel = level; break;
                case "vacuum_pouch": VacuumPouchLevel = level; break;
                case "anchor_tuning": AnchorTuningLevel = level; break;
                default: SetCustomUpgradeLevel(upgradeId, level); break;
            }
        }

        private int GetCustomUpgradeLevel(string upgradeId)
        {
            if (CustomUpgrades == null) return 0;
            for (int i = 0; i < CustomUpgrades.Count; i++)
            {
                if (CustomUpgrades[i].UpgradeId == upgradeId) return CustomUpgrades[i].Level;
            }
            return 0;
        }

        private void SetCustomUpgradeLevel(string upgradeId, int level)
        {
            if (CustomUpgrades == null) CustomUpgrades = new List<UpgradeSaveEntry>();
            for (int i = 0; i < CustomUpgrades.Count; i++)
            {
                if (CustomUpgrades[i].UpgradeId == upgradeId)
                {
                    CustomUpgrades[i].Level = level;
                    return;
                }
            }
            CustomUpgrades.Add(new UpgradeSaveEntry(upgradeId, level));
        }
    }
}
