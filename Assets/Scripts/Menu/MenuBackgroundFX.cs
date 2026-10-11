// ═══════════════════════════════════════════════════════════════════════════
// MenuBackgroundFX.cs
// Attach : GameObject "Background_FX" na cena MainMenu.unity.
//
// Produz o ambiente visual cyberpunk do menu principal:
//   • Pulsação lenta da luz ambiente (sem Animator — procedural)
//   • Partículas de "dados flutuantes" em loop contínuo
//   • Reação ao estado do menu (cores mudam por painel)
//   • Zero allocations em Update
// ═══════════════════════════════════════════════════════════════════════════

using UnityEngine;
using UnityEngine.UI;

namespace CatKeeper.Menu
{
    [RequireComponent(typeof(CanvasGroup))]
    public class MenuBackgroundFX : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────────────────
        [Header("Pulsação de Luz")]
        [SerializeField] private Image  backgroundGradient;
        [SerializeField] private float  pulseSpeed    = 0.4f;
        [SerializeField] private float  pulseMinAlpha = 0.6f;
        [SerializeField] private float  pulseMaxAlpha = 1.0f;

        [Header("Partículas de Dados")]
        [SerializeField] private ParticleSystem dataParticles;

        [Header("Cores por Estado do Menu")]
        [SerializeField] private Color colorTitle    = new Color(0.00f, 0.61f, 0.80f);   // ciano
        [SerializeField] private Color colorMapSelect = new Color(0.61f, 0.19f, 1.00f);  // roxo
        [SerializeField] private Color colorOptions  = new Color(0.20f, 0.70f, 0.30f);   // verde
        [SerializeField] private Color colorCredits  = new Color(0.80f, 0.40f, 0.00f);   // âmbar

        [Header("Transição de Cor")]
        [SerializeField] private float colorTransitionSpeed = 2f;

        // ── Runtime ───────────────────────────────────────────────────────
        private Color   _currentTargetColor;
        private float   _pulseTime;

        // ── Unity ─────────────────────────────────────────────────────────
        private void OnEnable()
        {
            MainMenuManager.OnMenuStateChanged += HandleMenuStateChanged;
            _currentTargetColor = colorTitle;
        }

        private void OnDisable()
        {
            MainMenuManager.OnMenuStateChanged -= HandleMenuStateChanged;
        }

        private void Update()
        {
            TickPulse();
            TickColorTransition();
        }

        // ── Pulsação ──────────────────────────────────────────────────────
        /// <summary>
        /// Pulsação senoidal da opacidade do gradiente de fundo.
        /// Simula o "batimento" dimensional do mundo do jogo.
        /// Zero allocations — apenas aritmética de float.
        /// </summary>
        private void TickPulse()
        {
            if (backgroundGradient == null) return;

            _pulseTime += Time.unscaledDeltaTime * pulseSpeed;
            float alpha = Mathf.Lerp(pulseMinAlpha, pulseMaxAlpha,
                                     (Mathf.Sin(_pulseTime) + 1f) * 0.5f);

            Color c = backgroundGradient.color;
            c.a = alpha;
            backgroundGradient.color = c;
        }

        // ── Transição de Cor ──────────────────────────────────────────────
        private void TickColorTransition()
        {
            if (backgroundGradient == null) return;

            Color current = backgroundGradient.color;
            Color target  = _currentTargetColor;
            target.a      = current.a;   // preserva alpha da pulsação

            backgroundGradient.color = Color.Lerp(current, target,
                                                  Time.unscaledDeltaTime * colorTransitionSpeed);
        }

        // ── Reação ao Estado ──────────────────────────────────────────────
        private void HandleMenuStateChanged(MainMenuManager.MenuState state)
        {
            _currentTargetColor = state switch
            {
                MainMenuManager.MenuState.Title     => colorTitle,
                MainMenuManager.MenuState.MapSelect => colorMapSelect,
                MainMenuManager.MenuState.Options   => colorOptions,
                MainMenuManager.MenuState.Credits   => colorCredits,
                _                                   => colorTitle
            };

            // Ajusta emissão das partículas conforme o painel ativo
            if (dataParticles != null)
            {
                var main = dataParticles.main;
                main.startColor = new ParticleSystem.MinMaxGradient(_currentTargetColor);
            }
        }
    }
}
