using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace CatKeeper
{
    /// <summary>
    /// SessionManager - Handles game state, scene reloads, and multi-map sector transitions.
    /// </summary>
    [DisallowMultipleComponent]
    public class SessionManager : MonoBehaviour
    {
        public static SessionManager Instance { get; private set; }

        [Header("Game Over Settings")]
        [SerializeField] private float restartDelay = 5f;
        [SerializeField] private GameObject gameOverUI;

        public static event System.Action<bool> OnGameEnded; // true = victory, false = defeat

        public bool IsGameOver { get; private set; }
        public bool IsVictory { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            if (gameOverUI != null) gameOverUI.SetActive(false);
            IsGameOver = false;
            IsVictory = false;
            Time.timeScale = 1f;
        }

        public void TriggerVictory()
        {
            if (IsGameOver || IsVictory) return;
            IsVictory = true;

            Debug.Log("<color=green>[SessionManager]</color> VICTORY! Sector secured successfully.");

            // Compile match stats
            if (MatchStatsTracker.Instance != null && SaveManager.Instance != null)
            {
                var result = MatchStatsTracker.Instance.GetCurrentResult(isVictory: true);
                SaveManager.Instance.SubmitMatchResults(result);
            }

            OnGameEnded?.Invoke(true);
        }

        public void TriggerGameOver()
        {
            if (IsGameOver || IsVictory) return;
            IsGameOver = true;

            Debug.Log("<color=red>[SessionManager]</color> Game Over! Reality collapsed.");

            // Compile match stats
            if (MatchStatsTracker.Instance != null && SaveManager.Instance != null)
            {
                var result = MatchStatsTracker.Instance.GetCurrentResult(isVictory: false);
                SaveManager.Instance.SubmitMatchResults(result);
            }

            if (gameOverUI != null)
            {
                gameOverUI.SetActive(true);
            }

            OnGameEnded?.Invoke(false);
        }

        private IEnumerator RestartRoutine()
        {
            yield return new WaitForSecondsRealtime(restartDelay);

            Debug.Log("<color=yellow>[SessionManager]</color> Reloading Scene now.");
            RestartCurrentMap();
        }

        /// <summary>
        /// Loads a designated sector/map safely, resetting timeScale and state.
        /// </summary>
        public void LoadMap(string sceneName)
        {
            Time.timeScale = 1f;
            IsGameOver = false;
            SceneManager.LoadScene(sceneName);
        }

        /// <summary>
        /// Restarts the active map.
        /// </summary>
        public void RestartCurrentMap()
        {
            Time.timeScale = 1f;
            IsGameOver = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// Atomically resets session state and closes end-game UI without scene reloading.
        /// </summary>
        public void ResetSession()
        {
            StopAllCoroutines();
            IsGameOver = false;
            IsVictory = false;
            Time.timeScale = 1f;
            if (gameOverUI != null) gameOverUI.SetActive(false);
            if (MatchEndUI.Instance != null) MatchEndUI.Instance.Hide();
            Debug.Log("[SessionManager] Session reset.");
        }
    }
}
