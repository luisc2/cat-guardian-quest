// ═══════════════════════════════════════════════════════════════════════════
// CreditsPanelUI.cs
// Attach : GameObject "Panel_Credits".
// Scroll automático com conteúdo lido do MenuConfigSO.
// ═══════════════════════════════════════════════════════════════════════════

namespace CatKeeper.Menu
{
    using System.Collections;
    using UnityEngine;
    using UnityEngine.UI;
    using TMPro;

    public class CreditsPanelUI : MonoBehaviour
    {
        [Header("Elementos")]
        [SerializeField] private TMP_Text    creditsText;
        [SerializeField] private ScrollRect  scrollRect;
        [SerializeField] private MenuConfigSO menuConfig;

        [Header("Scroll Automático")]
        [SerializeField] private float autoScrollSpeed = 0.04f;  // unidades por segundo
        [SerializeField] private float delayBeforeScroll = 1.5f;

        private Coroutine _scrollCoroutine;

        private void OnEnable()
        {
            if (creditsText != null && menuConfig != null)
                creditsText.text = menuConfig.creditsText;

            if (scrollRect != null)
                scrollRect.normalizedPosition = new Vector2(0f, 1f);  // topo

            _scrollCoroutine = StartCoroutine(AutoScroll());
        }

        private void OnDisable()
        {
            if (_scrollCoroutine != null) StopCoroutine(_scrollCoroutine);
        }

        private IEnumerator AutoScroll()
        {
            yield return new WaitForSecondsRealtime(delayBeforeScroll);

            if (scrollRect == null) yield break;

            while (scrollRect.normalizedPosition.y > 0.01f)
            {
                float newY = scrollRect.normalizedPosition.y - autoScrollSpeed * Time.unscaledDeltaTime;
                scrollRect.normalizedPosition = new Vector2(0f, Mathf.Max(0f, newY));
                yield return null;
            }
        }
    }
}
