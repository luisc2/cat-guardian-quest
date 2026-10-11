// ═══════════════════════════════════════════════════════════════════════════
// UIManager.cs
// Attach : Dedicated "UIManager" GameObject in the scene.
//          Wire each UI element reference in the Inspector.
//          Requires TextMeshPro package (com.unity.textmeshpro).
// ═══════════════════════════════════════════════════════════════════════════

using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VContainer;

namespace CatKeeper
{
    [DisallowMultipleComponent]
    public class UIManager : MonoBehaviour
    {
        // ── Inspector — HUD Elements ──────────────────────────────────────────
        [Header("Stability")]
        [SerializeField] private Slider     stabilitySlider;
        [SerializeField] private TMP_Text   stabilityLabel;

        [Header("Fury")]
        [SerializeField] private Slider     furySlider;
        [SerializeField] private GameObject furyActiveOverlay;   // full-screen tint

        [Header("Wave")]
        [SerializeField] private TMP_Text   waveLabel;
        [SerializeField] private TMP_Text   enemiesLabel;
        [SerializeField] private TMP_Text   countdownLabel;

        [Header("Weapon & Ammo")]
        [SerializeField] private TMP_Text   weaponNameLabel;
        [SerializeField] private TMP_Text   ammoLabel;
        [SerializeField] private GameObject reloadIndicator;

        [Header("Active Reload UI")]
        [SerializeField] private Slider     activeReloadSlider;
        [SerializeField] private Image      activeReloadSweetSpot;
        [SerializeField] private TMP_Text   activeReloadFeedbackLabel;

        [Header("Combo Streak UI")]
        [SerializeField] private TMP_Text   comboLabel;

        [Header("Currency")]
        [SerializeField] private TMP_Text   fragmentsLabel;

        [Header("Damage Numbers")]
        [SerializeField] private TMP_Text       damageNumberPrefab; // small floating TMP text
        [SerializeField] private RectTransform  worldCanvas;        // Screen Space — Camera canvas
        [SerializeField] private Camera         uiCamera;           // canvas camera reference
        [SerializeField] private int            damageNumberPoolSize = 20;

        // ── Private ───────────────────────────────────────────────────────────
        private PlayerCombat _combat;
        private CatSystem    _catSystem;

        // Damage number pool
        private readonly Stack<TMP_Text> _dmgPool = new Stack<TMP_Text>(20);
        private readonly StringBuilder _stabilitySb = new StringBuilder(64);
        private readonly StringBuilder _damageSb = new StringBuilder(16);
        private readonly StringBuilder _weaponSb = new StringBuilder(32);
        private readonly StringBuilder _comboSb = new StringBuilder(128);
        private Coroutine _activeReloadFeedbackRoutine;
        private Coroutine _comboAnimationRoutine;

        // ── Dependency Injection ──────────────────────────────────────────────
        private CatKeeper.Core.IMapAnchors _mapAnchors;

        [Inject]
        public void Construct(CatKeeper.Core.IMapAnchors mapAnchors)
        {
            _mapAnchors = mapAnchors;
        }

        private void Awake()
        {
            if (_mapAnchors != null)
            {
                _combat = _mapAnchors.ActivePlayer?.GetComponent<PlayerCombat>();
                _catSystem = FindFirstObjectByType<CatSystem>();
            }
            if (_combat == null) _combat = FindFirstObjectByType<PlayerCombat>();
            if (_catSystem == null) _catSystem = FindFirstObjectByType<CatSystem>();

            EnsureDamageNumberSetup();
            EnsureWeaponHUDSetup();
            EnsureActiveReloadHUDSetup();
            EnsureComboHUDSetup();
            EnsurePauseMenuSetup();
            EnsureSafeAreaSetup();
            PrewarmDamagePool();
            SetReloadIndicator(false);
            if (furyActiveOverlay != null) furyActiveOverlay.SetActive(false);
            if (countdownLabel    != null) countdownLabel.gameObject.SetActive(false);
        }

        private void EnsureDamageNumberSetup()
        {
            if (worldCanvas == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
                if (canvas != null)
                {
                    Transform existingLayer = canvas.transform.Find("DamageNumbersLayer");
                    if (existingLayer != null)
                    {
                        worldCanvas = existingLayer.GetComponent<RectTransform>();
                    }
                    else
                    {
                        var layerGO = new GameObject("DamageNumbersLayer", typeof(RectTransform));
                        layerGO.transform.SetParent(canvas.transform, false);
                        var rt = layerGO.GetComponent<RectTransform>();
                        rt.anchorMin = Vector2.zero;
                        rt.anchorMax = Vector2.one;
                        rt.sizeDelta = Vector2.zero;
                        rt.anchoredPosition = Vector2.zero;
                        worldCanvas = rt;
                    }
                }
            }

            if (damageNumberPrefab == null && worldCanvas != null)
            {
                var templateGO = new GameObject("DamageNumberTemplate", typeof(RectTransform), typeof(TextMeshProUGUI));
                templateGO.transform.SetParent(worldCanvas, false);
                var tmp = templateGO.GetComponent<TextMeshProUGUI>();
                tmp.fontSize = 24;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
#if UNITY_6000_0_OR_NEWER
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
#else
                tmp.enableWordWrapping = false;
#endif
                tmp.outlineWidth = 0.25f;
                tmp.outlineColor = new Color32(0, 0, 0, 220);
                templateGO.SetActive(false);
                damageNumberPrefab = tmp;
            }
        }

        private void EnsureWeaponHUDSetup()
        {
            if (weaponNameLabel == null && ammoLabel != null)
            {
                Transform parent = ammoLabel.transform.parent;
                Transform existing = parent.Find("WeaponNameLabel");
                if (existing != null)
                {
                    weaponNameLabel = existing.GetComponent<TMP_Text>();
                }
                else
                {
                    GameObject go = new GameObject("WeaponNameLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                    go.transform.SetParent(parent, false);
                    var rt = go.GetComponent<RectTransform>();
                    var ammoRt = ammoLabel.rectTransform;
                    rt.anchorMin = ammoRt.anchorMin;
                    rt.anchorMax = ammoRt.anchorMax;
                    rt.pivot = ammoRt.pivot;
                    rt.anchoredPosition = ammoRt.anchoredPosition + new Vector2(0f, 26f);
                    rt.sizeDelta = new Vector2(ammoRt.sizeDelta.x + 60f, 26f);

                    var tmp = go.GetComponent<TextMeshProUGUI>();
                    tmp.fontSize = Mathf.Max(16, ammoLabel.fontSize * 0.72f);
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.color = new Color(0.25f, 0.92f, 1f, 1f);
                    tmp.alignment = ammoLabel.alignment;
                    tmp.raycastTarget = false;
                    weaponNameLabel = tmp;
                }
            }

            if (_combat != null && _combat.ActiveWeapon != null)
            {
                UpdateWeaponDisplay(_combat.ActiveWeapon);
            }
        }

        private void EnsureActiveReloadHUDSetup()
        {
            if (activeReloadSlider == null && worldCanvas != null)
            {
                Transform existing = worldCanvas.Find("ActiveReloadHUD");
                if (existing != null)
                {
                    activeReloadSlider = existing.GetComponent<Slider>();
                    var ss = existing.Find("SweetSpot");
                    if (ss != null) activeReloadSweetSpot = ss.GetComponent<Image>();
                    var lbl = existing.Find("FeedbackLabel");
                    if (lbl != null) activeReloadFeedbackLabel = lbl.GetComponent<TMP_Text>();
                }
                else
                {
                    GameObject root = new GameObject("ActiveReloadHUD", typeof(RectTransform));
                    root.transform.SetParent(worldCanvas, false);
                    var rt = root.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0.28f);
                    rt.anchorMax = new Vector2(0.5f, 0.28f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(240f, 18f);
                    rt.anchoredPosition = Vector2.zero;

                    GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
                    bg.transform.SetParent(root.transform, false);
                    var bgRt = bg.GetComponent<RectTransform>();
                    bgRt.anchorMin = Vector2.zero;
                    bgRt.anchorMax = Vector2.one;
                    bgRt.sizeDelta = Vector2.zero;
                    bg.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.85f);

                    GameObject sweetSpot = new GameObject("SweetSpot", typeof(RectTransform), typeof(Image));
                    sweetSpot.transform.SetParent(root.transform, false);
                    var ssRt = sweetSpot.GetComponent<RectTransform>();
                    ssRt.anchorMin = new Vector2(0.38f, 0f);
                    ssRt.anchorMax = new Vector2(0.65f, 1f);
                    ssRt.sizeDelta = Vector2.zero;
                    var ssImg = sweetSpot.GetComponent<Image>();
                    ssImg.color = new Color(0.2f, 1f, 0.65f, 0.65f);
                    activeReloadSweetSpot = ssImg;

                    var slider = root.AddComponent<Slider>();
                    slider.minValue = 0f;
                    slider.maxValue = 1f;

                    GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                    fill.transform.SetParent(root.transform, false);
                    var fillRt = fill.GetComponent<RectTransform>();
                    fillRt.anchorMin = Vector2.zero;
                    fillRt.anchorMax = new Vector2(0f, 1f);
                    fillRt.pivot = new Vector2(0f, 0.5f);
                    fillRt.sizeDelta = Vector2.zero;
                    var fillImg = fill.GetComponent<Image>();
                    fillImg.color = new Color(1f, 1f, 1f, 0.95f);
                    slider.fillRect = fillRt;

                    GameObject labelGO = new GameObject("FeedbackLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                    labelGO.transform.SetParent(root.transform, false);
                    var lRt = labelGO.GetComponent<RectTransform>();
                    lRt.anchorMin = new Vector2(0.5f, 1f);
                    lRt.anchorMax = new Vector2(0.5f, 1f);
                    lRt.pivot = new Vector2(0.5f, 0f);
                    lRt.anchoredPosition = new Vector2(0f, 4f);
                    lRt.sizeDelta = new Vector2(260f, 26f);
                    var tmp = labelGO.GetComponent<TextMeshProUGUI>();
                    tmp.fontSize = 17;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.text = "TAP RELOAD!";
                    tmp.color = Color.white;
                    tmp.outlineWidth = 0.2f;
                    tmp.outlineColor = Color.black;
                    activeReloadFeedbackLabel = tmp;

                    root.SetActive(false);
                    activeReloadSlider = slider;
                }
            }
        }

        private void EnsureComboHUDSetup()
        {
            if (comboLabel == null && worldCanvas != null)
            {
                Transform existing = worldCanvas.Find("ComboHUD");
                if (existing != null)
                {
                    comboLabel = existing.GetComponent<TMP_Text>();
                }
                else
                {
                    GameObject go = new GameObject("ComboHUD", typeof(RectTransform), typeof(TextMeshProUGUI));
                    go.transform.SetParent(worldCanvas, false);
                    var rt = go.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0.76f);
                    rt.anchorMax = new Vector2(0.5f, 0.76f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                    rt.sizeDelta = new Vector2(500f, 70f);

                    var tmp = go.GetComponent<TextMeshProUGUI>();
                    tmp.fontSize = 28;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = new Color(1f, 0.85f, 0.2f, 1f);
                    tmp.outlineWidth = 0.28f;
                    tmp.outlineColor = new Color32(0, 0, 0, 240);
                    tmp.raycastTarget = false;
                    go.SetActive(false);
                    comboLabel = tmp;
                }
            }
        }

        private void EnsurePauseMenuSetup()
        {
            if (GetComponent<CatKeeper.UI.PauseMenuUI>() == null && FindFirstObjectByType<CatKeeper.UI.PauseMenuUI>() == null)
            {
                gameObject.AddComponent<CatKeeper.UI.PauseMenuUI>();
            }
        }

        private void EnsureSafeAreaSetup()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            Transform hudPanel = canvas.transform.Find("HUDPanel");
            if (hudPanel != null && hudPanel.GetComponent<CatKeeper.UI.SafeAreaFitter>() == null)
            {
                hudPanel.gameObject.AddComponent<CatKeeper.UI.SafeAreaFitter>();
            }

            Transform safeAreaContainer = canvas.transform.Find("SafeAreaContainer");
            if (safeAreaContainer != null && safeAreaContainer.GetComponent<CatKeeper.UI.SafeAreaFitter>() == null)
            {
                safeAreaContainer.gameObject.AddComponent<CatKeeper.UI.SafeAreaFitter>();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnStabilityChanged        += UpdateStability;
            GameEvents.OnFuryChanged             += UpdateFury;
            GameEvents.OnFuryStateToggled        += UpdateFuryMode;
            GameEvents.OnAmmoChanged             += UpdateAmmo;
            GameEvents.OnActiveWeaponChanged     += UpdateWeaponDisplayByName;
            GameEvents.OnReloadStateChanged      += SetReloadIndicator;
            GameEvents.OnWaveAdvanced            += UpdateWave;
            GameEvents.OnEnemiesRemainingChanged += UpdateEnemies;
            GameEvents.OnCountdownTicked         += UpdateCountdown;
            GameEvents.OnInterWaveStarted        += ShowCountdown;
            GameEvents.OnFragmentsUpdated        += UpdateFragments;
            GameEvents.OnSessionReset            += HandleSessionReset;

            // Damage Numbers
            EnemyHealth.OnDamageDealt            += HandleDamageDealt;

            // Weapons & Active Reload
            WeaponArsenalManager.OnWeaponSwapped += HandleWeaponSwapped;
            WeaponBase.OnReloadProgressUpdated   += HandleReloadProgressUpdated;
            WeaponBase.OnActiveReloadResolved   += HandleActiveReloadResolved;

            // Combo Tracker & Score Director
            ComboTracker.OnComboUpdated          += HandleComboUpdated;
            ComboTracker.OnComboBroken           += HandleComboBroken;
            ComboTracker.OnComboMilestone        += HandleComboMilestone;
            CatKeeper.Combat.ScoreComboDirector.OnRankUp += HandleScoreRankUp;

            // Containment Links
            GameEvents.OnContainmentLinksChanged += HandleContainmentLinksChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnStabilityChanged        -= UpdateStability;
            GameEvents.OnFuryChanged             -= UpdateFury;
            GameEvents.OnFuryStateToggled        -= UpdateFuryMode;
            GameEvents.OnAmmoChanged             -= UpdateAmmo;
            GameEvents.OnActiveWeaponChanged     -= UpdateWeaponDisplayByName;
            GameEvents.OnReloadStateChanged      -= SetReloadIndicator;
            GameEvents.OnWaveAdvanced            -= UpdateWave;
            GameEvents.OnEnemiesRemainingChanged -= UpdateEnemies;
            GameEvents.OnCountdownTicked         -= UpdateCountdown;
            GameEvents.OnInterWaveStarted        -= ShowCountdown;
            GameEvents.OnFragmentsUpdated        -= UpdateFragments;
            GameEvents.OnSessionReset            -= HandleSessionReset;

            EnemyHealth.OnDamageDealt            -= HandleDamageDealt;

            WeaponArsenalManager.OnWeaponSwapped -= HandleWeaponSwapped;
            WeaponBase.OnReloadProgressUpdated   -= HandleReloadProgressUpdated;
            WeaponBase.OnActiveReloadResolved   -= HandleActiveReloadResolved;

            ComboTracker.OnComboUpdated          -= HandleComboUpdated;
            ComboTracker.OnComboBroken           -= HandleComboBroken;
            ComboTracker.OnComboMilestone        -= HandleComboMilestone;
            CatKeeper.Combat.ScoreComboDirector.OnRankUp -= HandleScoreRankUp;

            GameEvents.OnContainmentLinksChanged -= HandleContainmentLinksChanged;
        }

        private void HandleWeaponSwapped(WeaponBase weapon, int slotIndex)
        {
            UpdateWeaponDisplay(weapon);
        }

        private void UpdateWeaponDisplay(WeaponBase weapon)
        {
            if (weaponNameLabel != null)
            {
                if (weapon != null)
                {
                    _weaponSb.Clear();
                    _weaponSb.Append("[Q] ");
                    _weaponSb.Append(weapon.weaponName);
                    weaponNameLabel.SetText(_weaponSb);
                }
                else
                {
                    weaponNameLabel.SetText(string.Empty);
                }
            }
        }

        private void UpdateWeaponDisplayByName(string weaponName)
        {
            if (weaponNameLabel != null)
            {
                if (!string.IsNullOrEmpty(weaponName))
                {
                    _weaponSb.Clear();
                    _weaponSb.Append("[Q] ");
                    _weaponSb.Append(weaponName);
                    weaponNameLabel.SetText(_weaponSb);
                }
                else
                {
                    weaponNameLabel.SetText(string.Empty);
                }
            }
        }

        private void HandleSessionReset()
        {
            SetReloadIndicator(false);
            if (activeReloadSlider != null) activeReloadSlider.gameObject.SetActive(false);
            if (comboLabel != null) comboLabel.gameObject.SetActive(false);
            if (furyActiveOverlay != null) furyActiveOverlay.SetActive(false);
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
            UpdateWave(1);
            UpdateEnemies(0);
            UpdateFragments(0);
        }

        // ── Active Reload HUD ─────────────────────────────────────────────────
        private void HandleReloadProgressUpdated(float progress, float windowStart, float windowEnd)
        {
            if (activeReloadSlider != null)
            {
                if (!activeReloadSlider.gameObject.activeSelf)
                {
                    activeReloadSlider.gameObject.SetActive(true);
                    if (activeReloadFeedbackLabel != null)
                    {
                        activeReloadFeedbackLabel.text = "TAP RELOAD!";
                        activeReloadFeedbackLabel.color = Color.white;
                    }
                }

                activeReloadSlider.value = progress;

                if (activeReloadSweetSpot != null)
                {
                    var ssRt = activeReloadSweetSpot.rectTransform;
                    ssRt.anchorMin = new Vector2(windowStart, 0f);
                    ssRt.anchorMax = new Vector2(windowEnd, 1f);
                }
            }
        }

        private void HandleActiveReloadResolved(bool isSuccess)
        {
            if (_activeReloadFeedbackRoutine != null) StopCoroutine(_activeReloadFeedbackRoutine);
            _activeReloadFeedbackRoutine = StartCoroutine(ActiveReloadFeedbackRoutine(isSuccess));
        }

        private IEnumerator ActiveReloadFeedbackRoutine(bool isSuccess)
        {
            if (activeReloadFeedbackLabel != null)
            {
                activeReloadFeedbackLabel.text = isSuccess ? "PERFECT! +25% DMG" : "JAMMED!";
                activeReloadFeedbackLabel.color = isSuccess ? new Color(0.2f, 1f, 0.65f, 1f) : new Color(1f, 0.25f, 0.2f, 1f);
            }

            yield return new WaitForSeconds(0.6f);

            if (activeReloadSlider != null)
            {
                activeReloadSlider.gameObject.SetActive(false);
            }
            _activeReloadFeedbackRoutine = null;
        }

        // ── Combo Streak HUD ──────────────────────────────────────────────────
        private void HandleComboUpdated(int count, string title, float timerFrac)
        {
            if (count <= 1) return;

            if (comboLabel != null)
            {
                comboLabel.gameObject.SetActive(true);
                _comboSb.Clear();
                _comboSb.Append("<size=120%>x");
                _comboSb.Append(count);
                _comboSb.Append("</size>  ");
                _comboSb.Append(title);
                comboLabel.SetText(_comboSb);
                if (_comboAnimationRoutine != null) StopCoroutine(_comboAnimationRoutine);
                _comboAnimationRoutine = StartCoroutine(PunchScaleRoutine(comboLabel.transform, 1.25f, 0.15f));
            }
        }

        private void HandleComboMilestone(int count, int bonusFragments)
        {
            if (comboLabel != null)
            {
                comboLabel.gameObject.SetActive(true);
                _comboSb.Clear();
                _comboSb.Append("<size=130%>★ x");
                _comboSb.Append(count);
                _comboSb.Append(' ');
                _comboSb.Append(ComboTracker.GetComboTitle(count));
                _comboSb.Append(" ★</size>\n<color=#00FF99><size=75%>+");
                _comboSb.Append(bonusFragments);
                _comboSb.Append(" FRAGMENTOS & FÚRIA QUÂNTICA!</size></color>");
                comboLabel.SetText(_comboSb);
                if (_comboAnimationRoutine != null) StopCoroutine(_comboAnimationRoutine);
                _comboAnimationRoutine = StartCoroutine(PunchScaleRoutine(comboLabel.transform, 1.35f, 0.25f));
            }
        }

        private void HandleScoreRankUp(CatKeeper.Combat.ComboRank rank)
        {
            if (comboLabel != null && comboLabel.gameObject.activeSelf)
            {
                if (_comboAnimationRoutine != null) StopCoroutine(_comboAnimationRoutine);
                _comboAnimationRoutine = StartCoroutine(PunchScaleRoutine(comboLabel.transform, 1.30f, 0.20f));
            }
        }

        private void HandleComboBroken(int finalCount)
        {
            if (comboLabel != null && comboLabel.gameObject.activeSelf)
            {
                StartCoroutine(FadeOutComboRoutine());
            }
        }

        private IEnumerator FadeOutComboRoutine()
        {
            if (comboLabel == null) yield break;
            float elapsed = 0f;
            float dur = 0.35f;
            Vector3 baseScale = comboLabel.transform.localScale;

            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / dur;
                comboLabel.transform.localScale = Vector3.Lerp(baseScale, Vector3.zero, t);
                yield return null;
            }

            comboLabel.transform.localScale = Vector3.one;
            comboLabel.gameObject.SetActive(false);
        }

        private IEnumerator PunchScaleRoutine(Transform target, float punchScale, float duration)
        {
            if (target == null) yield break;
            target.localScale = Vector3.one * punchScale;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                target.localScale = Vector3.Lerp(Vector3.one * punchScale, Vector3.one, elapsed / duration);
                yield return null;
            }

            target.localScale = Vector3.one;
            _comboAnimationRoutine = null;
        }

        // ── HUD Update Methods ────────────────────────────────────────────────
        private int _cachedLinks = 3;
        private int _cachedMaxLinks = 3;

        private void HandleContainmentLinksChanged(int current, int max)
        {
            _cachedLinks = current;
            _cachedMaxLinks = max;
            if (_catSystem != null)
            {
                UpdateStability(_catSystem.CurrentStability, _catSystem.MaxStability);
            }
        }

        private void UpdateStability(float current, float max)
        {
            float fraction = max > 0.001f ? current / max : 0f;
            if (stabilitySlider != null) stabilitySlider.value = fraction;
            if (stabilityLabel  != null)
            {
                _stabilitySb.Clear();
                _stabilitySb.Append(Mathf.CeilToInt(current));
                _stabilitySb.Append(" / ");
                _stabilitySb.Append(Mathf.CeilToInt(max));
                _stabilitySb.Append("  ");
                for (int i = 0; i < _cachedMaxLinks; i++)
                {
                    _stabilitySb.Append(i < _cachedLinks ? "[+]" : "[-]");
                }
                stabilityLabel.SetText(_stabilitySb);
            }
        }

        private void UpdateFury(float current, float max)
        {
            float fraction = max > 0.001f ? current / max : 0f;
            if (furySlider != null) furySlider.value = fraction;
        }

        private void UpdateFuryMode(bool active)
        {
            if (furyActiveOverlay != null)
                furyActiveOverlay.SetActive(active);
        }

        private void UpdateWave(int wave)
        {
            if (waveLabel != null)
            {
                WaveEventType evt = WaveManager.Instance != null ? WaveManager.Instance.CurrentWaveEvent : WaveEventType.Standard;
                switch (evt)
                {
                    case WaveEventType.BossEncounter:
                        waveLabel.SetText("ONDA {0} [ALERTA: CHEFE]", wave);
                        break;
                    case WaveEventType.StealthSwarm:
                        waveLabel.SetText("ONDA {0} [ENXAME VELOZ]", wave);
                        break;
                    case WaveEventType.EntropicStorm:
                        waveLabel.SetText("ONDA {0} [TEMPESTADE ENTR\u00d3PICA]", wave);
                        break;
                    case WaveEventType.QuantumSurge:
                        waveLabel.SetText("ONDA {0} [SOBRECARGA QU\u00c2NTICA]", wave);
                        break;
                    default:
                        waveLabel.SetText("ONDA {0}", wave);
                        break;
                }
            }
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
        }

        private void UpdateEnemies(int count)
        {
            if (enemiesLabel != null) enemiesLabel.SetText("INIMIGOS: {0}", count);
        }

        private void ShowCountdown(int seconds)
        {
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(true);
            UpdateCountdown(seconds);
        }

        private void UpdateCountdown(int remaining)
        {
            if (countdownLabel != null)
            {
                if (WaveManager.IsScavengePhaseActive)
                {
                    countdownLabel.SetText("[COLETA 2x]: {0}s", remaining);
                }
                else
                {
                    countdownLabel.SetText("PR\u00d3XIMA ONDA EM {0}s", remaining);
                }
            }
        }

        private void UpdateAmmo(int current, int max)
        {
            if (ammoLabel != null) ammoLabel.SetText("{0} / {1}", current, max);
            if (_combat != null && _combat.ActiveWeapon != null)
            {
                UpdateWeaponDisplay(_combat.ActiveWeapon);
            }
        }

        private void UpdateFragments(int total)
        {
            if (fragmentsLabel != null) fragmentsLabel.SetText("⬡ {0}", total);
        }

        private void SetReloadIndicator(bool visible)
        {
            if (reloadIndicator != null) reloadIndicator.SetActive(visible);
            if (!visible && activeReloadSlider != null && _activeReloadFeedbackRoutine == null)
            {
                activeReloadSlider.gameObject.SetActive(false);
            }
        }

        // ── Damage Numbers ────────────────────────────────────────────────────
        private void HandleDamageDealt(Vector3 worldPos, float damage, bool isCrit)
        {
            SpawnDamageNumber(worldPos, damage, isCrit);
        }

        public void SpawnDamageNumber(Vector3 worldPos, float damage, bool isCrit = false)
        {
            if (worldCanvas == null) EnsureDamageNumberSetup();
            if (damageNumberPrefab == null || worldCanvas == null) return;

            TMP_Text label = _dmgPool.Count > 0
                ? _dmgPool.Pop()
                : Instantiate(damageNumberPrefab, worldCanvas);

            _damageSb.Clear();
            if (isCrit)
            {
                _damageSb.Append(Mathf.CeilToInt(damage));
                _damageSb.Append(" CRIT!");
            }
            else
            {
                _damageSb.Append('-');
                _damageSb.Append(Mathf.CeilToInt(damage));
            }
            label.SetText(_damageSb);
            label.color  = isCrit ? new Color(1f, 0.85f, 0.1f, 1f) : new Color(1f, 0.85f, 0.6f, 1f);
            label.fontSize = isCrit ? 28 : 22;
            label.gameObject.SetActive(true);

            Camera cam = uiCamera != null ? uiCamera : Camera.main;
            if (cam == null) return;

            Vector2 screenPos = cam.WorldToScreenPoint(worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                worldCanvas, screenPos, cam, out Vector2 localPos);

            label.rectTransform.anchoredPosition = localPos;

            StartCoroutine(AnimateDamageNumber(label, worldPos, isCrit));
        }

        private IEnumerator AnimateDamageNumber(TMP_Text label, Vector3 worldOrigin, bool isCrit)
        {
            float   duration = 0.85f;
            float   elapsed  = 0f;
            Camera  cam      = uiCamera != null ? uiCamera : Camera.main;
            Vector3 riseDir  = new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), 1.5f, 0f);
            Color   startCol = isCrit ? new Color(1f, 0.88f, 0.15f, 1f) : new Color(1f, 0.95f, 0.75f, 1f);
            Color   fadeCol  = isCrit ? new Color(1f, 0.4f, 0.1f, 0f) : new Color(1f, 0.3f, 0.1f, 0f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t  = elapsed / duration;

                Vector3 worldPos = worldOrigin + riseDir * (t * 1.8f);
                if (cam != null && worldCanvas != null)
                {
                    Vector2 screenPos = cam.WorldToScreenPoint(worldPos);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        worldCanvas, screenPos, cam, out Vector2 lp);
                    label.rectTransform.anchoredPosition = lp;
                }

                float alpha = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
                Color currentColor = Color.Lerp(startCol, fadeCol, t);
                currentColor.a = alpha;
                label.color = currentColor;

                float scale = isCrit
                    ? Mathf.Lerp(1.5f, 1.0f, Mathf.Sin(t * Mathf.PI * 0.5f))
                    : Mathf.Lerp(1.2f, 0.9f, t);
                label.transform.localScale = Vector3.one * scale;

                yield return null;
            }

            label.gameObject.SetActive(false);
            _dmgPool.Push(label);
        }

        private void PrewarmDamagePool()
        {
            if (damageNumberPrefab == null || worldCanvas == null) return;

            for (int i = 0; i < damageNumberPoolSize; i++)
            {
                var label = Instantiate(damageNumberPrefab, worldCanvas);
                label.gameObject.SetActive(false);
                _dmgPool.Push(label);
            }
        }
    }
}
