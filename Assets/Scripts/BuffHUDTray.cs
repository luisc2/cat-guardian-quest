using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CatKeeper.Abilities;

namespace CatKeeper
{
    /// <summary>
    /// BuffHUDTray — Real-time tactical status display for combat buffs (Overcharge, Temporal Aegis)
    /// and Quantum Cat ability cooldown tracking with radial/fill progression and ready pulse animations.
    /// Self-assembles programmatically on the Canvas, zero GC in Update, responsive across mobile aspect ratios.
    /// </summary>
    [DisallowMultipleComponent]
    public class BuffHUDTray : MonoBehaviour
    {
        public static BuffHUDTray Instance { get; private set; }

        private RectTransform _rootRect;
        private CanvasGroup _canvasGroup;

        // Overcharge UI Chip
        private GameObject _overchargeChip;
        private TMP_Text _overchargeLabel;
        private Image _overchargeBar;

        // Aegis UI Chip
        private GameObject _aegisChip;
        private TMP_Text _aegisLabel;
        private Image _aegisBar;

        // Ability Cooldown Chips
        private GameObject _empChip;
        private TMP_Text _empLabel;
        private Image _empBar;
        private Coroutine _empPulseRoutine;

        private GameObject _stasisChip;
        private TMP_Text _stasisLabel;
        private Image _stasisBar;
        private Coroutine _stasisPulseRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;

            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            Canvas targetCanvas = null;
            foreach (var c in canvases)
            {
                if (c.isActiveAndEnabled && c.renderMode != RenderMode.WorldSpace)
                {
                    targetCanvas = c;
                    break;
                }
            }

            if (targetCanvas == null)
            {
                GameObject canvasObj = new GameObject("BuffHUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                targetCanvas = canvasObj.GetComponent<Canvas>();
                targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                targetCanvas.sortingOrder = 50;
            }

            GameObject trayObj = new GameObject("BuffHUDTray", typeof(RectTransform), typeof(BuffHUDTray));
            trayObj.transform.SetParent(targetCanvas.transform, false);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BuildUIHierarchy();
        }

        private void OnEnable()
        {
            PlayerBuffManager.OnBuffStarted += HandleBuffStarted;
            PlayerBuffManager.OnBuffEnded += HandleBuffEnded;
            PlayerBuffManager.OnBuffTimerUpdated += HandleBuffTimerUpdated;

            CatAbilityHandler.OnAbilityCooldownProgress += HandleAbilityCooldownProgress;
            CatAbilityHandler.OnAbilityReady += HandleAbilityReady;
            GameEvents.OnAbilityCooldownUpdated += HandleAbilityCooldownProgress;
            GameEvents.OnAbilityReady += HandleAbilityReady;
        }

        private void OnDisable()
        {
            PlayerBuffManager.OnBuffStarted -= HandleBuffStarted;
            PlayerBuffManager.OnBuffEnded -= HandleBuffEnded;
            PlayerBuffManager.OnBuffTimerUpdated -= HandleBuffTimerUpdated;

            CatAbilityHandler.OnAbilityCooldownProgress -= HandleAbilityCooldownProgress;
            CatAbilityHandler.OnAbilityReady -= HandleAbilityReady;
            GameEvents.OnAbilityCooldownUpdated -= HandleAbilityCooldownProgress;
            GameEvents.OnAbilityReady -= HandleAbilityReady;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BuildUIHierarchy()
        {
            _rootRect = GetComponent<RectTransform>();
            _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            // Position at bottom-left, slightly above weapon/ammo controls
            _rootRect.anchorMin = new Vector2(0f, 0f);
            _rootRect.anchorMax = new Vector2(0f, 0f);
            _rootRect.pivot = new Vector2(0f, 0f);
            _rootRect.anchoredPosition = new Vector2(24f, 130f);
            _rootRect.sizeDelta = new Vector2(280f, 190f);

            // 1. Overcharge Chip
            _overchargeChip = CreateBuffChip("OverchargeChip", 0f, new Color(1f, 0.55f, 0.1f, 0.92f), out _overchargeLabel, out _overchargeBar);
            _overchargeChip.SetActive(false);

            // 2. Aegis Chip
            _aegisChip = CreateBuffChip("AegisChip", 46f, new Color(0.2f, 0.95f, 0.45f, 0.92f), out _aegisLabel, out _aegisBar);
            _aegisChip.SetActive(false);

            // 3. EMP Ability Cooldown Chip
            _empChip = CreateBuffChip("EMPAbilityChip", 92f, new Color(0.12f, 0.85f, 1f, 0.95f), out _empLabel, out _empBar);
            _empChip.SetActive(false);

            // 4. Stasis Ability Cooldown Chip
            _stasisChip = CreateBuffChip("StasisAbilityChip", 138f, new Color(0.75f, 0.35f, 1f, 0.95f), out _stasisLabel, out _stasisBar);
            _stasisChip.SetActive(false);
        }

        private GameObject CreateBuffChip(string name, float yOffset, Color accentColor, out TMP_Text labelOut, out Image barOut)
        {
            GameObject chip = new GameObject(name, typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(transform, false);
            RectTransform rt = chip.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(0f, yOffset);
            rt.sizeDelta = new Vector2(230f, 38f);

            Image bg = chip.GetComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.11f, 0.88f);

            // Progress bar
            GameObject barObj = new GameObject("ProgressBar", typeof(RectTransform), typeof(Image));
            barObj.transform.SetParent(chip.transform, false);
            RectTransform barRT = barObj.GetComponent<RectTransform>();
            barRT.anchorMin = new Vector2(0f, 0f);
            barRT.anchorMax = new Vector2(1f, 0.15f);
            barRT.sizeDelta = Vector2.zero;
            barOut = barObj.GetComponent<Image>();
            barOut.color = accentColor;

            // Label
            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelObj.transform.SetParent(chip.transform, false);
            RectTransform labelRT = labelObj.GetComponent<RectTransform>();
            labelRT.anchorMin = new Vector2(0.05f, 0.15f);
            labelRT.anchorMax = new Vector2(0.95f, 0.95f);
            labelRT.sizeDelta = Vector2.zero;

            labelOut = labelObj.GetComponent<TextMeshProUGUI>();
            labelOut.fontSize = 13;
            labelOut.fontStyle = FontStyles.Bold;
            labelOut.alignment = TextAlignmentOptions.MidlineLeft;
            labelOut.color = accentColor;
            labelOut.text = name;

            return chip;
        }

        private void HandleBuffStarted(BuffType type, float duration)
        {
            if (type == BuffType.Overcharge && _overchargeChip != null)
            {
                _overchargeChip.SetActive(true);
            }
            else if (type == BuffType.TemporalAegis && _aegisChip != null)
            {
                _aegisChip.SetActive(true);
            }
        }

        private void HandleBuffEnded(BuffType type)
        {
            if (type == BuffType.Overcharge && _overchargeChip != null)
            {
                _overchargeChip.SetActive(false);
            }
            else if (type == BuffType.TemporalAegis && _aegisChip != null)
            {
                _aegisChip.SetActive(false);
            }
        }

        private void HandleBuffTimerUpdated(BuffType type, float remaining, float total)
        {
            float frac = total > 0f ? remaining / total : 0f;

            if (type == BuffType.Overcharge && _overchargeChip != null && _overchargeChip.activeSelf)
            {
                if (_overchargeLabel != null)
                {
                    _overchargeLabel.text = $"[PWR] SOBRECARGA: {remaining:F1}s";
                }
                if (_overchargeBar != null)
                {
                    _overchargeBar.rectTransform.anchorMax = new Vector2(frac, 0.15f);
                }
            }
            else if (type == BuffType.TemporalAegis && _aegisChip != null && _aegisChip.activeSelf)
            {
                int charges = PlayerBuffManager.Instance != null ? PlayerBuffManager.Instance.AegisCharges : 0;
                if (_aegisLabel != null)
                {
                    _aegisLabel.text = $"[AEGIS] (x{charges}): {remaining:F1}s";
                }
                if (_aegisBar != null)
                {
                    _aegisBar.rectTransform.anchorMax = new Vector2(frac, 0.15f);
                }
            }
        }

        private void HandleAbilityCooldownProgress(string abilityId, float remainingNormalized)
        {
            if (string.IsNullOrEmpty(abilityId)) return;

            bool isEmp = abilityId.IndexOf("emp", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isStasis = abilityId.IndexOf("stasis", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            abilityId.IndexOf("dash", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isEmp && _empChip != null)
            {
                if (remainingNormalized > 0.001f)
                {
                    if (!_empChip.activeSelf) _empChip.SetActive(true);
                    float fill = 1f - remainingNormalized;
                    if (_empBar != null) _empBar.rectTransform.anchorMax = new Vector2(fill, 0.15f);
                    if (_empLabel != null) _empLabel.text = $"[EMP] RECARREGANDO ({Mathf.RoundToInt(fill * 100f)}%)";
                }
                else if (_empChip.activeSelf)
                {
                    if (_empBar != null) _empBar.rectTransform.anchorMax = new Vector2(1f, 0.15f);
                    if (_empLabel != null) _empLabel.text = "[EMP] PRONTO!";
                }
            }
            else if (isStasis && _stasisChip != null)
            {
                if (remainingNormalized > 0.001f)
                {
                    if (!_stasisChip.activeSelf) _stasisChip.SetActive(true);
                    float fill = 1f - remainingNormalized;
                    if (_stasisBar != null) _stasisBar.rectTransform.anchorMax = new Vector2(fill, 0.15f);
                    if (_stasisLabel != null) _stasisLabel.text = $"[ESTASE] RECARREGANDO ({Mathf.RoundToInt(fill * 100f)}%)";
                }
                else if (_stasisChip.activeSelf)
                {
                    if (_stasisBar != null) _stasisBar.rectTransform.anchorMax = new Vector2(1f, 0.15f);
                    if (_stasisLabel != null) _stasisLabel.text = "[ESTASE] PRONTO!";
                }
            }
        }

        private void HandleAbilityReady(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId)) return;

            bool isEmp = abilityId.IndexOf("emp", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isStasis = abilityId.IndexOf("stasis", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            abilityId.IndexOf("dash", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isEmp && _empChip != null)
            {
                _empChip.SetActive(true);
                if (_empLabel != null) _empLabel.text = "[EMP] PRONTO!";
                if (_empBar != null) _empBar.rectTransform.anchorMax = new Vector2(1f, 0.15f);
                if (_empPulseRoutine != null) StopCoroutine(_empPulseRoutine);
                _empPulseRoutine = StartCoroutine(PulseChipCoroutine(_empChip, 2.5f));
            }
            else if (isStasis && _stasisChip != null)
            {
                _stasisChip.SetActive(true);
                if (_stasisLabel != null) _stasisLabel.text = "[ESTASE] PRONTO!";
                if (_stasisBar != null) _stasisBar.rectTransform.anchorMax = new Vector2(1f, 0.15f);
                if (_stasisPulseRoutine != null) StopCoroutine(_stasisPulseRoutine);
                _stasisPulseRoutine = StartCoroutine(PulseChipCoroutine(_stasisChip, 2.5f));
            }
        }

        private IEnumerator PulseChipCoroutine(GameObject chip, float autoHideDelay)
        {
            Vector3 baseScale = Vector3.one;
            float pulseTime = 0.35f;
            float elapsed = 0f;

            // Scale punch pulse
            while (elapsed < pulseTime)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / pulseTime;
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.18f;
                chip.transform.localScale = baseScale * scale;
                yield return null;
            }

            chip.transform.localScale = baseScale;

            // Grace period before auto-hiding ready chip to reduce clutter
            yield return new WaitForSeconds(autoHideDelay);

            // Fade out smoothly
            CanvasGroup cg = chip.GetComponent<CanvasGroup>();
            if (cg == null) cg = chip.AddComponent<CanvasGroup>();

            float fadeElapsed = 0f;
            while (fadeElapsed < 0.3f)
            {
                fadeElapsed += Time.deltaTime;
                cg.alpha = Mathf.Lerp(1f, 0f, fadeElapsed / 0.3f);
                yield return null;
            }

            cg.alpha = 1f;
            chip.SetActive(false);
        }
    }
}
