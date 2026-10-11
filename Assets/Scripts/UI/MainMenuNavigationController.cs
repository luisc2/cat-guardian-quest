using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace CatKeeper
{
    public class MainMenuNavigationController : MonoBehaviour
    {
        [Header("Canvas Groups")]
        [SerializeField] private CanvasGroup mainMenuGroup;
        [SerializeField] private CanvasGroup hangarGroup;

        [Header("Buttons")]
        [SerializeField] private Button openHangarButton;
        [SerializeField] private Button backToMenuButton;

        [Header("Transition Settings")]
        [SerializeField] private float fadeDuration = 0.25f;

        private Coroutine transitionRoutine;

        private void Awake()
        {
            if (mainMenuGroup == null)
            {
                GameObject mm = GameObject.Find("MainMenu_Canvas");
                if (mm != null) mainMenuGroup = mm.GetComponent<CanvasGroup>() ?? mm.AddComponent<CanvasGroup>();
            }

            if (hangarGroup == null)
            {
                GameObject hg = GameObject.Find("Hangar_Canvas");
                if (hg != null) hangarGroup = hg.GetComponent<CanvasGroup>() ?? hg.AddComponent<CanvasGroup>();
            }
        }

        private void OnEnable()
        {
            if (openHangarButton != null)
                openHangarButton.onClick.AddListener(OpenHangar);
            if (backToMenuButton != null)
                backToMenuButton.onClick.AddListener(BackToMainMenu);
        }

        private void OnDisable()
        {
            if (openHangarButton != null)
                openHangarButton.onClick.RemoveListener(OpenHangar);
            if (backToMenuButton != null)
                backToMenuButton.onClick.RemoveListener(BackToMainMenu);
        }

        private void Start()
        {
            SetCanvasGroupState(mainMenuGroup, true);
            SetCanvasGroupState(hangarGroup, false);
        }

        public void OpenHangar()
        {
            SwitchPanels(mainMenuGroup, hangarGroup);
        }

        public void BackToMainMenu()
        {
            SwitchPanels(hangarGroup, mainMenuGroup);
        }

        private void SwitchPanels(CanvasGroup from, CanvasGroup to)
        {
            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(CrossFadeRoutine(from, to));
        }

        private IEnumerator CrossFadeRoutine(CanvasGroup from, CanvasGroup to)
        {
            float elapsed = 0f;
            if (to != null)
            {
                to.gameObject.SetActive(true);
                to.blocksRaycasts = false;
            }
            if (from != null)
                from.blocksRaycasts = false;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);
                if (from != null) from.alpha = 1f - t;
                if (to != null)   to.alpha = t;
                yield return null;
            }

            SetCanvasGroupState(from, false);
            SetCanvasGroupState(to, true);
        }

        private void SetCanvasGroupState(CanvasGroup cg, bool visible)
        {
            if (cg == null) return;
            cg.alpha = visible ? 1f : 0f;
            cg.interactable = visible;
            cg.blocksRaycasts = visible;
            cg.gameObject.SetActive(visible);
        }
    }
}
