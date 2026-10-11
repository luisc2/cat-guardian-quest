using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CatKeeper
{
    /// <summary>
    /// QuantumSurgeUI — Interface de Usuário tática do Quantum Surge.
    /// Exibe as 3 cartas sorteadas, custo progressivo, botão de Reroll e Pular.
    /// Estritamente Zero-GC com StringBuilder pré-alocado e animação com Time.unscaledDeltaTime.
    /// </summary>
    [DisallowMultipleComponent]
    public class QuantumSurgeUI : MonoBehaviour
    {
        public static QuantumSurgeUI Instance { get; private set; }

        [System.Serializable]
        public class CardSlotVisual
        {
            public GameObject root;
            public Image backgroundGlow;
            public Image iconImage;
            public TMP_Text titleText;
            public TMP_Text descriptionText;
            public TMP_Text rarityBadgeText;
            public Button buyButton;
            public TMP_Text priceText;

            [HideInInspector] public QuantumSurgeCardSO boundCard;
        }

        [Header("UI Root & Canvas")]
        [SerializeField] private GameObject surgeRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text headerTitleText;
        [SerializeField] private TMP_Text walletBalanceText;
        [SerializeField] private Button skipButton;
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollButtonText;

        [Header("Slots de Cartas")]
        [SerializeField] private CardSlotVisual[] cardSlots = new CardSlotVisual[3];

        // ── Pre-allocated Zero-GC StringBuffers ─────────────────────────────────
        private readonly StringBuilder _priceSb = new StringBuilder(32);
        private readonly StringBuilder _walletSb = new StringBuilder(48);
        private readonly StringBuilder _rerollSb = new StringBuilder(32);

        private Coroutine _fadeCoroutine;
        private int _currentPrice = 15;
        private int _currentRerollPrice = 10;
        private List<QuantumSurgeCardSO> _cachedCards = new List<QuantumSurgeCardSO>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoEnsurePresent()
        {
            if (FindFirstObjectByType<QuantumSurgeUI>() == null)
            {
                Canvas canvas = FindFirstObjectByType<Canvas>();
                if (canvas != null)
                {
                    GameObject go = new GameObject("QuantumSurgeUI", typeof(RectTransform), typeof(QuantumSurgeUI));
                    go.transform.SetParent(canvas.transform, false);
                }
            }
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
            QuantumSurgeManager.OnSurgeOpened += HandleSurgeOpened;
            QuantumSurgeManager.OnSurgeClosed += HandleSurgeClosed;
            QuantumSurgeManager.OnCardsRerolled += HandleCardsRerolled;
            InRunWallet.OnOrbsChanged += HandleOrbsChanged;

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(HandleSkipClicked);
                skipButton.onClick.AddListener(HandleSkipClicked);
            }

            if (rerollButton != null)
            {
                rerollButton.onClick.RemoveListener(HandleRerollClicked);
                rerollButton.onClick.AddListener(HandleRerollClicked);
            }
        }

        private void OnDisable()
        {
            QuantumSurgeManager.OnSurgeOpened -= HandleSurgeOpened;
            QuantumSurgeManager.OnSurgeClosed -= HandleSurgeClosed;
            QuantumSurgeManager.OnCardsRerolled -= HandleCardsRerolled;
            InRunWallet.OnOrbsChanged -= HandleOrbsChanged;

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(HandleSkipClicked);
            }

            if (rerollButton != null)
            {
                rerollButton.onClick.RemoveListener(HandleRerollClicked);
            }
        }

        private void Start()
        {
            if (surgeRoot != null) surgeRoot.SetActive(false);
        }

        private void HandleSurgeOpened(List<QuantumSurgeCardSO> cards, int price, int rerollCost)
        {
            _currentPrice = price;
            _currentRerollPrice = rerollCost;
            _cachedCards = cards;
            EnsureUIHierarchy();

            PopulateCards(cards);
            UpdateWalletDisplay();
            UpdateRerollButtonDisplay();

            if (surgeRoot != null) surgeRoot.SetActive(true);

            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeRoutine(1f, 0.20f));
        }

        private void HandleCardsRerolled()
        {
            CatKeeper.Core.MobileHaptics.TriggerLightImpact();
        }

        private void HandleSurgeClosed()
        {
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeRoutine(0f, 0.15f, () =>
            {
                if (surgeRoot != null) surgeRoot.SetActive(false);
            }));
        }

        private void HandleOrbsChanged(int newAmount)
        {
            if (surgeRoot != null && surgeRoot.activeInHierarchy)
            {
                UpdateWalletDisplay();
                RefreshCardButtonStates();
                UpdateRerollButtonDisplay();
            }
        }

        private void PopulateCards(List<QuantumSurgeCardSO> cards)
        {
            if (cardSlots == null || cardSlots.Length < 3) return;

            int walletOrbs = InRunWallet.Instance != null ? InRunWallet.Instance.CurrentOrbs : 0;
            bool canAfford = walletOrbs >= _currentPrice;

            for (int i = 0; i < 3; i++)
            {
                var slot = cardSlots[i];
                if (slot == null || slot.root == null) continue;

                if (i < cards.Count && cards[i] != null)
                {
                    slot.root.SetActive(true);
                    slot.boundCard = cards[i];

                    if (slot.titleText != null) slot.titleText.text = cards[i].Title;
                    if (slot.descriptionText != null) slot.descriptionText.text = cards[i].Description;

                    Color rarityColor = GetRarityColor(cards[i].Rarity);

                    if (slot.rarityBadgeText != null)
                    {
                        slot.rarityBadgeText.text = GetRarityLabel(cards[i].Rarity);
                        slot.rarityBadgeText.color = rarityColor;
                    }

                    if (slot.backgroundGlow != null)
                    {
                        slot.backgroundGlow.color = rarityColor;
                    }

                    if (slot.iconImage != null && cards[i].CardIcon != null)
                    {
                        slot.iconImage.sprite = cards[i].CardIcon;
                        slot.iconImage.enabled = true;
                    }

                    // Formatação de preço Zero-GC
                    _priceSb.Clear();
                    _priceSb.Append("COMPRAR (");
                    _priceSb.Append(_currentPrice);
                    _priceSb.Append(" ORBS)");

                    if (slot.priceText != null)
                    {
                        slot.priceText.text = _priceSb.ToString();
                        slot.priceText.color = canAfford ? Color.white : new Color(1f, 0.4f, 0.4f, 0.85f);
                    }

                    if (slot.buyButton != null)
                    {
                        slot.buyButton.interactable = canAfford;
                        int cardIndex = i;
                        slot.buyButton.onClick.RemoveAllListeners();
                        slot.buyButton.onClick.AddListener(() => OnCardSelected(cardIndex));
                    }
                }
                else
                {
                    slot.root.SetActive(false);
                }
            }
        }

        private void RefreshCardButtonStates()
        {
            int walletOrbs = InRunWallet.Instance != null ? InRunWallet.Instance.CurrentOrbs : 0;
            bool canAfford = walletOrbs >= _currentPrice;

            for (int i = 0; i < cardSlots.Length; i++)
            {
                var slot = cardSlots[i];
                if (slot == null || slot.buyButton == null) continue;

                slot.buyButton.interactable = canAfford;
                if (slot.priceText != null)
                {
                    slot.priceText.color = canAfford ? Color.white : new Color(1f, 0.4f, 0.4f, 0.85f);
                }
            }
        }

        private void UpdateWalletDisplay()
        {
            if (walletBalanceText == null) return;

            int walletOrbs = InRunWallet.Instance != null ? InRunWallet.Instance.CurrentOrbs : 0;
            _walletSb.Clear();
            _walletSb.Append("Orbs de Entropia: <color=#00FFFF>");
            _walletSb.Append(walletOrbs);
            _walletSb.Append("</color>");

            walletBalanceText.text = _walletSb.ToString();
        }

        private void UpdateRerollButtonDisplay()
        {
            if (rerollButton == null) return;

            int walletOrbs = InRunWallet.Instance != null ? InRunWallet.Instance.CurrentOrbs : 0;
            bool canAffordReroll = walletOrbs >= _currentRerollPrice;
            rerollButton.interactable = canAffordReroll;

            if (rerollButtonText != null)
            {
                _rerollSb.Clear();
                _rerollSb.Append("REROLL (");
                _rerollSb.Append(_currentRerollPrice);
                _rerollSb.Append(" ORBS)");
                rerollButtonText.text = _rerollSb.ToString();
                rerollButtonText.color = canAffordReroll ? Color.white : new Color(1f, 0.45f, 0.45f, 0.8f);
            }
        }

        private void OnCardSelected(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= cardSlots.Length) return;
            var slot = cardSlots[slotIndex];
            if (slot == null || slot.boundCard == null) return;

            QuantumSurgeManager.Instance?.BuyCard(slot.boundCard);
        }

        private void HandleRerollClicked()
        {
            QuantumSurgeManager.Instance?.RerollCards();
        }

        private void HandleSkipClicked()
        {
            QuantumSurgeManager.Instance?.SkipCardSelection();
        }

        private IEnumerator FadeRoutine(float targetAlpha, float duration, Action onComplete = null)
        {
            if (canvasGroup == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;

            // Uso de unscaledDeltaTime obrigatório pois Time.timeScale = 0f no pause
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / Mathf.Max(0.01f, duration));
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
            onComplete?.Invoke();
        }

        private string GetRarityLabel(CardRarity rarity)
        {
            return rarity switch
            {
                CardRarity.QuantumOverload => "QUANTUM OVERLOAD",
                CardRarity.Rare => "RARE",
                _ => "COMMON"
            };
        }

        private Color GetRarityColor(CardRarity rarity)
        {
            return rarity switch
            {
                CardRarity.QuantumOverload => new Color(1f, 0.05f, 0.55f, 1f), // Neon Magenta Quântico
                CardRarity.Rare => new Color(0.2f, 0.6f, 1f, 1f),             // Azul Cobalto
                _ => new Color(0.0f, 0.85f, 0.85f, 0.9f)                      // Ciano Quântico Padrão
            };
        }

        /// <summary>
        /// Gera a hierarquia visual caso não esteja configurada no Canvas da cena.
        /// </summary>
        private void EnsureUIHierarchy()
        {
            if (surgeRoot != null) return;

            Canvas canvas = GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            // Root Backdrop
            GameObject root = new GameObject("Surge_Root", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            root.transform.SetParent(canvas.transform, false);
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.sizeDelta = Vector2.zero;

            var bgImg = root.GetComponent<Image>();
            bgImg.color = new Color(0.02f, 0.04f, 0.08f, 0.95f);

            canvasGroup = root.GetComponent<CanvasGroup>();
            surgeRoot = root;

            // Header Container
            GameObject header = new GameObject("Header", typeof(RectTransform));
            header.transform.SetParent(root.transform, false);
            var headerRt = header.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0.5f, 0.90f);
            headerRt.anchorMax = new Vector2(0.5f, 0.90f);
            headerRt.sizeDelta = new Vector2(700f, 60f);

            var title = header.AddComponent<TextMeshProUGUI>();
            title.text = ">> QUANTUM SURGE // UPGRADES TATICOS";
            title.alignment = TextAlignmentOptions.Center;
            title.fontSize = 28;
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.2f, 0.9f, 1f, 1f);
            headerTitleText = title;

            // Wallet Display Text
            GameObject wallet = new GameObject("WalletText", typeof(RectTransform));
            wallet.transform.SetParent(root.transform, false);
            var walletRt = wallet.GetComponent<RectTransform>();
            walletRt.anchorMin = new Vector2(0.5f, 0.83f);
            walletRt.anchorMax = new Vector2(0.5f, 0.83f);
            walletRt.sizeDelta = new Vector2(400f, 35f);

            var walletTmp = wallet.AddComponent<TextMeshProUGUI>();
            walletTmp.alignment = TextAlignmentOptions.Center;
            walletTmp.fontSize = 20;
            walletBalanceText = walletTmp;

            // Cards Container
            GameObject cardsContainer = new GameObject("CardsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            cardsContainer.transform.SetParent(root.transform, false);
            var cardsRt = cardsContainer.GetComponent<RectTransform>();
            cardsRt.anchorMin = new Vector2(0.5f, 0.50f);
            cardsRt.anchorMax = new Vector2(0.5f, 0.50f);
            cardsRt.sizeDelta = new Vector2(880f, 330f);

            var hGroup = cardsContainer.GetComponent<HorizontalLayoutGroup>();
            hGroup.spacing = 25f;
            hGroup.childAlignment = TextAnchor.MiddleCenter;
            hGroup.childControlWidth = true;
            hGroup.childControlHeight = true;

            cardSlots = new CardSlotVisual[3];
            for (int i = 0; i < 3; i++)
            {
                cardSlots[i] = CreateCardSlotUI(cardsContainer.transform, i);
            }

            // Bottom Buttons Container
            GameObject bottomBar = new GameObject("BottomBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            bottomBar.transform.SetParent(root.transform, false);
            var bottomRt = bottomBar.GetComponent<RectTransform>();
            bottomRt.anchorMin = new Vector2(0.5f, 0.14f);
            bottomRt.anchorMax = new Vector2(0.5f, 0.14f);
            bottomRt.sizeDelta = new Vector2(600f, 52f);

            var bottomGroup = bottomBar.GetComponent<HorizontalLayoutGroup>();
            bottomGroup.spacing = 20f;
            bottomGroup.childAlignment = TextAnchor.MiddleCenter;
            bottomGroup.childControlWidth = true;
            bottomGroup.childControlHeight = true;

            // Reroll Button
            GameObject rerollGo = new GameObject("Btn_Reroll", typeof(RectTransform), typeof(Image), typeof(Button));
            rerollGo.transform.SetParent(bottomBar.transform, false);
            var rerollImg = rerollGo.GetComponent<Image>();
            rerollImg.color = new Color(0.18f, 0.22f, 0.32f, 0.95f);
            rerollButton = rerollGo.GetComponent<Button>();

            GameObject rerollTextGo = new GameObject("Text", typeof(RectTransform));
            rerollTextGo.transform.SetParent(rerollGo.transform, false);
            var rerollTmp = rerollTextGo.AddComponent<TextMeshProUGUI>();
            rerollTmp.text = "REROLL (10 ORBS)";
            rerollTmp.fontSize = 16;
            rerollTmp.fontStyle = FontStyles.Bold;
            rerollTmp.alignment = TextAlignmentOptions.Center;
            rerollTmp.color = Color.white;
            rerollButtonText = rerollTmp;

            // Skip Button
            GameObject skipGo = new GameObject("Btn_Skip", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(bottomBar.transform, false);
            var skipImg = skipGo.GetComponent<Image>();
            skipImg.color = new Color(0.28f, 0.25f, 0.32f, 0.95f);
            skipButton = skipGo.GetComponent<Button>();

            GameObject skipTextGo = new GameObject("Text", typeof(RectTransform));
            skipTextGo.transform.SetParent(skipGo.transform, false);
            var skipTextTmp = skipTextGo.AddComponent<TextMeshProUGUI>();
            skipTextTmp.text = "PULAR E GUARDAR ORBS >>";
            skipTextTmp.fontSize = 16;
            skipTextTmp.fontStyle = FontStyles.Bold;
            skipTextTmp.alignment = TextAlignmentOptions.Center;
            skipTextTmp.color = Color.white;

            root.SetActive(false);
        }

        private CardSlotVisual CreateCardSlotUI(Transform parent, int index)
        {
            var slot = new CardSlotVisual();

            GameObject cardGo = new GameObject($"CardSlot_{index}", typeof(RectTransform), typeof(Image));
            cardGo.transform.SetParent(parent, false);
            var cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(260f, 320f);

            var cardBg = cardGo.GetComponent<Image>();
            cardBg.color = new Color(0.06f, 0.10f, 0.16f, 0.95f);
            slot.root = cardGo;

            // Rarity Badge
            GameObject badgeGo = new GameObject("Badge", typeof(RectTransform));
            badgeGo.transform.SetParent(cardGo.transform, false);
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 0.90f);
            badgeRt.anchorMax = new Vector2(0.5f, 0.90f);
            badgeRt.sizeDelta = new Vector2(210f, 25f);
            slot.rarityBadgeText = badgeGo.AddComponent<TextMeshProUGUI>();
            slot.rarityBadgeText.fontSize = 12;
            slot.rarityBadgeText.fontStyle = FontStyles.Bold;
            slot.rarityBadgeText.alignment = TextAlignmentOptions.Center;

            // Title
            GameObject titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(cardGo.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.74f);
            titleRt.anchorMax = new Vector2(0.5f, 0.74f);
            titleRt.sizeDelta = new Vector2(230f, 40f);
            slot.titleText = titleGo.AddComponent<TextMeshProUGUI>();
            slot.titleText.fontSize = 17;
            slot.titleText.fontStyle = FontStyles.Bold;
            slot.titleText.alignment = TextAlignmentOptions.Center;
            slot.titleText.color = Color.white;

            // Description
            GameObject descGo = new GameObject("Desc", typeof(RectTransform));
            descGo.transform.SetParent(cardGo.transform, false);
            var descRt = descGo.GetComponent<RectTransform>();
            descRt.anchorMin = new Vector2(0.5f, 0.44f);
            descRt.anchorMax = new Vector2(0.5f, 0.44f);
            descRt.sizeDelta = new Vector2(230f, 75f);
            slot.descriptionText = descGo.AddComponent<TextMeshProUGUI>();
            slot.descriptionText.fontSize = 13;
            slot.descriptionText.alignment = TextAlignmentOptions.Center;
            slot.descriptionText.color = new Color(0.8f, 0.85f, 0.9f, 0.9f);

            // Buy Button
            GameObject btnGo = new GameObject("Btn_Buy", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(cardGo.transform, false);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.14f);
            btnRt.anchorMax = new Vector2(0.5f, 0.14f);
            btnRt.sizeDelta = new Vector2(220f, 46f);

            var btnImg = btnGo.GetComponent<Image>();
            btnImg.color = new Color(0.1f, 0.55f, 0.8f, 1f);
            slot.buyButton = btnGo.GetComponent<Button>();

            GameObject priceGo = new GameObject("PriceText", typeof(RectTransform));
            priceGo.transform.SetParent(btnGo.transform, false);
            slot.priceText = priceGo.AddComponent<TextMeshProUGUI>();
            slot.priceText.fontSize = 15;
            slot.priceText.fontStyle = FontStyles.Bold;
            slot.priceText.alignment = TextAlignmentOptions.Center;
            slot.priceText.color = Color.white;

            return slot;
        }
    }
}
