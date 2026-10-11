using UnityEngine;
using UnityEngine.UI;

namespace CatKeeper.Controls
{
    /// <summary>
    /// Builder ergonômico para telas mobile: organiza ações em leque radial
    /// sem bloquear a visão inferior da arena.
    /// </summary>
    public sealed class CyberpunkControlsBuilder : MonoBehaviour
    {
        [Header("Anchor & Radial Placement")]
        [SerializeField] private RectTransform _controlsRoot;
        [SerializeField] private RectTransform _fireOrAimHub;
        [SerializeField] private RectTransform _btnDash;
        [SerializeField] private RectTransform _btnDropCat;
        [SerializeField] private RectTransform _btnEmp;
        [SerializeField] private RectTransform _btnReload;
        [SerializeField] private RectTransform _btnShoot;

        [Header("Radius & Angles")]
        [SerializeField] private float _arcRadius = 145f;
        [SerializeField] private Vector2 _pivotOffset = new Vector2(-120f, 120f);

        private void Start()
        {
            RebuildErgonomicArc();
        }

        [ContextMenu("Apply Ergonomic Arc Layout")]
        public void RebuildErgonomicArc()
        {
            if (_controlsRoot == null) return;

            // Âncora inferior direita padrão mobile
            _controlsRoot.anchorMin = new Vector2(1f, 0f);
            _controlsRoot.anchorMax = new Vector2(1f, 0f);
            _controlsRoot.pivot = new Vector2(1f, 0f);
            _controlsRoot.anchoredPosition = _pivotOffset;

            // Posicionamento angular ergonômico em arco (Graus: 90° = cima, 180° = esquerda)
            // Dash e EMP ganham destaque e raio confortável; Shoot manual fica compacto
            PositionRadialButton(_btnDash, 155f, _arcRadius, new Vector2(96f, 96f));
            PositionRadialButton(_btnEmp, 120f, _arcRadius * 1.1f, new Vector2(90f, 90f));
            PositionRadialButton(_btnShoot, 195f, _arcRadius * 0.95f, new Vector2(88f, 88f));
            PositionRadialButton(_btnDropCat, 88f, _arcRadius * 1.05f, new Vector2(90f, 90f));
            PositionRadialButton(_btnReload, 52f, _arcRadius * 0.92f, new Vector2(88f, 88f));

            ApplyCyberpunkVisualTheme(_btnDash, new Color(1f, 0.55f, 0.15f, 0.85f));   // Laranja Adrenalina Dash
            ApplyCyberpunkVisualTheme(_btnEmp, new Color(0.75f, 0.28f, 1f, 0.85f));    // Violeta Pulso EMP
            ApplyCyberpunkVisualTheme(_btnShoot, new Color(1f, 0.25f, 0.35f, 0.50f));  // Vermelho sutil (Tiro manual secundário)
            ApplyCyberpunkVisualTheme(_btnDropCat, new Color(1f, 0.85f, 0.2f, 0.75f)); // Âmbar Âncora
            ApplyCyberpunkVisualTheme(_btnReload, new Color(0.12f, 0.9f, 0.65f, 0.75f)); // Turquesa Recarga
        }

        private void PositionRadialButton(RectTransform target, float angleDeg, float radius, Vector2 sizeDelta)
        {
            if (target == null) return;

            float rad = angleDeg * Mathf.Deg2Rad;
            Vector2 pos = new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);
            target.anchoredPosition = pos;
            target.sizeDelta = sizeDelta;
        }

        private void ApplyCyberpunkVisualTheme(RectTransform btnRect, Color glowColor)
        {
            if (btnRect == null) return;

            var img = btnRect.GetComponent<Image>();
            if (img != null)
            {
                img.color = glowColor;
            }
        }
    }
}
