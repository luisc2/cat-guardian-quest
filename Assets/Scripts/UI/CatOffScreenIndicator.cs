using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.UI
{
    /// <summary>
    /// Marcador de borda Zero-GC que aponta para o TAURIEL-01 quando ele está fora da tela.
    /// Inclui distância em metros e pulso holográfico de alerta se inimigos estiverem perto dele.
    /// </summary>
    public sealed class CatOffScreenIndicator : MonoBehaviour
    {
        [Header("Target & Camera")]
        [SerializeField] private Transform _catTarget;
        [SerializeField] private Camera _mainCamera;

        [Header("UI Elements")]
        [SerializeField] private RectTransform _indicatorRoot;
        [SerializeField] private RectTransform _arrowPointer;
        [SerializeField] private TextMeshProUGUI _distanceText;
        [SerializeField] private Image _indicatorImage;

        [Header("Tuning")]
        [SerializeField] private float _screenPadding = 55f;
        [SerializeField] private Color _normalColor = new Color(0f, 0.94f, 1f, 0.9f);       // Ciano Quântico
        [SerializeField] private Color _dangerColor = new Color(1f, 0.05f, 0.35f, 0.95f);   // Magenta Perigo

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private static readonly char[] DistBuffer = new char[8]; // Buffer para formatar número sem GC

        private void Awake()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            _canvas = GetComponentInParent<Canvas>();
            if (_canvas != null) _canvasRect = _canvas.GetComponent<RectTransform>();

            // Inicializa invisível
            if (_indicatorRoot != null) _indicatorRoot.gameObject.SetActive(false);
        }

        public void SetCatTarget(Transform target) => _catTarget = target;

        private void LateUpdate()
        {
            if (_catTarget == null && CatKeeper.CatSystem.Instance != null)
            {
                _catTarget = CatKeeper.CatSystem.Instance.CatWorldTransform;
            }

            if (_catTarget == null || _mainCamera == null || _indicatorRoot == null) return;

            Vector3 worldPos = _catTarget.position;
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldPos);

            // Verifica se está atrás da câmera ou fora da visão da tela
            bool isBehind = screenPos.z < 0f;
            bool isOffScreen = isBehind ||
                               screenPos.x < _screenPadding ||
                               screenPos.x > Screen.width - _screenPadding ||
                               screenPos.y < _screenPadding ||
                               screenPos.y > Screen.height - _screenPadding;

            if (!isOffScreen)
            {
                // Se o gato estiver visível no centro da tela, desliga o marcador
                if (_indicatorRoot.gameObject.activeSelf)
                    _indicatorRoot.gameObject.SetActive(false);
                return;
            }

            if (!_indicatorRoot.gameObject.activeSelf)
                _indicatorRoot.gameObject.SetActive(true);

            if (isBehind)
            {
                screenPos.x = Screen.width - screenPos.x;
                screenPos.y = Screen.height - screenPos.y;
            }

            // Calcula o centro e a direção do vetor na tela
            Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 dir = ((Vector2)screenPos - screenCenter).normalized;

            // Clampa a posição nas bordas da tela respeitando o padding
            float minX = _screenPadding;
            float maxX = Screen.width - _screenPadding;
            float minY = _screenPadding;
            float maxY = Screen.height - _screenPadding;

            Vector2 clampedPos = screenCenter;
            float m = dir.y / (dir.x != 0f ? dir.x : 0.0001f);

            if (dir.x > 0)
                clampedPos = new Vector2(maxX, screenCenter.y + m * (maxX - screenCenter.x));
            else
                clampedPos = new Vector2(minX, screenCenter.y + m * (minX - screenCenter.x));

            if (clampedPos.y > maxY)
                clampedPos = new Vector2(screenCenter.x + (maxY - screenCenter.y) / m, maxY);
            else if (clampedPos.y < minY)
                clampedPos = new Vector2(screenCenter.x + (minY - screenCenter.y) / m, minY);

            // Converte coordenada de tela para o RectTransform da UI
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRect,
                clampedPos,
                _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _mainCamera,
                out Vector2 localPos
            );
            _indicatorRoot.anchoredPosition = localPos;

            // Rotaciona a seta para apontar direto para o gato
            if (_arrowPointer != null)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                _arrowPointer.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            // Distância em metros sem alocação de GC
            if (_distanceText != null)
            {
                float distMeters = Vector3.Distance(_mainCamera.transform.position, worldPos);
                int intDist = Mathf.Clamp((int)distMeters, 0, 999);
                FormatDistanceNoGC(intDist);
            }
        }

        private void FormatDistanceNoGC(int value)
        {
            // Escreve "XXm" diretamente no buffer sem instanciar strings
            int idx = 0;
            if (value >= 100) { DistBuffer[idx++] = (char)('0' + (value / 100)); value %= 100; }
            if (idx > 0 || value >= 10) { DistBuffer[idx++] = (char)('0' + (value / 10)); value %= 10; }
            DistBuffer[idx++] = (char)('0' + value);
            DistBuffer[idx++] = 'm';

            _distanceText.SetCharArray(DistBuffer, 0, idx);
        }

        public void SetDangerState(bool isDanger)
        {
            if (_indicatorImage != null)
                _indicatorImage.color = isDanger ? _dangerColor : _normalColor;
        }
    }
}
