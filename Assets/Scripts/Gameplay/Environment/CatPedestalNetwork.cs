using System;
using System.Collections;
using UnityEngine;

namespace CatKeeper
{
    public class CatPedestalNetwork : MonoBehaviour
    {
        public static CatPedestalNetwork Instance { get; private set; }

        [Header("Pedestals Setup")]
        [SerializeField] private PedestalAnchor[] _pedestals;
        [SerializeField] private int _wavesBetweenRelocation = 3;
        [SerializeField] private float _evacuationTimeLimit = 12f;

        [Header("Audio / FX")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _evacuationAlarmClip;
        [SerializeField] private AudioClip _relocationSuccessClip;

        private int _currentPedestalIndex = 0;
        private int _targetPedestalIndex = 0;
        private bool _isRelocationActive = false;
        private Coroutine _evacuationRoutine;

        public PedestalAnchor CurrentPedestal => _pedestals != null && _pedestals.Length > 0 
            ? _pedestals[_currentPedestalIndex] 
            : null;

        public Transform CurrentSnapTransform => CurrentPedestal != null 
            ? CurrentPedestal.CatSnapPoint 
            : transform;

        public bool IsRelocationPending => _isRelocationActive;

        // Eventos C# puros para a UI (Zero-GC)
        public event Action<float, float> OnEvacuationTimerTick; // current, max
        public event Action<bool> OnRelocationStateChanged;      // active/inactive

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializePedestals();
        }

        private void OnEnable()
        {
            WaveManager.OnWaveStarted += HandleWaveAdvanced;
        }

        private void OnDisable()
        {
            WaveManager.OnWaveStarted -= HandleWaveAdvanced;
        }

        private void InitializePedestals()
        {
            if (_pedestals == null || _pedestals.Length == 0) return;

            for (int i = 0; i < _pedestals.Length; i++)
            {
                _pedestals[i].SetVisualState(i == 0 ? PedestalVisualState.Active : PedestalVisualState.Inactive);
            }
            _currentPedestalIndex = 0;
        }

        public void HandleWaveAdvanced(int currentWave)
        {
            // Mapas com 1 pedestal ignoram realocação
            if (_pedestals.Length <= 1) return;

            if (currentWave > 1 && currentWave % _wavesBetweenRelocation == 0)
            {
                StartEvacuationCountdown();
            }
        }

        private void StartEvacuationCountdown()
        {
            if (_isRelocationActive) return;

            // Sorteia próximo pedestal diferente do atual
            do
            {
                _targetPedestalIndex = UnityEngine.Random.Range(0, _pedestals.Length);
            } while (_targetPedestalIndex == _currentPedestalIndex);

            _isRelocationActive = true;
            _pedestals[_currentPedestalIndex].SetVisualState(PedestalVisualState.HazardWarning);
            _pedestals[_targetPedestalIndex].SetVisualState(PedestalVisualState.Active);

            OnRelocationStateChanged?.Invoke(true);

            if (_audioSource != null && _evacuationAlarmClip != null)
            {
                _audioSource.PlayOneShot(_evacuationAlarmClip);
            }

            if (_evacuationRoutine != null) StopCoroutine(_evacuationRoutine);
            _evacuationRoutine = StartCoroutine(EvacuationCountdownRoutine());
        }

        private IEnumerator EvacuationCountdownRoutine()
        {
            float elapsed = _evacuationTimeLimit;

            while (elapsed > 0f)
            {
                elapsed -= Time.deltaTime;
                OnEvacuationTimerTick?.Invoke(elapsed, _evacuationTimeLimit);
                yield return null;
            }

            // Tempo esgotou: se o gato ainda estiver no pedestal antigo, dano de estabilidade
            if (CatSystem.Instance != null && CatSystem.Instance.State != CatSystem.CatState.Held)
            {
                CatSystem.Instance.TakeStabilityDamage(35f);
            }

            _isRelocationActive = false;
            OnRelocationStateChanged?.Invoke(false);
        }

        // Chamado quando o jogador acopla o gato no pedestal alvo
        public void ConfirmCatPlacedAtTarget()
        {
            if (!_isRelocationActive) return;

            if (_evacuationRoutine != null) StopCoroutine(_evacuationRoutine);

            _pedestals[_currentPedestalIndex].SetVisualState(PedestalVisualState.Inactive);
            _currentPedestalIndex = _targetPedestalIndex;
            _pedestals[_currentPedestalIndex].SetVisualState(PedestalVisualState.Active);

            _isRelocationActive = false;
            OnRelocationStateChanged?.Invoke(false);

            if (_audioSource != null && _relocationSuccessClip != null)
            {
                _audioSource.PlayOneShot(_relocationSuccessClip);
            }

            CatSystem.Instance?.RestoreStability(15f); // Use RestoreStability since RestoreStability was not defined in our CatSystem interface
        }
    }
}
