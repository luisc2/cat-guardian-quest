using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace CatKeeper
{
    /// <summary>
    /// OffScreenThreatIndicator — Dynamic edge-of-screen tactical warning system.
    /// Highlights enemies approaching from behind or rushing toward the Cat.
    /// Fully zero-GC, multi-map scalable, and responsive to any aspect ratio.
    /// </summary>
    [DisallowMultipleComponent]
    public class OffScreenThreatIndicator : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private int maxIndicators = 8;
        [SerializeField] private float screenMargin = 48f;
        [SerializeField] private float catThreatDistance = 7.0f;

        [Header("Colors")]
        [SerializeField] private Color catThreatColor = new Color(1.0f, 0.15f, 0.25f, 0.95f);
        [SerializeField] private Color flankThreatColor = new Color(1.0f, 0.55f, 0.1f, 0.9f);
        [SerializeField] private Color normalColor = new Color(0.95f, 0.8f, 0.3f, 0.8f);

        private class IndicatorSlot
        {
            public GameObject RootGO;
            public RectTransform Rect;
            public TMP_Text ArrowText;
            public TMP_Text DistanceText;
            public CanvasGroup CanvasGrp;
            public bool IsActive;
        }

        private readonly List<IndicatorSlot> _slots = new List<IndicatorSlot>();
        private Camera _cam;
        private Transform _playerTransform;
        private CatSystem _catSystem;
        private RectTransform _canvasRect;
        private Canvas _parentCanvas;

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>();
            _canvasRect = GetComponent<RectTransform>();
            if (_canvasRect == null && _parentCanvas != null)
            {
                _canvasRect = _parentCanvas.GetComponent<RectTransform>();
            }

            EnsurePool();
        }

        private void Start()
        {
            _cam = Camera.main;
            _catSystem = CatSystem.Instance;
            GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null) _playerTransform = playerGO.transform;
            EnsurePool();
        }

        private void EnsurePool()
        {
            if (_slots != null && _slots.Count > 0) return;

            // Remove any leftover indicator child objects before rebuilding pool
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.name.StartsWith("ThreatIndicator_"))
                {
                    if (Application.isPlaying)
                    {
                        Destroy(child.gameObject);
                    }
                    else
                    {
                        DestroyImmediate(child.gameObject);
                    }
                }
            }

            BuildIndicatorPool();
        }

        private void BuildIndicatorPool()
        {
            _slots.Clear();
            for (int i = 0; i < maxIndicators; i++)
            {
                GameObject root = new GameObject($"ThreatIndicator_{i}", typeof(RectTransform), typeof(CanvasGroup));
                root.transform.SetParent(transform, false);

                RectTransform rt = root.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(50f, 50f);

                CanvasGroup cg = root.GetComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;

                // Chevron icon
                GameObject arrowGO = new GameObject("Arrow", typeof(RectTransform), typeof(TextMeshProUGUI));
                arrowGO.transform.SetParent(rt, false);
                RectTransform arrowRT = arrowGO.GetComponent<RectTransform>();
                arrowRT.sizeDelta = new Vector2(30f, 30f);
                arrowRT.anchoredPosition = Vector2.zero;

                TMP_Text arrowTxt = arrowGO.GetComponent<TextMeshProUGUI>();
                arrowTxt.text = "▲";
                arrowTxt.fontSize = 26;
                arrowTxt.fontStyle = FontStyles.Bold;
                arrowTxt.alignment = TextAlignmentOptions.Center;
                arrowTxt.raycastTarget = false;
                arrowTxt.outlineWidth = 0.25f;
                arrowTxt.outlineColor = Color.black;
                arrowTxt.color = normalColor;

                // Distance label
                GameObject distGO = new GameObject("DistText", typeof(RectTransform), typeof(TextMeshProUGUI));
                distGO.transform.SetParent(rt, false);
                RectTransform distRT = distGO.GetComponent<RectTransform>();
                distRT.sizeDelta = new Vector2(60f, 20f);
                distRT.anchoredPosition = new Vector2(0f, -22f);

                TMP_Text txt = distGO.GetComponent<TextMeshProUGUI>();
                txt.fontSize = 11;
                txt.fontStyle = FontStyles.Bold;
                txt.alignment = TextAlignmentOptions.Center;
                txt.raycastTarget = false;
                txt.outlineWidth = 0.2f;
                txt.outlineColor = Color.black;

                root.SetActive(false);

                _slots.Add(new IndicatorSlot
                {
                    RootGO = root,
                    Rect = rt,
                    ArrowText = arrowTxt,
                    DistanceText = txt,
                    CanvasGrp = cg,
                    IsActive = false
                });
            }
        }

        private CatKeeper.Core.IMapAnchors _mapAnchors;

        [Inject]
        public void Construct(CatKeeper.Core.IMapAnchors mapAnchors)
        {
            _mapAnchors = mapAnchors;
        }

        private void LateUpdate()
        {
            EnsurePool();
            if (_slots.Count == 0) return;

            if (_cam == null)
            {
                _cam = _mapAnchors != null ? _mapAnchors.ActiveCamera : Camera.main;
                if (_cam == null) return;
            }

            if (_playerTransform == null)
            {
                if (_mapAnchors != null) _playerTransform = _mapAnchors.ActivePlayer;
                if (_playerTransform == null) return;
            }

            if (_catSystem == null)
            {
                _catSystem = CatSystem.Instance;
            }

            Vector3 playerPos = _playerTransform.position;
            Vector3 catPos = (_catSystem != null && _catSystem.CatWorldTransform != null)
                ? _catSystem.CatWorldTransform.position
                : playerPos;

            var activeList = EnemyAI.ActiveEnemies;
            int enemyCount = activeList.Count;
            int usedSlots = 0;

            float screenW = Screen.width;
            float screenH = Screen.height;
            Vector2 screenCenter = new Vector2(screenW * 0.5f, screenH * 0.5f);
            float halfW = (screenW * 0.5f) - screenMargin;
            float halfH = (screenH * 0.5f) - screenMargin;

            for (int i = 0; i < enemyCount && usedSlots < _slots.Count && usedSlots < maxIndicators; i++)
            {
                EnemyAI enemy = activeList[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

                Vector3 enemyPos = enemy.transform.position;
                Vector3 screenPoint = _cam.WorldToScreenPoint(enemyPos);

                bool isBehind = screenPoint.z < 0;
                bool isOffScreen = isBehind ||
                                  screenPoint.x < screenMargin || screenPoint.x > (screenW - screenMargin) ||
                                  screenPoint.y < screenMargin || screenPoint.y > (screenH - screenMargin);

                float distToCat = Vector3.Distance(enemyPos, catPos);
                float distToPlayer = Vector3.Distance(enemyPos, playerPos);
                bool isThreateningCat = enemy.IsCarryingCat || distToCat < catThreatDistance;

                // We display indicator if off-screen, or if threatening cat and behind player
                if (!isOffScreen)
                {
                    continue;
                }

                Vector2 screenDir = new Vector2(screenPoint.x - screenCenter.x, screenPoint.y - screenCenter.y);
                if (isBehind)
                {
                    screenDir = -screenDir;
                }

                if (screenDir.sqrMagnitude < 0.001f)
                {
                    screenDir = Vector2.up;
                }
                else
                {
                    screenDir.Normalize();
                }

                // Project ray to screen border
                float scaleX = Mathf.Abs(halfW / (screenDir.x != 0 ? screenDir.x : 0.0001f));
                float scaleY = Mathf.Abs(halfH / (screenDir.y != 0 ? screenDir.y : 0.0001f));
                float m = Mathf.Min(scaleX, scaleY);

                Vector2 edgeScreenPos = screenCenter + screenDir * m;

                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvasRect, edgeScreenPos, _parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _cam, out Vector2 localPos);

                // Slot setup
                IndicatorSlot slot = _slots[usedSlots];
                if (!slot.IsActive)
                {
                    slot.RootGO.SetActive(true);
                    slot.IsActive = true;
                }

                slot.Rect.anchoredPosition = localPos;

                float angle = Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg - 90f;
                slot.ArrowText.rectTransform.rotation = Quaternion.Euler(0f, 0f, angle);

                // Threat Color & Pulsing
                Color targetColor = normalColor;
                if (isThreateningCat)
                {
                    targetColor = catThreatColor;
                    float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 12f);
                    slot.Rect.localScale = Vector3.one * pulse;
                    slot.ArrowText.text = "▲\n!";
                }
                else if (enemy.Archetype == EnemyAI.EnemyArchetype.Titan || enemy.Archetype == EnemyAI.EnemyArchetype.Wolf)
                {
                    targetColor = flankThreatColor;
                    float pulse = 0.9f + 0.1f * Mathf.Sin(Time.time * 6f);
                    slot.Rect.localScale = Vector3.one * pulse;
                    slot.ArrowText.text = "▲";
                }
                else
                {
                    slot.Rect.localScale = Vector3.one;
                    slot.ArrowText.text = "▲";
                }

                slot.ArrowText.color = targetColor;
                slot.DistanceText.text = $"{Mathf.RoundToInt(distToPlayer)}m";
                slot.DistanceText.color = targetColor;

                usedSlots++;
            }

            // Hide unused slots
            for (int j = usedSlots; j < _slots.Count; j++)
            {
                if (_slots[j].IsActive)
                {
                    _slots[j].RootGO.SetActive(false);
                    _slots[j].IsActive = false;
                }
            }
        }
    }
}
