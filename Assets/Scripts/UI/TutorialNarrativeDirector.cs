using System;
using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

namespace CatKeeper.Tutorial
{
    public enum TutorialStep
    {
        None,
        MoveToCat,
        HoldCatTradeoff,
        ReturnCatToPedestal,
        DefendAnchor,
        Completed
    }

    public class TutorialNarrativeDirector : MonoBehaviour
    {
        public static TutorialNarrativeDirector Instance { get; private set; }

        private const string TutorialPrefKey = "CK_TutorialCompleted_v1";

        [Header("UI Hologram References")]
        [SerializeField] private CanvasGroup _hologramCanvasGroup;
        [SerializeField] private TextMeshProUGUI _dialogueText;
        [SerializeField] private TextMeshProUGUI _instructionSubtitleText;
        [SerializeField] private Button _skipButton;

        [Header("Audio")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _transmissionBeep;
        [SerializeField] private AudioClip _objectiveCompleteClip;

        [Header("Spawn for Step 3")]
        [SerializeField] private GameObject _tutorialDummyEnemyPrefab;
        [SerializeField] private Transform _dummySpawnPoint;

        private TutorialStep _currentStep = TutorialStep.None;
        private bool _isTutorialActive = false;

        public TutorialStep CurrentStep => _currentStep;
        public bool IsTutorialActive => _isTutorialActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Se o jogador já completou o tutorial no passado, desativa imediatamente
            if (PlayerPrefs.GetInt(TutorialPrefKey, 0) == 1)
            {
                gameObject.SetActive(false);
                return;
            }

            if (_skipButton != null)
            {
                _skipButton.onClick.AddListener(SkipTutorial);
            }
        }

        private void Start()
        {
            // Bloqueia o início automático do WaveManager
            if (WaveManager.Instance != null)
            {
                WaveManager.Instance.CancelInvoke("BeginWaves");
            }

            StartCoroutine(TutorialSequenceRoutine());
        }

        private IEnumerator TutorialSequenceRoutine()
        {
            _isTutorialActive = true;
            ShowUI(true);

            // PASSO 1: O Contexto
            SetDialogue("TRANSMISSÃO DE EMERGÊNCIA", "A Fenda do Void se abriu. O Gato Quântico é a última Âncora da nossa realidade.");
            yield return new WaitForSeconds(3.5f);

            _currentStep = TutorialStep.MoveToCat;
            SetDialogue("DIRETIVA 01", "Aproxime-se do Pedestal e RESGATE o Gato Quântico.");

            // Espera o jogador pegar o gato
            while (CatSystem.Instance != null && CatSystem.Instance.State != CatSystem.CatState.Held)
            {
                yield return null;
            }

            PlaySound(_objectiveCompleteClip);

            // PASSO 2: O Trade-off
            _currentStep = TutorialStep.HoldCatTradeoff;
            SetDialogue("SISTEMAS SOBRECARREGADOS", "Com o Gato nos braços, a Aura Quântica te regenera, mas você NÃO PODE ATIRAR.");
            
            // Aguarda 3 segundos OU até o jogador dropar o gato antecipadamente
            float tradeoffTimer = 3.0f;
            while (tradeoffTimer > 0f && CatSystem.Instance != null && CatSystem.Instance.State == CatSystem.CatState.Held)
            {
                tradeoffTimer -= Time.deltaTime;
                yield return null;
            }

            _currentStep = TutorialStep.ReturnCatToPedestal;
            SetDialogue("DIRETIVA 02", "Coloque o Gato de volta no Pedestal para reativar seu armamento.");

            // Espera o jogador devolver o gato ao pedestal
            while (CatSystem.Instance != null && CatSystem.Instance.State == CatSystem.CatState.Held)
            {
                yield return null;
            }

            PlaySound(_objectiveCompleteClip);

            // PASSO 3: O Primeiro Invasor
            _currentStep = TutorialStep.DefendAnchor;
            SetDialogue("ALERTA DE INVASÃO", "Uma anomalia do Void detectada! Use a mira para ELIMINÁ-LA antes que ela roube a Âncora.");

            GameObject dummy = null;
            if (_tutorialDummyEnemyPrefab != null && _dummySpawnPoint != null)
            {
                // Instancia o inimigo de teste (Nota: como não vem do pool, o prefab deve ter script para se auto-destruir ao morrer ou o EnemyHealth deve rodar Destroy)
                dummy = Instantiate(_tutorialDummyEnemyPrefab, _dummySpawnPoint.position, _dummySpawnPoint.rotation);
                
                // Força o inimigo a buscar o pedestal (caso o componente precise de um empurrão inicial)
                var enemyAI = dummy.GetComponent<EnemyAI>();
                if (enemyAI != null) enemyAI.enabled = true;
            }

            // Aguarda o inimigo ser derrotado (se o GameObject foi destruído ou desativado pelo Pool)
            while (dummy != null && dummy.activeInHierarchy)
            {
                yield return null;
            }

            PlaySound(_objectiveCompleteClip);

            // FINALIZAÇÃO
            _currentStep = TutorialStep.Completed;
            SetDialogue("ESTABILIDADE RESTAURADA", "As hordas do Void estão se aproximando. Sobreviva a todo custo.");
            yield return new WaitForSeconds(2.5f);

            CompleteTutorial();
        }

        private void SetDialogue(string title, string subtitle)
        {
            if (_dialogueText != null) _dialogueText.text = title;
            if (_instructionSubtitleText != null) _instructionSubtitleText.text = subtitle;
            PlaySound(_transmissionBeep);
        }

        private void PlaySound(AudioClip clip)
        {
            if (_audioSource != null && clip != null)
            {
                _audioSource.PlayOneShot(clip);
            }
        }

        private void ShowUI(bool show)
        {
            if (_hologramCanvasGroup != null)
            {
                _hologramCanvasGroup.alpha = show ? 1f : 0f;
                _hologramCanvasGroup.interactable = show;
                _hologramCanvasGroup.blocksRaycasts = show;
            }
        }

        public void SkipTutorial()
        {
            StopAllCoroutines();
            CompleteTutorial();
        }

        private void CompleteTutorial()
        {
            PlayerPrefs.SetInt(TutorialPrefKey, 1);
            PlayerPrefs.Save();

            _isTutorialActive = false;
            ShowUI(false);

            // Inicia o jogo principal via WaveManager (substitui o GameManager que não existe na nossa base)
            if (WaveManager.Instance != null)
            {
                WaveManager.Instance.BeginWaves();
            }

            gameObject.SetActive(false);
        }
    }
}
