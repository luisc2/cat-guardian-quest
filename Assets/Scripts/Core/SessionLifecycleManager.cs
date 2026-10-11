using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper.Core
{
    /// <summary>
    /// SessionLifecycleManager — Mobile OS Resilience & Interruption Handler.
    /// Safely handles OnApplicationPause and OnApplicationFocus (incoming phone calls, app switching, screen locking).
    /// Auto-pauses gameplay, flushes records to persistent storage, and displays a safe Resume Countdown (3..2..1..GO)
    /// in unscaled time so the player never takes unfair damage when returning.
    /// </summary>
    [DisallowMultipleComponent]
    public class SessionLifecycleManager : MonoBehaviour
    {
        public static SessionLifecycleManager Instance { get; private set; }

        /// <summary>Dispatched whenever an OS interruption (phone call, lock, background, focus loss) occurs.</summary>
        public static event System.Action OnSessionInterrupted;

        [Header("Resume Overlay UI")]
        [Tooltip("Root GameObject of the Resume Overlay.")]
        [SerializeField] private GameObject resumeOverlay;

        [Tooltip("Button pressed by the user to start resume countdown.")]
        [SerializeField] private Button resumeButton;

        [Tooltip("TextMeshPro text displaying the countdown (3.. 2.. 1.. GO!).")]
        [SerializeField] private TextMeshProUGUI countdownText;

        [Header("Countdown Configuration")]
        [Tooltip("Countdown duration in real-time seconds.")]
        [SerializeField] private int countdownSeconds = 3;

        private bool _isPaused;
        private bool _isCountingDown;
        private float _previousTimeScale = 1f;

        public bool IsPaused => _isPaused;
        public bool IsCountingDown => _isCountingDown;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            _isPaused = false;
            EnsureResumeOverlayUI();
        }

        private void Start()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(OnResumeButtonClicked);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
            }
        }

        // ── Mobile OS Interruption Callbacks ──────────────────────────────────
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                TriggerAutoPause("OnApplicationPause (Background / Call / Lock)");
            }
        }

                private void OnApplicationFocus(bool hasFocus)
        {
#if !UNITY_EDITOR
            if (!hasFocus)
            {
                TriggerAutoPause("OnApplicationFocus Lost (Notification / Modal)");
            }
            else
            {
                // When regaining focus, keep game paused and show resume overlay
                if (_isPaused && !_isCountingDown)
                {
                    ShowResumeOverlayPrompt();
                }
            }
#endif
        }

        /// <summary>
        /// Safely halts gameplay, silences audio, and persists records.
        /// </summary>
        public void TriggerAutoPause(string reason)
        {
            // Do not pause if already game over or already paused
            if (_isPaused) return;

            if (Time.timeScale > 0.001f)
            {
                _previousTimeScale = Time.timeScale;
            }

            Time.timeScale = 0f;
            AudioListener.pause = true;
            _isPaused = true;

            // Force preventive record saving
            if (RecordManager.Instance != null)
            {
                RecordManager.Instance.SaveCurrentState();
            }

            OnSessionInterrupted?.Invoke();
            GameEvents.RaiseGamePaused(true);
            ShowResumeOverlayPrompt();

            Debug.Log($"<color=yellow>[SessionLifecycleManager]</color> Auto-Pause triggered: {reason}");
        }

        private void ShowResumeOverlayPrompt()
        {
            if (resumeOverlay != null)
            {
                resumeOverlay.SetActive(true);
            }

            if (resumeButton != null)
            {
                resumeButton.interactable = true;
            }

            if (countdownText != null)
            {
                countdownText.text = "JOGO PAUSADO\n<size=50%>TOQUE PARA RETOMAR</size>";
            }
        }

        /// <summary>
        /// Public handler for Resume button click.
        /// </summary>
        public void OnResumeButtonClicked()
        {
            if (_isCountingDown) return;
            StartCoroutine(ResumeCountdownRoutine());
        }

        private IEnumerator ResumeCountdownRoutine()
        {
            _isCountingDown = true;
            if (resumeButton != null) resumeButton.interactable = false;

            int remaining = countdownSeconds;

            while (remaining > 0)
            {
                if (countdownText != null)
                {
                    countdownText.text = $"<size=140%>{remaining}</size>";
                }

                GameEvents.RaiseResumeCountdownTicked(remaining);
                MobileHaptics.TriggerLightImpact();

                // Wait 1 second unscaled real-time
                yield return new WaitForSecondsRealtime(1.0f);
                remaining--;
            }

            // Final GO! frame
            if (countdownText != null)
            {
                countdownText.text = "<size=150%><color=#00FFAA>GO!</color></size>";
            }

            GameEvents.RaiseResumeCountdownTicked(0);
            MobileHaptics.TriggerMediumImpact();

            yield return new WaitForSecondsRealtime(0.35f);

            // Restore engine state
            Time.timeScale = _previousTimeScale > 0.01f ? _previousTimeScale : 1f;
            AudioListener.pause = false;
            _isPaused = false;
            _isCountingDown = false;

            if (resumeOverlay != null)
            {
                resumeOverlay.SetActive(false);
            }

            GameEvents.RaiseGamePaused(false);
            Debug.Log("<color=green>[SessionLifecycleManager]</color> Session resumed successfully!");
        }

        // ── Procedural Overlay UI Fallback ────────────────────────────────────
        private void EnsureResumeOverlayUI()
        {
            if (resumeOverlay != null) return;

            Canvas canvas = GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("ResumeCountdownOverlay");
            if (existing != null)
            {
                resumeOverlay = existing.gameObject;
                countdownText = existing.GetComponentInChildren<TextMeshProUGUI>();
                resumeButton = existing.GetComponentInChildren<Button>();
                resumeOverlay.SetActive(false);
                return;
            }

            // Create procedural cyberpunk overlay
            GameObject overlayObj = new GameObject("ResumeCountdownOverlay", typeof(RectTransform));
            overlayObj.transform.SetParent(canvas.transform, false);
            var rt = overlayObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            var bgImg = overlayObj.AddComponent<Image>();
            bgImg.color = new Color(0.02f, 0.04f, 0.08f, 0.88f);

            // Button
            GameObject btnObj = new GameObject("ResumeButton", typeof(RectTransform));
            btnObj.transform.SetParent(overlayObj.transform, false);
            var btnRt = btnObj.GetComponent<RectTransform>();
            btnRt.sizeDelta = new Vector2(280f, 75f);
            btnRt.anchoredPosition = new Vector2(0f, -60f);

            var btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.08f, 0.72f, 0.85f, 0.95f);
            resumeButton = btnObj.AddComponent<Button>();

            // Button label
            GameObject btnLabelObj = new GameObject("Label", typeof(RectTransform));
            btnLabelObj.transform.SetParent(btnObj.transform, false);
            var btnLabelRt = btnLabelObj.GetComponent<RectTransform>();
            btnLabelRt.anchorMin = Vector2.zero;
            btnLabelRt.anchorMax = Vector2.one;
            btnLabelRt.sizeDelta = Vector2.zero;
            var btnLabelText = btnLabelObj.AddComponent<TextMeshProUGUI>();
            btnLabelText.text = "RETOMAR";
            btnLabelText.fontSize = 26;
            btnLabelText.fontStyle = FontStyles.Bold;
            btnLabelText.alignment = TextAlignmentOptions.Center;
            btnLabelText.color = Color.black;

            // Countdown / Title label
            GameObject titleObj = new GameObject("CountdownText", typeof(RectTransform));
            titleObj.transform.SetParent(overlayObj.transform, false);
            var titleRt = titleObj.GetComponent<RectTransform>();
            titleRt.sizeDelta = new Vector2(500f, 160f);
            titleRt.anchoredPosition = new Vector2(0f, 60f);
            countdownText = titleObj.AddComponent<TextMeshProUGUI>();
            countdownText.text = "JOGO PAUSADO\n<size=50%>TOQUE PARA RETOMAR</size>";
            countdownText.fontSize = 36;
            countdownText.fontStyle = FontStyles.Bold;
            countdownText.alignment = TextAlignmentOptions.Center;
            countdownText.color = new Color(0.4f, 0.95f, 1f, 1f);

            resumeOverlay = overlayObj;
            resumeOverlay.SetActive(false);
        }
    }
}
