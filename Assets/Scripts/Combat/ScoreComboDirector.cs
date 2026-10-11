// ═══════════════════════════════════════════════════════════════════════════
// ScoreComboDirector.cs — Zero-GC Real-Time Dynamic Combo & Rank SSS Engine
// ═══════════════════════════════════════════════════════════════════════════

using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace CatKeeper.Combat
{
    public enum ComboRank
    {
        None = 0,
        RankB = 1,      // 5 abates (1.2x)
        RankA = 2,      // 10 abates (1.5x)
        RankS = 3,      // 20 abates (2.0x)
        RankSS = 4,     // 35 abates (2.5x)
        RankSSS = 5     // 50+ abates (3.0x QUANTUM SURGE)
    }

    /// <summary>
    /// Director for chain kills, dynamic scoring multipliers, and cybernetic rank progression.
    /// Operates completely Zero-GC in runtime Update using pre-allocated StringBuilders and
    /// native math-driven punch scales.
    /// </summary>
    [DisallowMultipleComponent]
    public class ScoreComboDirector : MonoBehaviour
    {
        public static ScoreComboDirector Instance { get; private set; }

        private IObjectResolver _resolver;

        [Inject]
        public void Construct(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        [Header("Timing")]
        [Tooltip("Janela máxima em segundos entre abates antes de expirar.")]
        [SerializeField] private float comboWindowDuration = 2.5f;

        [Header("HUD References (Optional)")]
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private RectTransform comboContainer;
        [SerializeField] private Image comboTimerBar;

        // ── Static State ──────────────────────────────────────────────────────
        public static int       CurrentKills      { get; private set; }
        public static ComboRank CurrentRank       { get; private set; } = ComboRank.None;
        public static float     CurrentMultiplier { get; private set; } = 1.0f;
        public static float     RemainingTimeFrac { get; private set; }

        // ── Events ────────────────────────────────────────────────────────────
        public static event Action<int, ComboRank, float> OnComboChanged;
        public static event Action<ComboRank>             OnRankUp;
        public static event Action                       OnComboExpired;

        // ── Internal Runtime (Zero-GC) ────────────────────────────────────────
        private float _expiryTime;
        private float _punchScale = 1.0f;
        private bool  _isSSSActive;
        private readonly StringBuilder _sb = new StringBuilder(128);

        // Pre-allocated static titles
        private static readonly string TitleB    = "<color=#00E5FF><b>RANK B</b></color>  <size=80%>[1.2x]</size>";
        private static readonly string TitleA    = "<color=#00FF66><b>RANK A</b></color>  <size=80%>[1.5x]</size>";
        private static readonly string TitleS    = "<color=#FFD700><b>RANK S</b></color>  <size=80%>[2.0x]</size>";
        private static readonly string TitleSS   = "<color=#FF6600><b>RANK SS</b></color> <size=80%>[2.5x]</size>";
        private static readonly string TitleSSS  = "<color=#FF0055><b>RANK SSS: QUANTUM SURGE</b></color> <size=80%>[3.0x]</size>";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (Instance == null && FindFirstObjectByType<ScoreComboDirector>() == null)
            {
                GameObject go = new GameObject("ScoreComboDirector", typeof(ScoreComboDirector));
                if (Application.isPlaying) DontDestroyOnLoad(go);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);

            EnsureHUDSetup();
        }

        private void OnEnable()
        {
            EnemyHealth.OnEnemyDied += HandleEnemyDied;
            GameEvents.OnSessionReset += HandleSessionReset;
        }

        private void OnDisable()
        {
            EnemyHealth.OnEnemyDied -= HandleEnemyDied;
            GameEvents.OnSessionReset -= HandleSessionReset;
        }

        private void HandleSessionReset()
        {
            ResetCombo();
        }

        private void EnsureHUDSetup()
        {
            if (comboText == null)
            {
                var canvas = FindFirstObjectByType<Canvas>();
                if (canvas != null)
                {
                    Transform existing = canvas.transform.Find("ScoreComboHUD_TopRight");
                    if (existing != null)
                    {
                        comboContainer = existing.GetComponent<RectTransform>();
                        comboText = existing.GetComponentInChildren<TMP_Text>();
                    }
                    else
                    {
                        GameObject root = new GameObject("ScoreComboHUD_TopRight", typeof(RectTransform));
                        root.transform.SetParent(canvas.transform, false);
                        comboContainer = root.GetComponent<RectTransform>();
                        comboContainer.anchorMin = new Vector2(1f, 1f);
                        comboContainer.anchorMax = new Vector2(1f, 1f);
                        comboContainer.pivot = new Vector2(1f, 1f);
                        comboContainer.anchoredPosition = new Vector2(-28f, -32f);
                        comboContainer.sizeDelta = new Vector2(340f, 64f);

                        // Text Label
                        GameObject labelGO = new GameObject("ComboLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                        labelGO.transform.SetParent(root.transform, false);
                        var rt = labelGO.GetComponent<RectTransform>();
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.one;
                        rt.sizeDelta = Vector2.zero;

                        var tmp = labelGO.GetComponent<TextMeshProUGUI>();
                        tmp.fontSize = 22;
                        tmp.alignment = TextAlignmentOptions.TopRight;
                        tmp.textWrappingMode = TextWrappingModes.NoWrap;
                        tmp.raycastTarget = false;
                        comboText = tmp;

                        root.SetActive(false);
                    }
                }
            }
        }

        private void HandleEnemyDied(GameObject enemy)
        {
            float now = Time.time;
            if (now <= _expiryTime && CurrentKills > 0)
            {
                CurrentKills++;
            }
            else
            {
                CurrentKills = 1;
            }

            _expiryTime = now + comboWindowDuration;
            RemainingTimeFrac = 1.0f;

            // Resolve Rank & Multiplier
            ComboRank prevRank = CurrentRank;
            ResolveRankAndMultiplier();

            // Scale punch on rank up (1.25x -> 1.0x) or kill punch (1.10x)
            if (CurrentRank > prevRank)
            {
                _punchScale = 1.25f;
                OnRankUp?.Invoke(CurrentRank);
                CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
            }
            else
            {
                _punchScale = Mathf.Max(_punchScale, 1.10f);
            }

            // Audio music sheen filter when reaching Rank SSS
            CheckMusicSheenFilter();

            UpdateHUDVisuals();
            OnComboChanged?.Invoke(CurrentKills, CurrentRank, CurrentMultiplier);
        }

        private void ResolveRankAndMultiplier()
        {
            if (CurrentKills >= 50)
            {
                CurrentRank = ComboRank.RankSSS;
                CurrentMultiplier = 3.0f;
            }
            else if (CurrentKills >= 35)
            {
                CurrentRank = ComboRank.RankSS;
                CurrentMultiplier = 2.5f;
            }
            else if (CurrentKills >= 20)
            {
                CurrentRank = ComboRank.RankS;
                CurrentMultiplier = 2.0f;
            }
            else if (CurrentKills >= 10)
            {
                CurrentRank = ComboRank.RankA;
                CurrentMultiplier = 1.5f;
            }
            else if (CurrentKills >= 5)
            {
                CurrentRank = ComboRank.RankB;
                CurrentMultiplier = 1.2f;
            }
            else
            {
                CurrentRank = ComboRank.None;
                CurrentMultiplier = 1.0f;
            }
        }

        private void Update()
        {
            // Smooth punch scale decay without Coroutine allocations
            if (_punchScale > 1.001f)
            {
                _punchScale = Mathf.MoveTowards(_punchScale, 1.0f, Time.unscaledDeltaTime * 2.2f);
                if (comboContainer != null)
                {
                    comboContainer.localScale = new Vector3(_punchScale, _punchScale, 1f);
                }
            }

            if (CurrentKills <= 0) return;

            float remaining = _expiryTime - Time.time;
            if (remaining <= 0f)
            {
                ExpireCombo();
            }
            else
            {
                RemainingTimeFrac = Mathf.Clamp01(remaining / comboWindowDuration);
                if (comboTimerBar != null)
                {
                    comboTimerBar.fillAmount = RemainingTimeFrac;
                }
            }
        }

        private void ExpireCombo()
        {
            ResetCombo();
            OnComboExpired?.Invoke();
        }

        private void ResetCombo()
        {
            CurrentKills = 0;
            CurrentRank = ComboRank.None;
            CurrentMultiplier = 1.0f;
            RemainingTimeFrac = 0f;
            _punchScale = 1.0f;

            if (_isSSSActive)
            {
                _isSSSActive = false;
                RevertMusicSheenFilter();
            }

            if (comboContainer != null)
            {
                comboContainer.localScale = Vector3.one;
                comboContainer.gameObject.SetActive(false);
            }
        }

        private void UpdateHUDVisuals()
        {
            if (comboText == null) return;

            if (comboContainer != null && !comboContainer.gameObject.activeSelf)
            {
                comboContainer.gameObject.SetActive(true);
            }

            _sb.Clear();
            _sb.Append("<size=130%><b>");
            _sb.Append(CurrentKills);
            _sb.Append("</b></size> <size=85%>HITS</size>\n");

            switch (CurrentRank)
            {
                case ComboRank.RankB:   _sb.Append(TitleB);   break;
                case ComboRank.RankA:   _sb.Append(TitleA);   break;
                case ComboRank.RankS:   _sb.Append(TitleS);   break;
                case ComboRank.RankSS:  _sb.Append(TitleSS);  break;
                case ComboRank.RankSSS: _sb.Append(TitleSSS); break;
                default:
                    _sb.Append("<color=#99AABB><size=75%>MULTIPLIER 1.0x</size></color>");
                    break;
            }

            comboText.SetText(_sb);
        }

        private void CheckMusicSheenFilter()
        {
            if (CurrentRank == ComboRank.RankSSS && !_isSSSActive)
            {
                _isSSSActive = true;
                if (DynamicMusicManager.Instance != null)
                {
                    DynamicMusicManager.Instance.SetQuantumSurgeSheen(true);
                }
                AudioManager.Instance?.PlayUI(null, 1.25f, 1.15f, 1.25f);
            }
        }

        private void RevertMusicSheenFilter()
        {
            if (DynamicMusicManager.Instance != null)
            {
                DynamicMusicManager.Instance.SetQuantumSurgeSheen(false);
            }
        }
    }
}
