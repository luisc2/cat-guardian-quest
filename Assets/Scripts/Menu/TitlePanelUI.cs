// ═══════════════════════════════════════════════════════════════════════════
// TitlePanelUI.cs
// Attach : GameObject "Panel_Title" (filho do Canvas principal).
//
// Visual do painel de título:
//   • Logo "CATKEEPER" com efeito de glitch procedural (sem textura extra)
//   • Subtítulo com texto de lore piscando suavemente
//   • Estatísticas salvas do jogador (HighestWave, totalFragments)
//   • Versão do jogo no canto inferior
// ═══════════════════════════════════════════════════════════════════════════

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.Menu
{
    public class TitlePanelUI : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────
        [Header("Logo")]
        [SerializeField] private TMP_Text logoText;
        [SerializeField] private TMP_Text subtitleText;

        [Header("Estatísticas Salvas")]
        [SerializeField] private TMP_Text highestWaveText;
        [SerializeField] private TMP_Text totalFragmentsText;
        [SerializeField] private GameObject statsContainer;

        [Header("Rodapé")]
        [SerializeField] private TMP_Text versionText;

        [Header("Prompt de Início")]
        [SerializeField] private TMP_Text tapToStartText;     // "TOQUE PARA INICIAR"
        [SerializeField] private float    blinkInterval = 0.7f;

        [Header("Efeito de Glitch")]
        [SerializeField] private float glitchInterval  = 3.5f;   // segundos entre glitches
        [SerializeField] private float glitchDuration  = 0.25f;  // duração de cada glitch

        [Header("Referências")]
        [SerializeField] private MenuConfigSO menuConfig;

        // ── Constantes de Estilo ──────────────────────────────────────────
        private const string LogoString     = "CATKEEPER";
        private const string SubtitleString = "O ÚLTIMO GUARDIÃO DA REALIDADE";
        private const string TapString      = "[ TOQUE PARA INICIAR ]";

        // Caracteres de glitch — simulam corrupção de dados (ASCII seguro para SDF atlas)
        private static readonly char[] GlitchChars =
            { '#', '@', '&', '%', '?', '!', '*', '+', '=', '/', '0', '1', 'X', '$' };

        private Coroutine _glitchCoroutine;
        private Coroutine _blinkCoroutine;

        // ── Unity ─────────────────────────────────────────────────────────
        private void OnEnable()
        {
            InitializeTexts();
            LoadSavedStats();

            _glitchCoroutine = StartCoroutine(GlitchLoop());
            _blinkCoroutine  = StartCoroutine(BlinkPrompt());
        }

        private void OnDisable()
        {
            if (_glitchCoroutine != null) StopCoroutine(_glitchCoroutine);
            if (_blinkCoroutine  != null) StopCoroutine(_blinkCoroutine);

            // Restaura texto limpo ao desativar
            if (logoText != null) logoText.text = LogoString;
        }

        // ── Inicialização ─────────────────────────────────────────────────
        private void InitializeTexts()
        {
            if (logoText     != null) logoText.text     = LogoString;
            if (subtitleText != null) subtitleText.text = SubtitleString;
            if (tapToStartText != null) tapToStartText.text = TapString;

            if (versionText != null && menuConfig != null)
                versionText.text = menuConfig.gameVersion;
        }

        private void LoadSavedStats()
        {
            int highestWave    = PlayerPrefs.GetInt("CK_HighestWave",    0);
            int totalFragments = PlayerPrefs.GetInt("CK_TotalFragments", 0);

            bool hasPlayedBefore = highestWave > 0;
            if (statsContainer != null)
                statsContainer.SetActive(hasPlayedBefore);

            if (highestWaveText != null)
                highestWaveText.text = $"ONDA MÁXIMA: <color=#00FFEA>{highestWave}</color>";

            if (totalFragmentsText != null)
                totalFragmentsText.text = $"FRAGMENTOS: <color=#9B30FF>{totalFragments}</color>";
        }

        // ── Efeito de Glitch Procedural ───────────────────────────────────
        /// <summary>
        /// Substitui caracteres aleatórios do logo por símbolos de "dados corrompidos"
        /// por uma fração de segundo, simulando interferência dimensional.
        /// Zero alocações dentro do loop: usa índices de array pré-alocados.
        /// </summary>
        private IEnumerator GlitchLoop()
        {
            // Buffer de char reutilizado — evita new char[] a cada glitch
            char[] buffer = LogoString.ToCharArray();

            while (true)
            {
                yield return new WaitForSecondsRealtime(glitchInterval + Random.Range(-0.5f, 1.5f));

                if (logoText == null) yield break;

                // Número de caracteres a glitchar (1 a 3)
                int glitchCount = Random.Range(1, 4);

                // Aplicar glitch
                for (int i = 0; i < glitchCount; i++)
                {
                    int idx = Random.Range(0, buffer.Length);
                    buffer[idx] = GlitchChars[Random.Range(0, GlitchChars.Length)];
                }

                logoText.text = new string(buffer);

                yield return new WaitForSecondsRealtime(glitchDuration);

                // Restaurar
                System.Array.Copy(LogoString.ToCharArray(), buffer, buffer.Length);
                logoText.text = LogoString;
            }
        }

        // ── Piscada do Prompt de Início ────────────────────────────────────
        private IEnumerator BlinkPrompt()
        {
            if (tapToStartText == null) yield break;

            while (true)
            {
                tapToStartText.gameObject.SetActive(true);
                yield return new WaitForSecondsRealtime(blinkInterval);
                tapToStartText.gameObject.SetActive(false);
                yield return new WaitForSecondsRealtime(blinkInterval * 0.6f);
            }
        }
    }
}
