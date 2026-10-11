using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Text;

namespace CatKeeper
{
    public class CatHUDWidget : MonoBehaviour
    {
        [Header("Archetype Icon")]
        [SerializeField] private Image catIconImage;
        [SerializeField] private TextMeshProUGUI catNameText;
        [SerializeField] private Image statusBorderGlow;

        [Header("Bastet Shield Bar")]
        [SerializeField] private GameObject shieldBarRoot;
        [SerializeField] private Image shieldFillImage;
        [SerializeField] private TextMeshProUGUI shieldValueText;

        [Header("Visual Feedback Colors")]
        [SerializeField] private Color normalGlowColor = new Color(0f, 0.95f, 1f, 0.8f);
        [SerializeField] private Color alertGlowColor = new Color(1f, 0.15f, 0.2f, 1f);

        private float targetShieldFill = 1f;
        private float currentShieldFill = 1f;
        private StringBuilder sb = new StringBuilder(16);

        private void OnEnable()
        {
            if (CatSystem.Instance != null)
            {
                CatSystem.OnCatStateChanged += HandleCatStateChanged;
            }
        }

        private void OnDisable()
        {
            CatSystem.OnCatStateChanged -= HandleCatStateChanged;
        }

        private void Update()
        {
            // Lerp suave da barra de escudo para evitar saltos secos
            if (shieldBarRoot != null && shieldBarRoot.activeSelf && Mathf.Abs(currentShieldFill - targetShieldFill) > 0.005f)
            {
                currentShieldFill = Mathf.Lerp(currentShieldFill, targetShieldFill, Time.unscaledDeltaTime * 8f);
                if (shieldFillImage != null)
                    shieldFillImage.fillAmount = currentShieldFill;
            }
        }

        public void SetArchetype(CatArchetypeSO archetype)
        {
            if (archetype == null) return;

            if (catNameText != null)
                catNameText.text = archetype.ArchetypeName;

            bool isBastet = archetype.ArchetypeName.Contains("BASTET");
            if (shieldBarRoot != null)
                shieldBarRoot.SetActive(isBastet);

            if (isBastet)
            {
                targetShieldFill = 1f;
                currentShieldFill = 1f;
                UpdateShieldText(80, 80);
            }
        }

        public void UpdateShield(float current, float max)
        {
            if (max <= 0f) return;
            targetShieldFill = Mathf.Clamp01(current / max);
            UpdateShieldText((int)current, (int)max);
        }

        private void UpdateShieldText(int cur, int max)
        {
            if (shieldValueText == null) return;
            sb.Clear();
            sb.Append(cur).Append("/").Append(max);
            shieldValueText.SetText(sb);
        }

        private void HandleCatStateChanged(CatSystem.CatState state)
        {
            if (statusBorderGlow == null) return;

            if (state == CatSystem.CatState.Captured)
            {
                statusBorderGlow.color = alertGlowColor;
            }
            else
            {
                statusBorderGlow.color = normalGlowColor;
            }
        }
    }
}
