// ═══════════════════════════════════════════════════════════════════════════
// MenuConfigSO.cs
// Criar via: Assets → Create → CatKeeper → Menu → Menu Config
//
// Centraliza todos os dados variáveis do menu em um ScriptableObject:
//   • Informações de cada setor (nome, descrição, ícone, buildIndex)
//   • Configurações de áudio do menu
//   • Status de desbloqueio por setor
//
// Permite trocar dados de mapa sem tocar em código.
// ═══════════════════════════════════════════════════════════════════════════

using System;
using UnityEngine;

namespace CatKeeper.Menu
{
    [Serializable]
    public struct MapInfo
    {
        [Tooltip("Build Settings index desta cena.")]
        public int buildIndex;

        [Tooltip("Nome exibido no card de seleção.")]
        public string displayName;

        [Tooltip("Ex: SETOR 01")]
        public string sectorCode;

        [Tooltip("Subtítulo lore — ex: LABORATÓRIO ABANDONADO")]
        public string subtitle;

        [Tooltip("Descrição curta exibida no card ao passar o dedo.")]
        [TextArea(2, 4)]
        public string description;

        [Tooltip("Sprite ou Texture2D do mapa para o card de seleção.")]
        public Sprite previewImage;

        [Tooltip("Sprite do ícone do chefe do setor.")]
        public Sprite bossIcon;

        [Tooltip("Nome do chefe exibido no card.")]
        public string bossName;

        [Tooltip("Se falso, exibe cadeado e bloqueia o botão.")]
        public bool unlockedByDefault;

        [Tooltip("PlayerPrefs key para verificar desbloqueio dinâmico.")]
        public string unlockPrefsKey;

        [Tooltip("Cor de acento do card (ciano Lab, laranja Reator, roxo Catedral, âmbar Orbital).")]
        public Color accentColor;
    }

    [CreateAssetMenu(
        fileName = "MenuConfig",
        menuName  = "CatKeeper/Menu/Menu Config",
        order     = 0)]
    public class MenuConfigSO : ScriptableObject
    {
        [Header("Setores / Mapas")]
        [Tooltip("Um MapInfo por cena jogável. Ordem = ordem dos cards na UI.")]
        public MapInfo[] maps;

        [Header("Áudio do Menu")]
        [Tooltip("Clip da trilha ambiente do menu principal.")]
        public AudioClip menuMusicClip;

        [Tooltip("Volume da trilha do menu (0-1).")]
        [Range(0f, 1f)]
        public float menuMusicVolume = 0.6f;

        [Tooltip("SFX de hover/seleção dos botões.")]
        public AudioClip buttonHoverSFX;
        public AudioClip buttonConfirmSFX;
        public AudioClip buttonBackSFX;

        [Header("Créditos")]
        [TextArea(4, 20)]
        public string creditsText;

        [Header("Versão")]
        public string gameVersion = "v0.1.0-alpha";

        // ── API Pública ───────────────────────────────────────────────────

        /// <summary>
        /// Retorna o MapInfo pelo buildIndex.
        /// Retorna um MapInfo vazio com nome "???" se não encontrado.
        /// </summary>
        public MapInfo GetMapInfo(int buildIndex)
        {
            foreach (var map in maps)
                if (map.buildIndex == buildIndex)
                    return map;

            Debug.LogWarning($"[MenuConfigSO] Nenhum MapInfo encontrado para buildIndex {buildIndex}.");
            return new MapInfo { displayName = "???", sectorCode = "???" };
        }

        /// <summary>
        /// Verifica se um setor está desbloqueado.
        /// Prioridade: unlockedByDefault → PlayerPrefs key.
        /// </summary>
        public bool IsUnlocked(MapInfo map)
        {
            if (map.unlockedByDefault) return true;
            if (string.IsNullOrEmpty(map.unlockPrefsKey)) return false;
            return PlayerPrefs.GetInt(map.unlockPrefsKey, 0) == 1;
        }

        /// <summary>
        /// Desbloqueia um setor permanentemente via PlayerPrefs.
        /// Chamar após vitória de onda ou evento de progresso.
        /// </summary>
        public void UnlockMap(string prefsKey)
        {
            if (string.IsNullOrEmpty(prefsKey)) return;
            PlayerPrefs.SetInt(prefsKey, 1);
            PlayerPrefs.Save();
        }
    }
}
