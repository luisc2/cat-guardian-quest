// ═══════════════════════════════════════════════════════════════════════════
// MenuReturnBridge.cs
// Attach : GameObject persistente na cena MainMenu.unity E em cada cena de jogo.
//          (Ou chamar ReturnToMainMenu() via SessionLifecycleManager no GameOver)
//
// Responsabilidade única: voltar para MainMenu.unity de qualquer cena de jogo.
// Integra com o GameEvents.OnReturnedToMainMenu para que o DynamicMusicManager
// faça crossfade para a trilha do menu antes do carregamento.
// ═══════════════════════════════════════════════════════════════════════════

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatKeeper.Menu
{
    public class MenuReturnBridge : MonoBehaviour
    {
        [Header("Configuração")]
        [Tooltip("Nome exato da cena do menu principal no Build Settings.")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        [SerializeField] private float  fadeOutDuration = 0.5f;
        [SerializeField] private CanvasGroup fadeOverlay;

        // ── API Pública ────────────────────────────────────────────────────

        /// <summary>
        /// Carrega o MainMenu com fade e notificação ao barramento de eventos.
        /// Chame de SessionLifecycleManager.TriggerGameOver() ou do botão [MENU].
        /// </summary>
        public void ReturnToMainMenu()
        {
            StartCoroutine(ReturnRoutine());
        }

        private IEnumerator ReturnRoutine()
        {
            // Notifica sistemas reativos (DynamicMusicManager faz crossfade)
            GameEvents.RaiseReturnedToMainMenu();

            // Fade out visual
            if (fadeOverlay != null)
            {
                float elapsed = 0f;
                while (elapsed < fadeOutDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    fadeOverlay.alpha = Mathf.Clamp01(elapsed / fadeOutDuration);
                    yield return null;
                }
            }

            // Garante que o timeScale está normal antes de carregar
            Time.timeScale = 1f;

            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
