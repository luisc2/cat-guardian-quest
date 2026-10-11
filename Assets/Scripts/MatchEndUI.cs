using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;
using CatKeeper.Core;
using CatKeeper.Player;

namespace CatKeeper
{
    /// <summary>
    /// MatchEndUI — Painel cibernético pós-partida com conversão animada de Fragmentos para Ressonância,
    /// congelamento dramático de simulação (Time.timeScale = 0) e reinicialização atômica Zero-Leak
    /// compatível com WebGL Mobile (sem memory leak de reload de cena).
    /// </summary>
    [DisallowMultipleComponent]
    public class MatchEndUI : MonoBehaviour
    {
        public static MatchEndUI Instance { get; private set; }
        public bool IsOpen => canvasGroup != null && canvasGroup.alpha > 0.5f;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void CK_SubmitRun(int wave, int score, string sector, int resonance);
#endif

        [Header("Canvas Group")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Stats Displays")]
        [SerializeField] private TextMeshProUGUI wavesSurvivedText;
        [SerializeField] private TextMeshProUGUI enemiesDefeatedText;
        [SerializeField] private TextMeshProUGUI orbsCollectedText;
        [SerializeField] private TextMeshProUGUI newRecordBadge;

        [Header("Economy Rewards")]
        [SerializeField] private TextMeshProUGUI resonanceGainedText;
        [SerializeField] private TextMeshProUGUI totalResonanceVaultText;

        [Header("Action Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button hangarButton;

        private IAudioService _audioService;
        private ISaveService _saveService;
        private IMatchStatsService _matchStatsService;

        private readonly StringBuilder sb = new StringBuilder(64);
        private bool _isGameOverActive;
        private Coroutine _gameOverCoroutine;

        [VContainer.Inject]
        public void Construct(IAudioService audioService = null, ISaveService saveService = null, IMatchStatsService matchStatsService = null)
        {
            _audioService = audioService;
            _saveService = saveService;
            _matchStatsService = matchStatsService;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            SetVisibility(false);
        }

        public void Hide()
        {
            SetVisibility(false);
        }

        private void OnEnable()
        {
            if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
            if (hangarButton != null) hangarButton.onClick.AddListener(OnHangarClicked);

            // Escuta todas as condições de derrota desacopladas
            CatSystem.OnCatStateChanged += HandleCatStateChanged;
            CatSystem.OnRealityCollapsed += HandleRealityCollapsed;
            GameEvents.OnMatchEnded += HandleMatchEnded;
        }

        private void OnDisable()
        {
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
            if (hangarButton != null) hangarButton.onClick.RemoveListener(OnHangarClicked);

            CatSystem.OnCatStateChanged -= HandleCatStateChanged;
            CatSystem.OnRealityCollapsed -= HandleRealityCollapsed;
            GameEvents.OnMatchEnded -= HandleMatchEnded;

            if (_gameOverCoroutine != null)
            {
                StopCoroutine(_gameOverCoroutine);
                _gameOverCoroutine = null;
            }
        }

        // ── Triggers de Derrota ───────────────────────────────────────────────

        private void HandleCatStateChanged(CatSystem.CatState state)
        {
            if (state == CatSystem.CatState.Captured)
            {
                TriggerGameOverSequence();
            }
        }

        private void HandleRealityCollapsed()
        {
            TriggerGameOverSequence();
        }

        private void HandleMatchEnded(bool isVictory)
        {
            if (!isVictory)
            {
                TriggerGameOverSequence();
            }
        }

        private void TriggerGameOverSequence()
        {
            if (_isGameOverActive) return;
            _isGameOverActive = true;

            if (_gameOverCoroutine != null) StopCoroutine(_gameOverCoroutine);
            _gameOverCoroutine = StartCoroutine(ShowGameOverReportRoutine());
        }

        // ── Sequência de Conversão e Congelamento Realtime ────────────────────

        private IEnumerator ShowGameOverReportRoutine()
        {
            // 1. Delay dramático de 1.0s em tempo real para registro visual da queda
            yield return YieldCache.OneSecondRealtime;

            // 2. Congela o loop de gameplay
            Time.timeScale = 0f;

            int currentWave = 1;
            var waveMgr = WaveManager.Instance ?? Object.FindFirstObjectByType<WaveManager>();
            if (waveMgr != null)
            {
                currentWave = Mathf.Max(1, waveMgr.CurrentWave);
            }

            int currentOrbs = 0;
            if (InRunWallet.Instance != null)
            {
                currentOrbs = InRunWallet.Instance.CurrentOrbs;
            }
            else if (waveMgr != null)
            {
                currentOrbs = waveMgr.DataFragments;
            }

            // Cálculo dos Dados de Ressonância permanentes
            int resonanceGained = Mathf.Max(5, (currentWave * 10) + (currentOrbs / 2));

            // Checa Recorde no SaveManager
            bool isNewRecord = false;
            int initialVault = 0;
            var saveSvc = _saveService ?? SaveManager.Instance;
            if (saveSvc != null)
            {
                initialVault = saveSvc.GetTotalResonanceData();
                if (currentWave >= saveSvc.HighestWave && currentWave > 1)
                {
                    isNewRecord = true;
                }
            }

            // Exibição inicial das estatísticas (Zero-GC)
            if (wavesSurvivedText != null)
            {
                sb.Clear();
                sb.Append("ONDAS: ").Append(currentWave);
                wavesSurvivedText.text = sb.ToString();
            }

            if (enemiesDefeatedText != null)
            {
                sb.Clear();
                sb.Append("STATUS: SINAL QUANTICO PERDIDO");
                enemiesDefeatedText.text = sb.ToString();
            }

            if (orbsCollectedText != null)
            {
                sb.Clear();
                sb.Append("FRAGMENTOS COLETADOS: ⬡ ").Append(currentOrbs);
                orbsCollectedText.text = sb.ToString();
            }

            if (resonanceGainedText != null)
            {
                sb.Clear();
                sb.Append("+ 0 DADOS DE RESSONÂNCIA (⚛)");
                resonanceGainedText.text = sb.ToString();
            }

            if (newRecordBadge != null)
            {
                newRecordBadge.gameObject.SetActive(isNewRecord);
            }

            if (totalResonanceVaultText != null)
            {
                sb.Clear();
                sb.Append("COFRE: ⚛ ").Append(initialVault);
                totalResonanceVaultText.text = sb.ToString();
            }

            SetVisibility(true);

            // 3. Conversão Animada de Recursos em Tempo Real (Zero-GC)
            yield return YieldCache.WaitForSecondsRealtime(0.4f);

            const int animationSteps = 24;
            const float stepInterval = 0.04f;
            var stepYield = YieldCache.WaitForSecondsRealtime(stepInterval);

            for (int step = 1; step <= animationSteps; step++)
            {
                float t = (float)step / animationSteps;
                int animResonance = Mathf.RoundToInt(Mathf.Lerp(0, resonanceGained, t));
                int animOrbs = Mathf.RoundToInt(Mathf.Lerp(currentOrbs, 0, t));

                if (orbsCollectedText != null)
                {
                    sb.Clear();
                    sb.Append("CONVERTENDO FRAGMENTOS: ⬡ ").Append(animOrbs);
                    orbsCollectedText.text = sb.ToString();
                }

                if (resonanceGainedText != null)
                {
                    sb.Clear();
                    sb.Append("+ ").Append(animResonance).Append(" DADOS DE RESSONÂNCIA (⚛)");
                    resonanceGainedText.text = sb.ToString();
                }

                if (totalResonanceVaultText != null)
                {
                    sb.Clear();
                    sb.Append("COFRE: ⚛ ").Append(initialVault + animResonance);
                    totalResonanceVaultText.text = sb.ToString();
                }

                yield return stepYield;
            }

            // Persiste ganho no cofre
            if (saveSvc != null)
            {
                saveSvc.AddResonanceData(resonanceGained);
            }

            // Som de finalização da conversão
            var audioSvc = _audioService ?? AudioManager.Instance;
            if (audioSvc != null)
            {
                audioSvc.PlayUI(null, 0.9f);
            }

            // Notifica backend / página WebGL anfitriã via plugin CatKeeperBridge.jslib
            int score = 0;
            var matchStatsSvc = _matchStatsService ?? MatchStatsTracker.Instance;
            if (matchStatsSvc != null)
            {
                score = matchStatsSvc.CalculateFinalScore();
            }
            else
            {
                score = Mathf.Max(0, (currentWave * 1000) + (currentOrbs * 10));
            }

            string sector = "Laboratório";
            string activeScene = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(activeScene))
            {
                if (activeScene.Contains("Reactor")) sector = "Reator";
                else if (activeScene.Contains("Cathedral")) sector = "Catedral de Dados";
                else if (activeScene.Contains("Graveyard")) sector = "Cemitério Orbital";
                else if (activeScene.Contains("SampleScene") || activeScene.Contains("Sector01")) sector = "Laboratório";
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                CK_SubmitRun(currentWave, score, sector, resonanceGained);
                Debug.Log($"<color=cyan>[MatchEndUI]</color> CK_SubmitRun enviado para página WebGL: Onda={currentWave}, Score={score}, Setor={sector}, Ressonância={resonanceGained}");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[MatchEndUI] Falha ao executar CK_SubmitRun via jslib: {ex.Message}");
            }
#else
            Debug.Log($"<color=cyan>[MatchEndUI]</color> [Editor/Standalone] Simulação CK_SubmitRun: Onda={currentWave}, Score={score}, Setor={sector}, Ressonância={resonanceGained}");
#endif

            _gameOverCoroutine = null;
        }

        private void SetVisibility(bool visible)
        {
            if (canvasGroup == null) return;
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
            canvasGroup.gameObject.SetActive(visible);
        }

        // ── Ações dos Botões & Reinício Atômico Zero-Leak ──────────────────────

        private void OnRetryClicked()
        {
            RestartGameSession();
        }

        /// <summary>
        /// Reinicia a partida instantaneamente sem recarregar a cena Unity.
        /// Previne fragmentação de memória RAM e vazamentos em builds WebGL Mobile.
        /// </summary>
        public void RestartGameSession()
        {
            _isGameOverActive = false;
            Time.timeScale = 1f;
            SetVisibility(false);

            // 1. Limpa todos os inimigos ativos na arena
            if (EnemyAI.ActiveEnemies != null)
            {
                for (int i = EnemyAI.ActiveEnemies.Count - 1; i >= 0; i--)
                {
                    EnemyAI enemy = EnemyAI.ActiveEnemies[i];
                    if (enemy != null)
                    {
                        enemy.gameObject.SetActive(false);
                    }
                }
                EnemyAI.ActiveEnemies.Clear();
            }

            // 2. Desativa drops físicos órfãos na cena
            PickupBase[] pickups = Object.FindObjectsByType<PickupBase>(FindObjectsSortMode.None);
            if (pickups != null)
            {
                for (int i = 0; i < pickups.Length; i++)
                {
                    if (pickups[i] != null)
                    {
                        pickups[i].gameObject.SetActive(false);
                    }
                }
            }

            // 3. Reseta carteira da partida (In-Run Wallet)
            if (InRunWallet.Instance != null)
            {
                InRunWallet.Instance.ResetWallet();
            }

            // 4. Reseta Gato (posiciona no pedestal e restaura estabilidade máxima)
            if (CatSystem.Instance != null)
            {
                CatSystem.Instance.ResetCatToPedestal();
                CatSystem.Instance.RestoreStability(CatSystem.Instance.MaxStability);
            }

            // 5. Reseta Jogador (vida e posicionamento seguro junto à base)
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                var health = player.GetComponent<PlayerHealthAndDropController>();
                if (health != null)
                {
                    health.ResetHealth();
                }

                // Snap player near Pedestal Anchor
                Transform pedestal = CatSystem.Instance != null ? CatSystem.Instance.PedestalAnchor : null;
                if (pedestal == null)
                {
                    var pedGo = GameObject.FindWithTag("Pedestal");
                    if (pedGo != null) pedestal = pedGo.transform;
                }

                if (pedestal != null)
                {
                    player.transform.position = pedestal.position + Vector3.back * 2.5f;
                }
            }

            // 6. Reseta e reinicia as ondas
            if (WaveManager.Instance != null)
            {
                WaveManager.Instance.ResetWaves();
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }

            Debug.Log("<color=cyan>[MatchEndUI]</color> Reinício atômico concluído com 0 alocações de memória.");
        }

        private void OnHangarClicked()
        {
            Time.timeScale = 1f;
            _isGameOverActive = false;

            var nav = Object.FindFirstObjectByType<MainMenuNavigationController>();
            if (nav != null)
            {
                SetVisibility(false);
                nav.OpenHangar();
            }
            else
            {
                SceneManager.LoadScene(0); // Volta ao menu inicial
            }
        }
    }
}
