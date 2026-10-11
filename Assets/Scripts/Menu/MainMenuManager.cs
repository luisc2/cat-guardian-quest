// ═══════════════════════════════════════════════════════════════════════════
// MainMenuManager.cs
// Attach : "MainMenuManager" GameObject na cena MainMenu.unity.
//
// Responsabilidades:
//   • FSM dos painéis do menu (Title → MapSelect → Options → Credits)
//   • Zero referências hardcodadas a cenas — usa ScriptableObject de config
//   • Integração com SaveManager para exibir HighestWave e fragmentos salvos
//   • Compatível com o contrato de 5 âncoras das cenas de jogo (não interfere)
//
// Fluxo de navegação:
//   MainMenu.unity
//     └─ TitlePanel     → [INICIAR] → MapSelectPanel
//     └─ MapSelectPanel → [SETOR X] → LoadingPanel → cena do setor
//     └─ OptionsPanel   ← [OPÇÕES]  ← TitlePanel
//     └─ CreditsPanel   ← [CRÉDITOS]← TitlePanel
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatKeeper.Menu
{
    public class MainMenuManager : MonoBehaviour
    {
        // ── Estado do Menu ────────────────────────────────────────────────
        public enum MenuState
        {
            Title,
            MapSelect,
            Options,
            Credits,
            Loading
        }

        // ── Eventos estáticos (UI reativa — sem polling em Update) ────────
        public static event Action<MenuState>  OnMenuStateChanged;
        public static event Action<string>     OnLoadingStarted;   // nome do mapa
        public static event Action<float>      OnLoadingProgress;  // 0-1
        public static event Action             OnLoadingComplete;

        // ── Inspector ─────────────────────────────────────────────────────
        [Header("Configuração")]
        [SerializeField] private MenuConfigSO menuConfig;

        [Header("Painéis (arraste os GameObjects)")]
        [SerializeField] private GameObject panelTitle;
        [SerializeField] private GameObject panelMapSelect;
        [SerializeField] private GameObject panelOptions;
        [SerializeField] private GameObject panelCredits;
        [SerializeField] private GameObject panelLoading;

        [Header("Transição")]
        [SerializeField] private CanvasGroup fadeOverlay;
        [SerializeField] private float fadeDuration = 0.35f;

        // ── Estado ────────────────────────────────────────────────────────
        public  MenuState CurrentState  { get; private set; } = MenuState.Title;
        private MenuState _previousState = MenuState.Title;
        private bool      _isTransitioning;

        // ── Unity ─────────────────────────────────────────────────────────
        private void Awake()
        {
            ValidateReferences();
            SetPanelImmediate(MenuState.Title);
        }

        private void Start()
        {
            // Toca a música configurada no SO automaticamente
            if (menuConfig != null && menuConfig.menuMusicClip != null)
            {
                AudioSource bgm = gameObject.AddComponent<AudioSource>();
                bgm.clip = menuConfig.menuMusicClip;
                bgm.volume = menuConfig.menuMusicVolume;
                bgm.loop = true;
                bgm.Play();
            }

            // Fade-in inicial ao abrir o menu
            StartCoroutine(FadeIn());
        }

        // ── Navegação Pública (botões chamam estes métodos via OnClick) ───

        /// <summary>Título → Seleção de Mapa</summary>
        public void GoToMapSelect()   => ChangeState(MenuState.MapSelect);

        /// <summary>Qualquer painel → Opções</summary>
        public void GoToOptions()     => ChangeState(MenuState.Options);

        /// <summary>Qualquer painel → Créditos</summary>
        public void GoToCredits()     => ChangeState(MenuState.Credits);

        /// <summary>Volta ao painel anterior (botão [VOLTAR])</summary>
        public void GoBack()
        {
            // MapSelect e subpainéis sempre voltam ao Título
            ChangeState(MenuState.Title);
        }

        /// <summary>
        /// Inicia o carregamento de um setor específico.
        /// Chamado por MapSectorButton com o índice da cena no Build Settings.
        /// </summary>
        public void LoadSector(int buildIndex)
        {
            if (_isTransitioning) return;
            if (menuConfig == null)
            {
                Debug.LogError("[MainMenuManager] MenuConfigSO não atribuído!");
                return;
            }

            MapInfo info = menuConfig.GetMapInfo(buildIndex);
            StartCoroutine(LoadSectorRoutine(buildIndex, info.displayName));
        }

        /// <summary>Fecha o aplicativo (botão [SAIR])</summary>
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ── Máquina de Estados ────────────────────────────────────────────
        private void ChangeState(MenuState next)
        {
            if (_isTransitioning || next == CurrentState) return;
            StartCoroutine(TransitionRoutine(next));
        }

        private IEnumerator TransitionRoutine(MenuState next)
        {
            _isTransitioning = true;

            yield return StartCoroutine(FadeOut());

            _previousState = CurrentState;
            CurrentState   = next;

            SetPanelImmediate(next);
            OnMenuStateChanged?.Invoke(next);

            yield return StartCoroutine(FadeIn());

            _isTransitioning = false;
        }

        private void SetPanelImmediate(MenuState state)
        {
            panelTitle?.SetActive(state == MenuState.Title);
            panelMapSelect?.SetActive(state == MenuState.MapSelect);
            panelOptions?.SetActive(state == MenuState.Options);
            panelCredits?.SetActive(state == MenuState.Credits);
            panelLoading?.SetActive(state == MenuState.Loading);
        }

        // ── Carregamento Assíncrono ───────────────────────────────────────
        private IEnumerator LoadSectorRoutine(int buildIndex, string mapName)
        {
            _isTransitioning = true;

            OnLoadingStarted?.Invoke(mapName);
            ChangeState(MenuState.Loading);

            // Espera o fade do painel de loading terminar
            yield return new WaitForSeconds(fadeDuration + 0.1f);

            AsyncOperation op = SceneManager.LoadSceneAsync(buildIndex);
            op.allowSceneActivation = false;

            while (op.progress < 0.9f)
            {
                OnLoadingProgress?.Invoke(op.progress / 0.9f);
                yield return null;
            }

            OnLoadingProgress?.Invoke(1f);
            OnLoadingComplete?.Invoke();

            // Pequena pausa dramática antes de ativar a cena
            yield return new WaitForSeconds(0.5f);

            op.allowSceneActivation = true;
        }

        // ── Fade ─────────────────────────────────────────────────────────
        private IEnumerator FadeOut()
        {
            if (fadeOverlay == null) yield break;

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }
            fadeOverlay.alpha = 1f;
        }

        private IEnumerator FadeIn()
        {
            if (fadeOverlay == null) yield break;

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = 1f - Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }
            fadeOverlay.alpha = 0f;
        }

        // ── Validação ─────────────────────────────────────────────────────
        private void ValidateReferences()
        {
            if (panelTitle    == null) Debug.LogError("[MainMenuManager] panelTitle não atribuído.");
            if (panelMapSelect == null) Debug.LogError("[MainMenuManager] panelMapSelect não atribuído.");
            if (panelOptions  == null) Debug.LogError("[MainMenuManager] panelOptions não atribuído.");
            if (panelCredits  == null) Debug.LogError("[MainMenuManager] panelCredits não atribuído.");
            if (panelLoading  == null) Debug.LogError("[MainMenuManager] panelLoading não atribuído.");
            if (menuConfig    == null) Debug.LogError("[MainMenuManager] MenuConfigSO não atribuído.");
        }
    }
}
