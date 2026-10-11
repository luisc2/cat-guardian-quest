// ═══════════════════════════════════════════════════════════════════════════
// LoadingPanelUI.cs
// Attach : GameObject "Panel_Loading".
// Exibe progresso de carregamento assíncrono e nome do setor sendo carregado.
// ═══════════════════════════════════════════════════════════════════════════

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.Menu
{
    public class LoadingPanelUI : MonoBehaviour
    {
        [Header("Elementos")]
        [SerializeField] private Slider   progressBar;
        [SerializeField] private TMP_Text txtMapName;
        [SerializeField] private TMP_Text txtLoadingHint;
        [SerializeField] private TMP_Text txtPercentage;

        [Header("Dicas de Loading")]
        [SerializeField] private string[] hints = {
            "O Gato Quântico é a última âncora da realidade.",
            "Segure o gato nos braços para ativar a Aura de Cura.",
            "O EMP do Gato destrói os Echo-Shards em um único pulso.",
            "Fragmentos de Dados caem de inimigos derrotados.",
            "A Estase Temporal protege enquanto você mira com calma.",
            "Inimigos do tipo Snatcher priorizam o gato — elimine-os primeiro.",
            "No Cemitério Orbital, a micro-gravidade amplifica o alcance do dash.",
            "O espelho de obsidiana da Catedral revela Shadow Striders invisíveis."
        };

        private void OnEnable()
        {
            // Subscrever eventos do MainMenuManager
            MainMenuManager.OnLoadingStarted  += HandleLoadingStarted;
            MainMenuManager.OnLoadingProgress += HandleLoadingProgress;
            MainMenuManager.OnLoadingComplete += HandleLoadingComplete;

            // Reset visual
            if (progressBar  != null) progressBar.value = 0f;
            if (txtPercentage != null) txtPercentage.text = "0%";

            ShowRandomHint();
        }

        private void OnDisable()
        {
            MainMenuManager.OnLoadingStarted  -= HandleLoadingStarted;
            MainMenuManager.OnLoadingProgress -= HandleLoadingProgress;
            MainMenuManager.OnLoadingComplete -= HandleLoadingComplete;
        }

        private void HandleLoadingStarted(string mapName)
        {
            if (txtMapName != null)
                txtMapName.text = $"CARREGANDO: <color=#00FFEA>{mapName.ToUpper()}</color>";
        }

        private void HandleLoadingProgress(float progress)
        {
            if (progressBar  != null) progressBar.value = progress;
            if (txtPercentage != null)
                txtPercentage.text = $"{Mathf.RoundToInt(progress * 100f)}%";
        }

        private void HandleLoadingComplete()
        {
            if (progressBar  != null) progressBar.value = 1f;
            if (txtPercentage != null) txtPercentage.text = "100%";
        }

        private void ShowRandomHint()
        {
            if (txtLoadingHint == null || hints == null || hints.Length == 0) return;
            txtLoadingHint.text = hints[Random.Range(0, hints.Length)];
        }
    }
}
