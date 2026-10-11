using UnityEngine;
using TMPro;
using System.Text;
using System.Collections;

namespace CatKeeper
{
    public class InRunWalletHUD : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI orbsCountText;
        [SerializeField] private Transform orbBadgeTransform;

        private StringBuilder sb = new StringBuilder(16);
        private Coroutine pulseRoutine;

        private void OnEnable()
        {
            InRunWallet.OnOrbsChanged += UpdateOrbsDisplay;
            GameEvents.OnFragmentsUpdated += UpdateOrbsDisplay;
            WaveManager.OnDataFragmentsChanged += UpdateOrbsDisplay;

            if (InRunWallet.Instance != null)
            {
                UpdateOrbsDisplay(InRunWallet.Instance.CurrentOrbs);
            }
            else if (WaveManager.Instance != null)
            {
                UpdateOrbsDisplay(WaveManager.Instance.DataFragments);
            }
        }

        private void OnDisable()
        {
            InRunWallet.OnOrbsChanged -= UpdateOrbsDisplay;
            GameEvents.OnFragmentsUpdated -= UpdateOrbsDisplay;
            WaveManager.OnDataFragmentsChanged -= UpdateOrbsDisplay;
        }

        private void UpdateOrbsDisplay(int currentOrbs)
        {
            if (orbsCountText == null) return;

            orbsCountText.SetText("⬡ {0}", currentOrbs);

            if (gameObject.activeInHierarchy)
            {
                if (pulseRoutine != null) StopCoroutine(pulseRoutine);
                pulseRoutine = StartCoroutine(PulseRoutine());
            }
        }

        private IEnumerator PulseRoutine()
        {
            if (orbBadgeTransform == null) yield break;

            float elapsed = 0f;
            float dur = 0.15f;
            Vector3 startScale = Vector3.one * 1.25f;

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                orbBadgeTransform.localScale = Vector3.Lerp(startScale, Vector3.one, elapsed / dur);
                yield return null;
            }
            orbBadgeTransform.localScale = Vector3.one;
        }
    }
}
