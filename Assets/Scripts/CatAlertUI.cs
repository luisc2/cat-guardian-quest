using UnityEngine;

namespace CatKeeper
{
    public class CatAlertUI : MonoBehaviour
    {
        [SerializeField] private GameObject alertIcon;
        private CatSystem _catSystem;

        private void Awake()
        {
            _catSystem = FindAnyObjectByType<CatSystem>();
            if (alertIcon != null) alertIcon.SetActive(false);
        }

        private void OnEnable()
        {
            if (_catSystem != null) _catSystem.OnAlert += ShowAlert;
        }

        private void OnDisable()
        {
            if (_catSystem != null) _catSystem.OnAlert -= ShowAlert;
        }

        private void ShowAlert()
        {
            if (alertIcon != null) alertIcon.SetActive(true);
            CancelInvoke(nameof(HideAlert));
            Invoke(nameof(HideAlert), 2f);
        }

        private void HideAlert()
        {
            if (alertIcon != null) alertIcon.SetActive(false);
        }
    }
}