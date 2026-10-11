using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.UI
{
    public class EvacuationWarningUI : MonoBehaviour
    {
        [Header("UI Canvas Groups & Banners")]
        [SerializeField] private CanvasGroup _warningBannerCanvasGroup;
        [SerializeField] private Image _timerFillBar;
        [SerializeField] private TextMeshProUGUI _timerText;
        [SerializeField] private TextMeshProUGUI _warningMessageText;

        [Header("Off-Screen Direction Arrow")]
        [SerializeField] private RectTransform _targetArrowRect;
        [SerializeField] private CanvasGroup _arrowCanvasGroup;
        [SerializeField] private float _screenEdgePadding = 60f;

        [Header("Colors & Animation")]
        [SerializeField] private Color _normalWarningColor = new Color(1f, 0.6f, 0.1f, 1f); // Âmbar
        [SerializeField] private Color _criticalColor = new Color(1f, 0.15f, 0.15f, 1f);      // Vermelho Alerta
        [SerializeField] private float _criticalThreshold = 4.0f; // Últimos 4 segundos
        [SerializeField] private float _pulseSpeed = 8.0f;

        private Camera _mainCamera;
        private bool _isEvacuationActive = false;
        private float _currentRemainingTime = 0f;
        private float _maxDuration = 12f;

        // Cache para Zero-GC de texto
        private readonly StringBuilder _stringBuilder = new StringBuilder(16);

        private void Awake()
        {
            _mainCamera = Camera.main;
            ToggleHUD(false);
        }

        private void OnEnable()
        {
            if (CatPedestalNetwork.Instance != null)
            {
                CatPedestalNetwork.Instance.OnRelocationStateChanged += HandleRelocationStateChanged;
                CatPedestalNetwork.Instance.OnEvacuationTimerTick += HandleTimerTick;
            }
        }

        private void OnDisable()
        {
            if (CatPedestalNetwork.Instance != null)
            {
                CatPedestalNetwork.Instance.OnRelocationStateChanged -= HandleRelocationStateChanged;
                CatPedestalNetwork.Instance.OnEvacuationTimerTick -= HandleTimerTick;
            }
        }

        private void Update()
        {
            if (!_isEvacuationActive) return;

            UpdateArrowPosition();
            AnimateCriticalState();
        }

        private void HandleRelocationStateChanged(bool active)
        {
            _isEvacuationActive = active;
            ToggleHUD(active);
        }

        private void HandleTimerTick(float remainingTime, float maxTime)
        {
            _currentRemainingTime = remainingTime;
            _maxDuration = maxTime;

            if (_timerFillBar != null)
            {
                _timerFillBar.fillAmount = Mathf.Clamp01(remainingTime / maxTime);
            }

            if (_timerText != null)
            {
                // Formatação rápida sem alocar lixo de string
                _stringBuilder.Clear();
                _stringBuilder.Append((int)remainingTime);
                _stringBuilder.Append('.');
                _stringBuilder.Append((int)((remainingTime * 10) % 10));
                _stringBuilder.Append('s');
                _timerText.SetText(_stringBuilder);
            }

            // Alterna cor conforme a urgência
            Color activeColor = remainingTime <= _criticalThreshold ? _criticalColor : _normalWarningColor;
            if (_timerFillBar != null) _timerFillBar.color = activeColor;
            if (_timerText != null) _timerText.color = activeColor;
        }

        private void ToggleHUD(bool visible)
        {
            if (_warningBannerCanvasGroup != null)
            {
                _warningBannerCanvasGroup.alpha = visible ? 1f : 0f;
                _warningBannerCanvasGroup.interactable = visible;
                _warningBannerCanvasGroup.blocksRaycasts = false;
            }

            if (_arrowCanvasGroup != null)
            {
                _arrowCanvasGroup.alpha = visible ? 1f : 0f;
            }
        }

        // Guia visual na tela para o jogador saber para onde correr
        private void UpdateArrowPosition()
        {
            if (_targetArrowRect == null || _mainCamera == null || CatPedestalNetwork.Instance == null)
                return;

            Transform targetPedestal = CatPedestalNetwork.Instance.CurrentSnapTransform;
            if (targetPedestal == null) return;

            Vector3 screenPos = _mainCamera.WorldToScreenPoint(targetPedestal.position);
            bool isBehind = screenPos.z < 0;

            // Se o pedestal estiver visível e confortável no centro da tela, oculta a seta
            bool isOffScreen = isBehind || 
                               screenPos.x < _screenEdgePadding || 
                               screenPos.x > Screen.width - _screenEdgePadding || 
                               screenPos.y < _screenEdgePadding || 
                               screenPos.y > Screen.height - _screenEdgePadding;

            if (_arrowCanvasGroup != null)
            {
                _arrowCanvasGroup.alpha = isOffScreen ? 1f : 0f;
            }

            if (!isOffScreen) return;

            if (isBehind)
            {
                screenPos.x = Screen.width - screenPos.x;
                screenPos.y = Screen.height - screenPos.y;
            }

            // Clampa a seta nas bordas com padding seguro para mobile (evita notch e ilha dinâmica)
            float clampedX = Mathf.Clamp(screenPos.x, _screenEdgePadding, Screen.width - _screenEdgePadding);
            float clampedY = Mathf.Clamp(screenPos.y, _screenEdgePadding, Screen.height - _screenEdgePadding);

            _targetArrowRect.position = new Vector3(clampedX, clampedY, 0f);

            // Roda a seta na direção do alvo
            Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 dir = ((Vector2)screenPos - screenCenter).normalized;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            _targetArrowRect.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void AnimateCriticalState()
        {
            if (_currentRemainingTime > _criticalThreshold) return;

            // Pulso tensional no banner quando o tempo está esgotando
            float scale = 1f + Mathf.Sin(Time.time * _pulseSpeed) * 0.05f;
            if (_warningBannerCanvasGroup != null)
            {
                _warningBannerCanvasGroup.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
