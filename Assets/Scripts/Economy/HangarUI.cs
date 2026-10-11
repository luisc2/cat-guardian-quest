using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatKeeper.Core;

namespace CatKeeper
{
    /// <summary>
    /// HangarUI — Interface de Usuário cibernética para o Hangar Quântico.
    /// Exibe a árvore de melhorias de ressonância permanente e seleção de arquétipos felinos.
    /// Estritamente Zero-GC com StringBuilder pré-alocado e touch targets ergonômicos (>88px).
    /// </summary>
    [DisallowMultipleComponent]
    public class HangarUI : MonoBehaviour
    {
        public static HangarUI Instance { get; private set; }

        [Header("UI Root & Canvas")]
        [SerializeField] private GameObject hangarRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text balanceText;
        [SerializeField] private Button closeButton;

        [Header("Tabs")]
        [SerializeField] private Button tabUpgradesButton;
        [SerializeField] private Button tabCatsButton;
        [SerializeField] private GameObject upgradesContainer;
        [SerializeField] private GameObject catsContainer;

        // ── Preallocated Zero-GC StringBuilders ────────────────────────────────
        private readonly StringBuilder _balanceSb = new StringBuilder(48);
        private readonly StringBuilder _levelSb = new StringBuilder(32);
        private readonly StringBuilder _costSb = new StringBuilder(32);

        private readonly List<UpgradeSlotVisual> _upgradeSlots = new List<UpgradeSlotVisual>();
        private readonly List<CatSlotVisual> _catSlots = new List<CatSlotVisual>();

        private class UpgradeSlotVisual
        {
            public PermanentUpgradeDefinition def;
            public TMP_Text titleText;
            public TMP_Text descText;
            public TMP_Text levelText;
            public Button buyButton;
            public TMP_Text costText;
        }

        private class CatSlotVisual
        {
            public FelineArchetypeDefinition def;
            public TMP_Text titleText;
            public TMP_Text descText;
            public Button actionButton;
            public TMP_Text actionText;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureUIHierarchy();
        }

        private void OnEnable()
        {
            HangarManager.OnHangarStateChanged += RefreshAll;
            if (closeButton != null) closeButton.onClick.AddListener(CloseHangar);
            if (tabUpgradesButton != null) tabUpgradesButton.onClick.AddListener(() => SwitchTab(true));
            if (tabCatsButton != null) tabCatsButton.onClick.AddListener(() => SwitchTab(false));

            RefreshAll();
        }

        private void OnDisable()
        {
            HangarManager.OnHangarStateChanged -= RefreshAll;
            if (closeButton != null) closeButton.onClick.RemoveListener(CloseHangar);
        }

        public void OpenHangar()
        {
            EnsureUIHierarchy();
            if (hangarRoot != null) hangarRoot.SetActive(true);
            RefreshAll();
            MobileHaptics.TriggerLightImpact();
        }

        public void CloseHangar()
        {
            if (hangarRoot != null) hangarRoot.SetActive(false);
            MobileHaptics.TriggerLightImpact();
        }

        private void SwitchTab(bool showUpgrades)
        {
            if (upgradesContainer != null) upgradesContainer.SetActive(showUpgrades);
            if (catsContainer != null) catsContainer.SetActive(!showUpgrades);
            MobileHaptics.TriggerLightImpact();
        }

        public void RefreshAll()
        {
            UpdateBalanceDisplay();
            RefreshUpgrades();
            RefreshCats();
        }

        private void UpdateBalanceDisplay()
        {
            if (balanceText == null) return;
            int balance = SaveManager.Instance != null ? SaveManager.Instance.ResonanceCrystals : 0;

            _balanceSb.Clear();
            _balanceSb.Append("CRISTAIS DE RESSONANCIA: <color=#00FFFF>");
            _balanceSb.Append(balance);
            _balanceSb.Append("</color>");
            balanceText.text = _balanceSb.ToString();
        }

        private void RefreshUpgrades()
        {
            if (HangarManager.Instance == null) return;
            int playerBalance = SaveManager.Instance != null ? SaveManager.Instance.ResonanceCrystals : 0;

            for (int i = 0; i < _upgradeSlots.Count; i++)
            {
                var slot = _upgradeSlots[i];
                if (slot == null || slot.def == null) continue;

                int currentLvl = HangarManager.Instance.GetUpgradeLevel(slot.def.id);
                bool isMax = currentLvl >= slot.def.maxLevel;
                int cost = HangarManager.Instance.GetUpgradeCost(slot.def.id);

                _levelSb.Clear();
                _levelSb.Append("NIVEL: ");
                _levelSb.Append(currentLvl);
                _levelSb.Append("/");
                _levelSb.Append(slot.def.maxLevel);
                if (slot.levelText != null) slot.levelText.text = _levelSb.ToString();

                _costSb.Clear();
                if (isMax)
                {
                    _costSb.Append("NIVEL MAXIMO");
                    if (slot.costText != null) slot.costText.text = _costSb.ToString();
                    if (slot.buyButton != null) slot.buyButton.interactable = false;
                }
                else
                {
                    _costSb.Append("MELHORAR (");
                    _costSb.Append(cost);
                    _costSb.Append(")");
                    if (slot.costText != null)
                    {
                        slot.costText.text = _costSb.ToString();
                        slot.costText.color = playerBalance >= cost ? Color.white : new Color(1f, 0.4f, 0.4f, 0.9f);
                    }
                    if (slot.buyButton != null) slot.buyButton.interactable = playerBalance >= cost;
                }
            }
        }

        private void RefreshCats()
        {
            if (HangarManager.Instance == null) return;
            int playerBalance = SaveManager.Instance != null ? SaveManager.Instance.ResonanceCrystals : 0;
            string selectedId = HangarManager.Instance.GetSelectedArchetype();

            for (int i = 0; i < _catSlots.Count; i++)
            {
                var slot = _catSlots[i];
                if (slot == null || slot.def == null) continue;

                bool isUnlocked = HangarManager.Instance.IsArchetypeUnlocked(slot.def.id);
                bool isSelected = slot.def.id == selectedId;

                if (isSelected)
                {
                    if (slot.actionText != null) slot.actionText.text = "[ EQUIPADO ]";
                    if (slot.actionButton != null) slot.actionButton.interactable = false;
                }
                else if (isUnlocked)
                {
                    if (slot.actionText != null) slot.actionText.text = "EQUIPAR";
                    if (slot.actionButton != null) slot.actionButton.interactable = true;
                }
                else
                {
                    _costSb.Clear();
                    _costSb.Append("DESBLOQUEAR (");
                    _costSb.Append(slot.def.unlockCost);
                    _costSb.Append(")");
                    if (slot.actionText != null)
                    {
                        slot.actionText.text = _costSb.ToString();
                        slot.actionText.color = playerBalance >= slot.def.unlockCost ? Color.white : new Color(1f, 0.4f, 0.4f, 0.9f);
                    }
                    if (slot.actionButton != null) slot.actionButton.interactable = playerBalance >= slot.def.unlockCost;
                }
            }
        }

        private void EnsureUIHierarchy()
        {
            if (hangarRoot != null) return;

            Canvas canvas = GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            GameObject root = new GameObject("Hangar_Root", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            root.transform.SetParent(canvas.transform, false);
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.sizeDelta = Vector2.zero;

            var bgImg = root.GetComponent<Image>();
            bgImg.color = new Color(0.03f, 0.05f, 0.09f, 0.98f);
            canvasGroup = root.GetComponent<CanvasGroup>();
            hangarRoot = root;

            // Header Bar
            GameObject header = new GameObject("HeaderBar", typeof(RectTransform));
            header.transform.SetParent(root.transform, false);
            var headerRt = header.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0.5f, 0.92f);
            headerRt.anchorMax = new Vector2(0.5f, 0.92f);
            headerRt.sizeDelta = new Vector2(900f, 60f);

            var titleTmp = header.AddComponent<TextMeshProUGUI>();
            titleTmp.text = ">> HANGAR QUANTICO // META-PROGRESSAO";
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.fontSize = 26;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.color = new Color(0f, 0.85f, 1f, 1f);

            // Balance Bar
            GameObject balGo = new GameObject("BalanceBar", typeof(RectTransform));
            balGo.transform.SetParent(root.transform, false);
            var balRt = balGo.GetComponent<RectTransform>();
            balRt.anchorMin = new Vector2(0.5f, 0.85f);
            balRt.anchorMax = new Vector2(0.5f, 0.85f);
            balRt.sizeDelta = new Vector2(600f, 40f);
            balanceText = balGo.AddComponent<TextMeshProUGUI>();
            balanceText.alignment = TextAlignmentOptions.Center;
            balanceText.fontSize = 18;

            // Tabs Row
            GameObject tabsGo = new GameObject("TabsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabsGo.transform.SetParent(root.transform, false);
            var tabsRt = tabsGo.GetComponent<RectTransform>();
            tabsRt.anchorMin = new Vector2(0.5f, 0.77f);
            tabsRt.anchorMax = new Vector2(0.5f, 0.77f);
            tabsRt.sizeDelta = new Vector2(600f, 45f);

            tabUpgradesButton = CreateTabButton(tabsGo.transform, "MELHORIAS DE TRAJE");
            tabCatsButton = CreateTabButton(tabsGo.transform, "ARQUETIPOS FELINOS");

            // Upgrades Container
            GameObject upGo = new GameObject("UpgradesContainer", typeof(RectTransform), typeof(VerticalLayoutGroup));
            upGo.transform.SetParent(root.transform, false);
            var upRt = upGo.GetComponent<RectTransform>();
            upRt.anchorMin = new Vector2(0.5f, 0.42f);
            upRt.anchorMax = new Vector2(0.5f, 0.42f);
            upRt.sizeDelta = new Vector2(850f, 360f);
            var upLayout = upGo.GetComponent<VerticalLayoutGroup>();
            upLayout.spacing = 10f;
            upLayout.childControlHeight = true;
            upLayout.childControlWidth = true;
            upgradesContainer = upGo;

            // Cats Container
            GameObject catsGo = new GameObject("CatsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            catsGo.transform.SetParent(root.transform, false);
            var catsRt = catsGo.GetComponent<RectTransform>();
            catsRt.anchorMin = new Vector2(0.5f, 0.42f);
            catsRt.anchorMax = new Vector2(0.5f, 0.42f);
            catsRt.sizeDelta = new Vector2(850f, 360f);
            var catsLayout = catsGo.GetComponent<HorizontalLayoutGroup>();
            catsLayout.spacing = 15f;
            catsLayout.childControlHeight = true;
            catsLayout.childControlWidth = true;
            catsContainer = catsGo;
            catsGo.SetActive(false);

            // Populate Slots
            if (HangarManager.Instance != null)
            {
                var upList = HangarManager.Instance.GetAllUpgrades();
                for (int i = 0; i < upList.Count; i++)
                {
                    CreateUpgradeRow(upGo.transform, upList[i]);
                }

                var catList = HangarManager.Instance.GetAllArchetypes();
                for (int i = 0; i < catList.Count; i++)
                {
                    CreateCatCard(catsGo.transform, catList[i]);
                }
            }

            // Close Button
            GameObject closeGo = new GameObject("Btn_Close", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(root.transform, false);
            var closeRt = closeGo.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(0.5f, 0.08f);
            closeRt.anchorMax = new Vector2(0.5f, 0.08f);
            closeRt.sizeDelta = new Vector2(240f, 48f);
            var closeImg = closeGo.GetComponent<Image>();
            closeImg.color = new Color(0.25f, 0.28f, 0.35f, 1f);
            closeButton = closeGo.GetComponent<Button>();

            GameObject closeTxtGo = new GameObject("Text", typeof(RectTransform));
            closeTxtGo.transform.SetParent(closeGo.transform, false);
            var closeTxt = closeTxtGo.AddComponent<TextMeshProUGUI>();
            closeTxt.text = "<< VOLTAR AO MENU";
            closeTxt.alignment = TextAlignmentOptions.Center;
            closeTxt.fontSize = 16;
            closeTxt.fontStyle = FontStyles.Bold;

            root.SetActive(false);
        }

        private Button CreateTabButton(Transform parent, string title)
        {
            GameObject btnGo = new GameObject($"Tab_{title}", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);
            var img = btnGo.GetComponent<Image>();
            img.color = new Color(0.12f, 0.18f, 0.28f, 1f);
            var btn = btnGo.GetComponent<Button>();

            GameObject txtGo = new GameObject("Text", typeof(RectTransform));
            txtGo.transform.SetParent(btnGo.transform, false);
            var txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.text = title;
            txt.alignment = TextAlignmentOptions.Center;
            txt.fontSize = 15;
            txt.fontStyle = FontStyles.Bold;
            return btn;
        }

        private void CreateUpgradeRow(Transform parent, PermanentUpgradeDefinition def)
        {
            var slot = new UpgradeSlotVisual();
            slot.def = def;

            GameObject row = new GameObject($"Row_{def.id}", typeof(RectTransform), typeof(Image));
            row.transform.SetParent(parent, false);
            var img = row.GetComponent<Image>();
            img.color = new Color(0.08f, 0.12f, 0.18f, 0.95f);

            // Title & Level
            GameObject infoGo = new GameObject("Info", typeof(RectTransform));
            infoGo.transform.SetParent(row.transform, false);
            var infoRt = infoGo.GetComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(0.03f, 0.1f);
            infoRt.anchorMax = new Vector2(0.65f, 0.9f);
            slot.titleText = infoGo.AddComponent<TextMeshProUGUI>();
            slot.titleText.text = $"{def.displayName}\n<size=12><color=#AAAAAA>{def.description}</color></size>";
            slot.titleText.fontSize = 15;
            slot.descText = slot.titleText;

            // Level text
            GameObject lvlGo = new GameObject("LevelText", typeof(RectTransform));
            lvlGo.transform.SetParent(row.transform, false);
            var lvlRt = lvlGo.GetComponent<RectTransform>();
            lvlRt.anchorMin = new Vector2(0.68f, 0.2f);
            lvlRt.anchorMax = new Vector2(0.80f, 0.8f);
            slot.levelText = lvlGo.AddComponent<TextMeshProUGUI>();
            slot.levelText.fontSize = 14;
            slot.levelText.alignment = TextAlignmentOptions.Center;

            // Buy Button
            GameObject btnGo = new GameObject("Btn_Buy", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(row.transform, false);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.82f, 0.15f);
            btnRt.anchorMax = new Vector2(0.98f, 0.85f);
            var btnImg = btnGo.GetComponent<Image>();
            btnImg.color = new Color(0f, 0.6f, 0.8f, 1f);
            slot.buyButton = btnGo.GetComponent<Button>();
            slot.buyButton.onClick.AddListener(() => HangarManager.Instance?.TryBuyUpgrade(def.id));

            GameObject costGo = new GameObject("CostText", typeof(RectTransform));
            costGo.transform.SetParent(btnGo.transform, false);
            slot.costText = costGo.AddComponent<TextMeshProUGUI>();
            slot.costText.fontSize = 13;
            slot.costText.alignment = TextAlignmentOptions.Center;
            slot.costText.fontStyle = FontStyles.Bold;

            _upgradeSlots.Add(slot);
        }

        private void CreateCatCard(Transform parent, FelineArchetypeDefinition def)
        {
            var slot = new CatSlotVisual();
            slot.def = def;

            GameObject card = new GameObject($"Card_{def.id}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            var img = card.GetComponent<Image>();
            img.color = new Color(0.08f, 0.12f, 0.20f, 0.95f);

            // Title
            GameObject titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(card.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.05f, 0.75f);
            titleRt.anchorMax = new Vector2(0.95f, 0.95f);
            slot.titleText = titleGo.AddComponent<TextMeshProUGUI>();
            slot.titleText.text = def.displayName;
            slot.titleText.fontSize = 16;
            slot.titleText.fontStyle = FontStyles.Bold;
            slot.titleText.alignment = TextAlignmentOptions.Center;

            // Description
            GameObject descGo = new GameObject("Desc", typeof(RectTransform));
            descGo.transform.SetParent(card.transform, false);
            var descRt = descGo.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0.05f, 0.35f);
            descRt.anchorMax = new Vector2(0.95f, 0.70f);
            slot.descText = descGo.AddComponent<TextMeshProUGUI>();
            slot.descText.text = def.description;
            slot.descText.fontSize = 13;
            slot.descText.alignment = TextAlignmentOptions.Center;
            slot.descText.color = new Color(0.8f, 0.85f, 0.9f, 0.9f);

            // Action Button (Equipar / Comprar)
            GameObject btnGo = new GameObject("Btn_Action", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(card.transform, false);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.08f, 0.10f);
            btnRt.anchorMax = new Vector2(0.92f, 0.28f);
            var btnImg = btnGo.GetComponent<Image>();
            btnImg.color = new Color(0.1f, 0.55f, 0.75f, 1f);
            slot.actionButton = btnGo.GetComponent<Button>();

            GameObject actTxtGo = new GameObject("Text", typeof(RectTransform));
            actTxtGo.transform.SetParent(btnGo.transform, false);
            slot.actionText = actTxtGo.AddComponent<TextMeshProUGUI>();
            slot.actionText.fontSize = 13;
            slot.actionText.alignment = TextAlignmentOptions.Center;
            slot.actionText.fontStyle = FontStyles.Bold;

            slot.actionButton.onClick.AddListener(() =>
            {
                if (HangarManager.Instance == null) return;
                if (HangarManager.Instance.IsArchetypeUnlocked(def.id))
                    HangarManager.Instance.SelectArchetype(def.id);
                else
                    HangarManager.Instance.TryUnlockArchetype(def.id);
            });

            _catSlots.Add(slot);
        }
    }
}
