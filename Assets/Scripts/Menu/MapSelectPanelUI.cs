// ═══════════════════════════════════════════════════════════════════════════
// MapSelectPanelUI.cs
// Attach : GameObject "Panel_MapSelect".
//
// Gera os cards de seleção de mapa dinamicamente a partir do MenuConfigSO.
// Cada card exibe: preview do mapa, código do setor, nome, descrição,
// nome do chefe, e status de desbloqueio (cadeado se bloqueado).
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.Menu
{
    public class MapSelectPanelUI : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────
        [Header("Configuração")]
        [SerializeField] private MenuConfigSO menuConfig;
        [SerializeField] private MainMenuManager menuManager;

        [Header("Layout")]
        [SerializeField] private Transform   cardContainer;    // HorizontalLayoutGroup
        [SerializeField] private GameObject  cardPrefab;       // MapSectorCard prefab

        [Header("Detalhes do Setor Selecionado")]
        [SerializeField] private TMP_Text    detailSectorCode;
        [SerializeField] private TMP_Text    detailMapName;
        [SerializeField] private TMP_Text    detailDescription;
        [SerializeField] private TMP_Text    detailBossName;
        [SerializeField] private Image       detailBossIcon;
        [SerializeField] private Image       detailAccentBar;
        [SerializeField] private GameObject  detailPanel;

        // ── Runtime ───────────────────────────────────────────────────────
        private MapSectorCard[] _cards;
        private int             _selectedIndex = -1;

        // ── Unity ─────────────────────────────────────────────────────────
        private void OnEnable()
        {
            BuildCards();
            if (detailPanel != null) detailPanel.SetActive(false);
        }

        private void OnDisable()
        {
            // Destrói cards gerados dinamicamente para evitar duplicação
            // ao reabrir o painel
            if (_cards == null) return;
            foreach (var card in _cards)
                if (card != null) Destroy(card.gameObject);

            _cards = null;
            _selectedIndex = -1;
        }

        // ── Geração de Cards ──────────────────────────────────────────────
        private void BuildCards()
        {
            if (menuConfig == null || cardPrefab == null || cardContainer == null)
            {
                Debug.LogError("[MapSelectPanelUI] Referências faltando no Inspector.");
                return;
            }

            _cards = new MapSectorCard[menuConfig.maps.Length];

            for (int i = 0; i < menuConfig.maps.Length; i++)
            {
                MapInfo info = menuConfig.maps[i];
                bool    unlocked = menuConfig.IsUnlocked(info);

                GameObject go   = Instantiate(cardPrefab, cardContainer);
                MapSectorCard card = go.GetComponent<MapSectorCard>();

                if (card == null)
                {
                    Debug.LogError("[MapSelectPanelUI] cardPrefab não tem MapSectorCard.");
                    continue;
                }

                int capturedIndex = i;  // captura local para o closure do evento
                card.Initialize(info, unlocked, () => OnCardSelected(capturedIndex));
                _cards[i] = card;
            }
        }

        // ── Seleção de Card ───────────────────────────────────────────────
        private void OnCardSelected(int index)
        {
            if (_cards == null || index >= _cards.Length) return;

            // Deseleciona card anterior
            if (_selectedIndex >= 0 && _selectedIndex < _cards.Length)
                _cards[_selectedIndex].SetSelected(false);

            _selectedIndex = index;
            _cards[index].SetSelected(true);

            ShowDetail(menuConfig.maps[index]);
        }

        private void ShowDetail(MapInfo info)
        {
            if (detailPanel != null) detailPanel.SetActive(true);

            if (detailSectorCode  != null) detailSectorCode.text  = info.sectorCode;
            if (detailMapName     != null) detailMapName.text      = info.displayName;
            if (detailDescription != null) detailDescription.text  = info.description;
            if (detailBossName    != null) detailBossName.text     = $"CHEFE: {info.bossName}";
            if (detailBossIcon    != null && info.bossIcon != null)
                detailBossIcon.sprite = info.bossIcon;
            if (detailAccentBar   != null)
                detailAccentBar.color = info.accentColor;
        }

        // ── Botão "ENTRAR NO SETOR" ───────────────────────────────────────
        /// <summary>
        /// Chamado pelo botão de confirmação no painel de detalhes.
        /// Carrega o setor atualmente selecionado.
        /// </summary>
        public void OnEnterSectorPressed()
        {
            if (_selectedIndex < 0 || _selectedIndex >= menuConfig.maps.Length)
            {
                Debug.LogWarning("[MapSelectPanelUI] Nenhum setor selecionado.");
                return;
            }

            MapInfo info = menuConfig.maps[_selectedIndex];
            if (!menuConfig.IsUnlocked(info))
            {
                Debug.Log("[MapSelectPanelUI] Setor bloqueado — exibir feedback de cadeado.");
                // TODO: animar o cadeado do card (shake + SFX de erro)
                return;
            }

            menuManager?.LoadSector(info.buildIndex);
        }
    }
}
