using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatKeeper.Core;

namespace CatKeeper
{
    /// <summary>
    /// UpgradeShopUI — High-performance, responsive Cyberpunk Upgrade & Ability Console.
    /// Follows the ability-skill-system, responsive-ui-design, and canvas-performance patterns:
    ///   - Balanced 2-Column Cyber Matrix:
    ///       Left Column:  Offensive Arsenal (Laser Damage, Overclock Fire Rate, Scatter Shotgun, Quantum Arc Beam)
    ///       Right Column: Tactical Cyberware (Carrier Agility, Temporal Aegis Shield, Anchor Nanite Repair, Core Overclock)
    ///   - Dynamic Cyber Cards: Distinct title, stat badge, and status/cost pill.
    ///   - Zero per-frame polling, fully event-driven, responsive anchors.
    ///   - Integrated Mobile Haptics and Audio feedback.
    /// </summary>
    [DisallowMultipleComponent]
    public class UpgradeShopUI : MonoBehaviour
    {
        [Header("Shop Panel Root")]
        [SerializeField] private GameObject shopPanel;

        [Header("Offensive Upgrades (Left Column)")]
        [SerializeField] private Button btnBuyDamage;
        [SerializeField] private Button btnBuyFireRate;
        [SerializeField] private Button btnBuyScatterShotgun;
        [SerializeField] private Button btnBuyQuantumArc;

        [Header("Defensive & Mobility Upgrades (Right Column)")]
        [SerializeField] private Button btnBuyCarrierAgility;
        [SerializeField] private Button btnBuyTemporalAegis;
        [SerializeField] private Button btnBuyHealCat;
        [SerializeField] private Button btnBuyMaxStability;

        [Header("Footer Controls")]
        [SerializeField] private Button btnCloseOrReady;

        [Header("UI Feedback")]
        [SerializeField] private TMP_Text fragmentsCounterText;
        [SerializeField] private TMP_Text statusFeedbackText;

        // Cyberpunk Palette
        private static readonly Color ColorBgOffense   = new Color(0.04f, 0.08f, 0.14f, 0.95f);
        private static readonly Color ColorBgDefense   = new Color(0.04f, 0.11f, 0.11f, 0.95f);
        private static readonly Color ColorBorderCyan  = new Color(0.00f, 0.95f, 1.00f, 0.85f);
        private static readonly Color ColorBorderGreen = new Color(0.00f, 1.00f, 0.65f, 0.85f);
        private static readonly Color ColorTextCyan    = new Color(0.20f, 0.95f, 1.00f, 1.00f);
        private static readonly Color ColorTextGreen   = new Color(0.20f, 1.00f, 0.60f, 1.00f);
        private static readonly Color ColorCostNormal  = new Color(0.20f, 0.95f, 1.00f, 1.00f);
        private static readonly Color ColorCostWarning = new Color(1.00f, 0.35f, 0.35f, 1.00f);
        private static readonly Color ColorOwnedGreen  = new Color(0.30f, 1.00f, 0.50f, 1.00f);
        private static readonly Color ColorSubtext     = new Color(0.70f, 0.80f, 0.90f, 0.90f);

        private UpgradeShop _shop;
        private WaveManager _waveManager;
        private Coroutine _feedbackRoutine;
        private bool _isInitialized = false;

        private void Awake()
        {
            _shop = FindFirstObjectByType<UpgradeShop>();
            _waveManager = FindFirstObjectByType<WaveManager>();

            InitializeCyberLayout();

            if (shopPanel != null)
            {
                shopPanel.SetActive(false);
            }

            if (statusFeedbackText != null)
            {
                statusFeedbackText.text = string.Empty;
            }

            WireButtons();
        }

        private void InitializeCyberLayout()
        {
            if (shopPanel == null) return;

            var panelRt = shopPanel.GetComponent<RectTransform>();
            if (panelRt != null)
            {
                panelRt.sizeDelta = new Vector2(740f, 580f);
                var bg = shopPanel.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = new Color(0.03f, 0.05f, 0.09f, 0.97f);
                }
            }

            // Ensure missing buttons are instantiated if needed
            EnsureButtonInstance(ref btnBuyScatterShotgun, "BtnBuyScatterShotgun", "[ SCATTER SHOTGUN ]", btnBuyDamage);
            EnsureButtonInstance(ref btnBuyQuantumArc,     "BtnBuyQuantumArc",     "[ QUANTUM ARC BEAM ]", btnBuyDamage);
            EnsureButtonInstance(ref btnBuyCarrierAgility, "BtnCarrierAgility",    "[ CARRIER AGILITY ]",  btnBuyDamage);
            EnsureButtonInstance(ref btnBuyTemporalAegis,  "BtnBuyTemporalAegis",  "[ TEMPORAL AEGIS ]",   btnBuyHealCat);

            // Lay out Left Column: Offensive Matrix
            Vector2 cardSize = new Vector2(330f, 64f);
            PositionCard(btnBuyDamage,           new Vector2(-175f, -145f), cardSize);
            PositionCard(btnBuyFireRate,         new Vector2(-175f, -215f), cardSize);
            PositionCard(btnBuyScatterShotgun,   new Vector2(-175f, -285f), cardSize);
            PositionCard(btnBuyQuantumArc,       new Vector2(-175f, -355f), cardSize);

            // Lay out Right Column: Tactical Cyberware
            PositionCard(btnBuyCarrierAgility,   new Vector2(175f, -145f), cardSize);
            PositionCard(btnBuyTemporalAegis,    new Vector2(175f, -215f), cardSize);
            PositionCard(btnBuyHealCat,          new Vector2(175f, -285f), cardSize);
            PositionCard(btnBuyMaxStability,     new Vector2(175f, -355f), cardSize);

            // Lay out Footer Ready Button
            if (btnCloseOrReady != null)
            {
                var readyRt = btnCloseOrReady.GetComponent<RectTransform>();
                if (readyRt != null)
                {
                    readyRt.anchorMin = new Vector2(0.5f, 0f);
                    readyRt.anchorMax = new Vector2(0.5f, 0f);
                    readyRt.pivot = new Vector2(0.5f, 0f);
                    readyRt.anchoredPosition = new Vector2(0f, 25f);
                    readyRt.sizeDelta = new Vector2(440f, 52f);
                }
            }

            _isInitialized = true;
        }

        private void EnsureButtonInstance(ref Button targetBtn, string name, string label, Button template)
        {
            if (targetBtn != null) return;

            var existing = shopPanel.transform.Find(name);
            if (existing != null)
            {
                targetBtn = existing.GetComponent<Button>();
            }
            else if (template != null)
            {
                GameObject go = Instantiate(template.gameObject, shopPanel.transform);
                go.name = name;
                targetBtn = go.GetComponent<Button>();
                var tmp = go.GetComponentInChildren<TMP_Text>();
                if (tmp != null) tmp.text = label;
            }
        }

        private void PositionCard(Button btn, Vector2 pos, Vector2 size)
        {
            if (btn == null) return;
            var rt = btn.GetComponent<RectTransform>();
            if (rt == null) return;

            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private void WireButtons()
        {
            WireCard(btnBuyDamage,           () => _shop?.BuyDamageUpgrade());
            WireCard(btnBuyFireRate,         () => _shop?.BuyFireRateUpgrade());
            WireCard(btnBuyScatterShotgun,   () => _shop?.BuyScatterShotgun());
            WireCard(btnBuyQuantumArc,       () => _shop?.BuyQuantumArcBeam());
            WireCard(btnBuyCarrierAgility,   () => _shop?.BuyCarrierAgility());
            WireCard(btnBuyTemporalAegis,    () => _shop?.BuyTemporalAegis());
            WireCard(btnBuyHealCat,          () => _shop?.BuyAnchorHeal());
            WireCard(btnBuyMaxStability,     () => _shop?.BuyMaxStabilityBoost());

            if (btnCloseOrReady != null)
            {
                btnCloseOrReady.onClick.RemoveAllListeners();
                btnCloseOrReady.onClick.AddListener(HandleCloseOrReady);
            }
        }

        private void WireCard(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                MobileHaptics.TriggerLightImpact();
                action?.Invoke();
            });
        }

        private void OnEnable()
        {
            if (_shop == null)
            {
                _shop = UpgradeShop.Instance ?? FindFirstObjectByType<UpgradeShop>();
            }

            if (_shop != null)
            {
                _shop.OnShopToggled -= HandleShopToggled;
                _shop.OnShopToggled += HandleShopToggled;
                _shop.OnPurchaseSucceeded -= HandlePurchaseSucceeded;
                _shop.OnPurchaseSucceeded += HandlePurchaseSucceeded;
                _shop.OnPurchaseFailed -= HandlePurchaseFailed;
                _shop.OnPurchaseFailed += HandlePurchaseFailed;
            }

            WaveManager.OnDataFragmentsChanged += UpdateFragmentsDisplay;
            WeaponArsenalManager.OnWeaponUnlocked += HandleWeaponUnlocked;
            PlayerBuffManager.OnBuffStarted += HandleBuffChanged;
            PlayerBuffManager.OnBuffEnded += HandleBuffEnded;
        }

        private void OnDisable()
        {
            if (_shop != null)
            {
                _shop.OnShopToggled -= HandleShopToggled;
                _shop.OnPurchaseSucceeded -= HandlePurchaseSucceeded;
                _shop.OnPurchaseFailed -= HandlePurchaseFailed;
            }

            WaveManager.OnDataFragmentsChanged -= UpdateFragmentsDisplay;
            WeaponArsenalManager.OnWeaponUnlocked -= HandleWeaponUnlocked;
            PlayerBuffManager.OnBuffStarted -= HandleBuffChanged;
            PlayerBuffManager.OnBuffEnded -= HandleBuffEnded;
        }

        private void HandleWeaponUnlocked(int _) => RefreshAllButtons();
        private void HandleBuffChanged(BuffType type, float _) { if (type == BuffType.TemporalAegis) RefreshAllButtons(); }
        private void HandleBuffEnded(BuffType type) { if (type == BuffType.TemporalAegis) RefreshAllButtons(); }

        private void HandleShopToggled(bool isOpen)
        {
            if (shopPanel != null)
            {
                shopPanel.SetActive(isOpen);
            }

            if (isOpen)
            {
                if (!_isInitialized) InitializeCyberLayout();
                RefreshAllButtons();
                if (_waveManager != null)
                {
                    UpdateFragmentsDisplay(_waveManager.DataFragments);
                }
            }
        }

        public void RefreshAllButtons()
        {
            if (_shop == null) return;
            int playerFrags = _waveManager != null ? _waveManager.DataFragments : 0;

            // 1. Damage Upgrade
            FormatCard(btnBuyDamage, 
                "DAMAGE MATRIX", 
                "+10 Laser DMG", 
                _shop.CostDamageUpgrade, 
                playerFrags, 
                false, 
                string.Empty, 
                ColorBgOffense, 
                ColorBorderCyan);

            // 2. Fire Rate Upgrade
            FormatCard(btnBuyFireRate, 
                "OVERCLOCK ACCEL", 
                "+15% Fire Rate", 
                _shop.CostFireRateUpgrade, 
                playerFrags, 
                false, 
                string.Empty, 
                ColorBgOffense, 
                ColorBorderCyan);

            // 3. Scatter Shotgun
            bool shotgunUnlocked = _shop.IsScatterShotgunUnlocked();
            FormatCard(btnBuyScatterShotgun, 
                "SCATTER SHOTGUN", 
                shotgunUnlocked ? "Close-Range Burst" : "Heavy Plasma Spread", 
                _shop.CostScatterShotgun, 
                playerFrags, 
                shotgunUnlocked, 
                "[OWNED]", 
                ColorBgOffense, 
                ColorBorderCyan);

            // 4. Quantum Arc Beam
            bool arcUnlocked = _shop.IsQuantumArcBeamUnlocked();
            FormatCard(btnBuyQuantumArc, 
                "QUANTUM ARC BEAM", 
                arcUnlocked ? "Multi-Chain Shock" : "Chained Lightning", 
                _shop.CostQuantumArcBeam, 
                playerFrags, 
                arcUnlocked, 
                "[OWNED]", 
                ColorBgOffense, 
                ColorBorderCyan);

            // 5. Carrier Agility
            var pc = FindFirstObjectByType<PlayerController>();
            float speedMult = pc != null ? pc.CarrierSpeedMultiplier : 1.0f;
            int bonusPct = Mathf.RoundToInt((speedMult - 1.0f) * 100f);
            string agilitySub = bonusPct > 0 ? $"+25% Carry Speed [{bonusPct}%]" : "+25% Carry Speed";
            FormatCard(btnBuyCarrierAgility, 
                "EXOSKELETON RIG", 
                agilitySub, 
                _shop.CostCarrierAgility, 
                playerFrags, 
                false, 
                string.Empty, 
                ColorBgDefense, 
                ColorBorderGreen);

            // 6. Temporal Aegis
            bool aegisActive = PlayerBuffManager.Instance != null && PlayerBuffManager.Instance.IsAegisShieldActive;
            int charges = aegisActive ? PlayerBuffManager.Instance.AegisCharges : 0;
            FormatCard(btnBuyTemporalAegis, 
                "TEMPORAL AEGIS", 
                aegisActive ? $"Reality Shield ({charges} Hits)" : "2-Hit Reality Shield", 
                _shop.CostTemporalAegis, 
                playerFrags, 
                aegisActive, 
                aegisActive ? $"[ACTIVE {charges}x]" : string.Empty, 
                ColorBgDefense, 
                ColorBorderGreen);

            // 7. Repair Anchor
            FormatCard(btnBuyHealCat, 
                "NANITE REPAIR", 
                "+20 Anchor Stability", 
                _shop.CostAnchorHeal, 
                playerFrags, 
                false, 
                string.Empty, 
                ColorBgDefense, 
                ColorBorderGreen);

            // 8. Overclock Core
            FormatCard(btnBuyMaxStability, 
                "CORE EXPANSION", 
                "+25 Max Stability", 
                _shop.CostMaxStabilityBoost, 
                playerFrags, 
                false, 
                string.Empty, 
                ColorBgDefense, 
                ColorBorderGreen);
        }

        /// <summary>
        /// Formats an individual Cyberpunk Upgrade Card with title, bonus description, and cost badge.
        /// Prevents text overlap and provides instant visual feedback on affordability.
        /// </summary>
        private void FormatCard(Button btn, string title, string subtitle, int cost, int currentFrags, bool isLockedOrOwned, string lockedLabel, Color bgColor, Color borderColor)
        {
            if (btn == null) return;

            // 1. Configure Card Background & Border
            var bgImg = btn.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.color = isLockedOrOwned ? new Color(bgColor.r * 0.6f, bgColor.g * 0.6f, bgColor.b * 0.6f, 0.7f) : bgColor;
            }

            // Ensure Glowing Outline Border
            var borderTransform = btn.transform.Find("GlowBorder");
            Image borderImg = null;
            if (borderTransform != null)
            {
                borderImg = borderTransform.GetComponent<Image>();
            }
            else
            {
                var borderObj = new GameObject("GlowBorder", typeof(RectTransform));
                borderObj.transform.SetParent(btn.transform, false);
                var bRt = borderObj.GetComponent<RectTransform>();
                bRt.anchorMin = Vector2.zero;
                bRt.anchorMax = Vector2.one;
                bRt.offsetMin = new Vector2(1f, 1f);
                bRt.offsetMax = new Vector2(-1f, -1f);
                borderImg = borderObj.AddComponent<Image>();
                borderImg.raycastTarget = false;
            }

            if (borderImg != null)
            {
                borderImg.color = isLockedOrOwned ? new Color(0.2f, 0.3f, 0.35f, 0.4f) : borderColor;
            }

            // 2. Resolve or Create Text Components
            TMP_Text titleText = null;
            TMP_Text subText = null;
            TMP_Text costBadge = null;

            var tObj = btn.transform.Find("Title");
            if (tObj != null) titleText = tObj.GetComponent<TMP_Text>();

            var sObj = btn.transform.Find("Subtitle");
            if (sObj != null) subText = sObj.GetComponent<TMP_Text>();

            var cObj = btn.transform.Find("Cost");
            if (cObj != null) costBadge = cObj.GetComponent<TMP_Text>();

            // Fallback for pre-existing buttons with single or two text children
            if (titleText == null)
            {
                var texts = btn.GetComponentsInChildren<TMP_Text>(true);
                if (texts.Length > 0) titleText = texts[0];
                if (texts.Length > 1) costBadge = texts[1];
            }

            // Create Subtitle if missing
            if (subText == null && titleText != null)
            {
                var subGo = new GameObject("Subtitle", typeof(RectTransform));
                subGo.transform.SetParent(btn.transform, false);
                var sRt = subGo.GetComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0f, 0f);
                sRt.anchorMax = new Vector2(0.68f, 0.48f);
                sRt.offsetMin = new Vector2(12f, 4f);
                sRt.offsetMax = Vector2.zero;
                subText = subGo.AddComponent<TextMeshProUGUI>();
                subText.fontSize = 11f;
                subText.fontStyle = FontStyles.Normal;
                subText.alignment = TextAlignmentOptions.Left;
                subText.raycastTarget = false;
            }

            // Position and Configure Title
            if (titleText != null)
            {
                titleText.text = title;
                titleText.color = isLockedOrOwned ? Color.gray : Color.white;
                titleText.fontSize = 13f;
                titleText.fontStyle = FontStyles.Bold;
                var tRt = titleText.rectTransform;
                tRt.anchorMin = new Vector2(0f, 0.48f);
                tRt.anchorMax = new Vector2(0.68f, 1f);
                tRt.offsetMin = new Vector2(12f, 0f);
                tRt.offsetMax = new Vector2(0f, -4f);
                titleText.alignment = TextAlignmentOptions.Left;
            }

            // Position and Configure Subtitle
            if (subText != null)
            {
                subText.text = subtitle;
                subText.color = isLockedOrOwned ? new Color(0.5f, 0.5f, 0.5f, 0.7f) : ColorSubtext;
            }

            // Position and Configure Cost / Status Badge
            if (costBadge != null)
            {
                var cRt = costBadge.rectTransform;
                cRt.anchorMin = new Vector2(0.66f, 0f);
                cRt.anchorMax = new Vector2(1f, 1f);
                cRt.offsetMin = Vector2.zero;
                cRt.offsetMax = new Vector2(-10f, 0f);
                costBadge.alignment = TextAlignmentOptions.Right;

                if (isLockedOrOwned)
                {
                    costBadge.text = lockedLabel;
                    costBadge.color = ColorOwnedGreen;
                    costBadge.fontSize = 12f;
                    btn.interactable = false;
                }
                else
                {
                    bool canAfford = currentFrags >= cost;
                    costBadge.text = $"{cost} ⬡";
                    costBadge.color = canAfford ? ColorCostNormal : ColorCostWarning;
                    costBadge.fontSize = 14f;
                    costBadge.fontStyle = FontStyles.Bold;
                    btn.interactable = true;
                }
            }
        }

        private void HandlePurchaseSucceeded(string itemName)
        {
            MobileHaptics.TriggerMediumImpact();
            ShowFeedback($"<color=#00FF88>â ACQUIRED: {itemName}</color>");
            RefreshAllButtons();
        }

        private void HandlePurchaseFailed(string reason)
        {
            MobileHaptics.TriggerHeavyWarning();
            ShowFeedback($"<color=#FF4455>â  {reason}</color>");
        }

        private void ShowFeedback(string message)
        {
            if (statusFeedbackText == null) return;

            if (_feedbackRoutine != null)
            {
                StopCoroutine(_feedbackRoutine);
            }

            _feedbackRoutine = StartCoroutine(CoShowFeedback(message));
        }

        private IEnumerator CoShowFeedback(string message)
        {
            statusFeedbackText.text = message;
            yield return new WaitForSeconds(2.5f);
            statusFeedbackText.text = string.Empty;
            _feedbackRoutine = null;
        }

        private void UpdateFragmentsDisplay(int amount)
        {
            if (fragmentsCounterText != null)
            {
                fragmentsCounterText.text = $"FRAGMENTOS: <color=#00F0FF>⬡ {amount}</color>";
            }
            RefreshAllButtons();
        }

        private void HandleCloseOrReady()
        {
            MobileHaptics.TriggerMediumImpact();
            _shop?.CloseShop();
            _waveManager?.SkipInterWaveCountdown();
        }
    }
}
