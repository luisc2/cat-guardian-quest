using UnityEngine;
using System;
using System.Collections;
using CatKeeper.Core;
using CatKeeper.Player;

namespace CatKeeper
{
    /// <summary>
    /// CatSystem — Quantum Synergy & Multi-Map Edition
    /// Controls cat state, stability, rescue logic, and the Quantum Pedestal Magnetic Pulse.
    /// Emits static OnCatStateChanged for decoupled Event-Driven architecture.
    /// </summary>
    [DisallowMultipleComponent]
    public class CatSystem : MonoBehaviour, ICatSystem
    {
        // ─── Singleton ────────────────────────────────────────────────────────
        public static CatSystem Instance { get; private set; }

        // ─── Global Events ────────────────────────────────────────────────────
        public static event Action<float> OnAnchorDamaged;
        public static event Action OnRealityCollapsed;
        public static event Action<float> OnCameraShakeRequested;
        public static void RequestCameraShake(float intensity) => OnCameraShakeRequested?.Invoke(intensity);

        public static event Action<CatState> OnCatStateChanged;
        public static event Action<Vector3> OnPedestalPulseTriggered;

        [field: Header("Stability System")]
        [field: SerializeField] public float MaxStability { get; private set; } = 100f;
        public float CurrentStability { get; private set; } = 100f;
        public event Action<float> OnStabilityChanged;

        // ─── State ────────────────────────────────────────────────────────────
        public enum CatState { Held, Dropped, Captured }
        public CatState State { get; private set; } = CatState.Dropped;

        public bool IsHeld => State == CatState.Held;
        public bool IsCarryingCat => State == CatState.Held;

        public Transform CatWorldTransform => (_worldInstance != null && _worldInstance.activeInHierarchy) ? _worldInstance.transform : null;

        public event Action OnAlert;

        [Header("Quantum Archetype & Containment Links")]
        [SerializeField] private CatArchetypeSO currentArchetype;
        public CatArchetypeSO CurrentArchetype => currentArchetype;

        public int CurrentContainmentLinks { get; private set; } = 3;
        public int MaxContainmentLinks => currentArchetype != null ? currentArchetype.MaxContainmentLinks : 3;

        private float _damageAccumulator;
        private float _lastDamageTime = -999f;
        private float _linkRegenTimer;
        private PlayerController _boundPlayer;

        [Header("Prefabs & UI")]
        [SerializeField] private GameObject catWorldPrefab;
        [SerializeField] private GameObject catHeldUI;

        public Transform PedestalAnchor => pedestalAnchor;

        [Header("Starting Cat in Scene")]
        [Tooltip("Drag temp cat body from hierarchy here if already present.")]
        [SerializeField] private GameObject startingCatInScene;
        [Tooltip("Anchor for pedestal. If null, finds by tag 'Pedestal' or name.")]
        [SerializeField] private Transform pedestalAnchor;
        [Tooltip("If true, starts directly held in player arms.")]
        [SerializeField] private bool startInPlayerArms = false;

        [Header("Quantum Pedestal Synergy")]
        [Tooltip("Interval between automatic magnetic pulses while cat rests on pedestal.")]
        [SerializeField] private float pedestalPulseInterval = 6.0f;
        [Tooltip("Radius around pedestal within which drops are pulled.")]
        [SerializeField] private float pedestalPulseRadius = 16.0f;
        [Tooltip("Homing speed of pulled drops toward pedestal.")]
        [SerializeField] private float pedestalPullSpeed = 14.0f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip droppedMeow;
        [SerializeField] private AudioClip capturedMeow;

        [Header("Feedback")]
        [SerializeField] private float captureShakeIntensity = 0.8f;

        private GameObject _worldInstance;
        private Vector3 _initialPos;
        private Quaternion _initialRot;
        private bool _isCatLost = false;
        private Coroutine _pedestalPulseCoroutine;

        private void Awake()
        {
            Instance = this;

            if (MaxStability <= 0) MaxStability = 100f;
            MaxStability += HangarManager.PermanentMaxStabilityBonus;
            if (CurrentStability <= 0) CurrentStability = MaxStability;

            if (pedestalAnchor == null)
            {
                GameObject pedestal = GameObject.Find("Pedestal");
                if (pedestal == null)
                {
                    try
                    {
                        pedestal = GameObject.FindWithTag("Pedestal");
                    }
                    catch (UnityException) { }
                }

                if (pedestal != null) pedestalAnchor = pedestal.transform;
            }

            if (startingCatInScene != null)
            {
                _worldInstance = startingCatInScene;
                _initialPos = startingCatInScene.transform.position;
                _initialRot = startingCatInScene.transform.rotation;
            }
            else if (pedestalAnchor != null)
            {
                _initialPos = pedestalAnchor.position + Vector3.up * 0.7f;
                _initialRot = pedestalAnchor.rotation;
            }
            else
            {
                _initialPos = transform.position + Vector3.up * 0.7f;
                _initialRot = transform.rotation;
            }
        }

        private void OnEnable()
        {
            PlayerHealthAndDropController.OnForceDropCat += HandleForceDrop;
        }

        private void OnDisable()
        {
            PlayerHealthAndDropController.OnForceDropCat -= HandleForceDrop;
            StopPedestalPulse();
        }

        private void HandleForceDrop(Vector3 direction, float force)
        {
            if (!IsCarryingCat) return;

            if (_boundPlayer != null)
            {
                _boundPlayer.DropCat();
            }

            Vector3 ejectPos = transform.position;
            if (_boundPlayer != null) ejectPos = _boundPlayer.transform.position;

            Vector3 dropTarget = ejectPos + direction * force;
            DropCat(ejectPos, direction);

            if (_worldInstance != null && _worldInstance.TryGetComponent<CatAnchorVisualController>(out var catVis))
            {
                catVis.DropOnGround(dropTarget, direction);
            }

            if (CameraFeedbackController.Instance != null)
            {
                CameraFeedbackController.Instance.Shake(0.35f, 0.25f);
            }

            CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();
            Debug.Log("<color=red>[CatSystem]</color> IMPACT FORCED CAT DROP! Anchor ejected from carrier hands.");
        }

        private void OnDestroy()
        {
            StopPedestalPulse();
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            ResetCatToPedestal();
            CurrentContainmentLinks = MaxContainmentLinks;
            GameEvents.RaiseStabilityChanged(CurrentStability, MaxStability);
            GameEvents.RaiseContainmentLinksChanged(CurrentContainmentLinks, MaxContainmentLinks);
        }

        private void Update()
        {
            if (State == CatState.Held)
            {
                if (_boundPlayer == null)
                    _boundPlayer = FindAnyObjectByType<PlayerController>();

                // Passive stability drain while held
                float baseDrain = currentArchetype != null ? currentArchetype.StabilityDrainPerSecond : 0.5f;
                float drainRate = baseDrain * Mathf.Max(0.15f, 1f - QuantumSurgeManager.VacuumStabilityDrainReduction);
                if (drainRate > 0f)
                {
                    DrainPassiveStability(drainRate * Time.deltaTime);
                }

                // Passive strategy tick
                if (currentArchetype != null && currentArchetype.PassiveBehavior != null)
                {
                    currentArchetype.PassiveBehavior.OnTick(Time.deltaTime, _boundPlayer, this);
                }

                // Containment links natural recovery
                float regenDelay = currentArchetype != null ? currentArchetype.LinkRegenDelay : 4.0f;
                float regenRate = currentArchetype != null ? currentArchetype.LinkRegenRate : 3.0f;

                if (CurrentContainmentLinks < MaxContainmentLinks && Time.time >= _lastDamageTime + regenDelay)
                {
                    _linkRegenTimer += Time.deltaTime;
                    if (_linkRegenTimer >= regenRate)
                    {
                        _linkRegenTimer = 0f;
                        CurrentContainmentLinks++;
                        GameEvents.RaiseContainmentLinksChanged(CurrentContainmentLinks, MaxContainmentLinks);
                        CatKeeper.Core.MobileHaptics.TriggerLightImpact();
                        Debug.Log($"<color=cyan>[CatSystem]</color> Containment Link Restored ({CurrentContainmentLinks}/{MaxContainmentLinks})");
                    }
                }
            }
        }

        public void SetArchetype(CatArchetypeSO newArchetype)
        {
            if (currentArchetype == newArchetype) return;

            if (State == CatState.Held && currentArchetype != null && currentArchetype.PassiveBehavior != null)
            {
                currentArchetype.PassiveBehavior.OnDetached(_boundPlayer, this);
            }

            currentArchetype = newArchetype;

            if (State == CatState.Held && currentArchetype != null && currentArchetype.PassiveBehavior != null)
            {
                currentArchetype.PassiveBehavior.OnAttached(_boundPlayer, this);
            }

            CurrentContainmentLinks = MaxContainmentLinks;
            GameEvents.RaiseContainmentLinksChanged(CurrentContainmentLinks, MaxContainmentLinks);
        }

        public void ActivateTemporalAegis(float duration)
        {
            if (PlayerBuffManager.Instance != null)
            {
                PlayerBuffManager.Instance.ApplyTemporalAegis(duration);
            }
            TemporalAegisShieldVFX.Instance?.ActivateShield();
        }

        public void RestoreStability(float amount)
        {
            if (amount < 0f && PlayerBuffManager.Instance != null && PlayerBuffManager.Instance.TryConsumeAegisHit())
            {
                TemporalAegisShieldVFX.Instance?.TriggerDeflectFeedback();
                OnCameraShakeRequested?.Invoke(0.2f);
                Debug.Log("<color=green>[CatSystem]</color> Dano na estabilidade bloqueado pelo Temporal Aegis!");
                return;
            }

            CurrentStability = Mathf.Clamp(CurrentStability + amount, 0, MaxStability);
            OnStabilityChanged?.Invoke(CurrentStability);
            GameEvents.RaiseStabilityChanged(CurrentStability, MaxStability);

            // Only fire OnAnchorDamaged on actual hostile damage impacts (not heals or passive drain)
            if (amount < 0f)
            {
                OnAnchorDamaged?.Invoke(CurrentStability / MaxStability);

                if (CurrentStability <= MaxStability * 0.20f)
                {
                    CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();
                }
            }

            if (CurrentStability <= 0) CatLost();
        }

        public void TakeStabilityDamage(float amount)
        {
            RestoreStability(-Mathf.Abs(amount));
        }

        public void DrainPassiveStability(float amount)
        {
            if (amount <= 0f) return;
            CurrentStability = Mathf.Clamp(CurrentStability - amount, 0, MaxStability);
            OnStabilityChanged?.Invoke(CurrentStability);
            GameEvents.RaiseStabilityChanged(CurrentStability, MaxStability);

            if (CurrentStability <= 0) CatLost();
        }

        public void ExpandMaxStability(float amount)
        {
            MaxStability += amount;
            CurrentStability = Mathf.Min(CurrentStability + amount, MaxStability);
            OnStabilityChanged?.Invoke(CurrentStability);
            GameEvents.RaiseStabilityChanged(CurrentStability, MaxStability);
            Debug.Log($"<color=cyan>[CatSystem]</color> Max Stability expanded to {MaxStability:F0} HP!");
        }

        public void CaptureCat(EnemyAI enemy)
        {
            if (State == CatState.Captured) return;

            if (PlayerBuffManager.Instance != null && PlayerBuffManager.Instance.IsAegisShieldActive)
            {
                PlayerBuffManager.Instance.TryConsumeAegisHit();
                TemporalAegisShieldVFX.Instance?.TriggerDeflectFeedback();
                if (enemy != null) enemy.ApplyStun(2.0f);
                OnCameraShakeRequested?.Invoke(0.3f);
                Debug.Log("<color=green>[CatSystem]</color> Tentativa de sequestro do gato repelida pelo Escudo Aegis!");
                return;
            }

            if (_worldInstance != null) _worldInstance.SetActive(false);
            if (catHeldUI != null) catHeldUI.SetActive(false);

            if (currentArchetype != null && currentArchetype.PassiveBehavior != null)
            {
                currentArchetype.PassiveBehavior.OnDetached(_boundPlayer, this);
            }

            SetState(CatState.Captured);
            RestoreStability(-20f);

            CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();
            OnCameraShakeRequested?.Invoke(captureShakeIntensity);
        }

        public void DropCat(Vector3 fromPosition, Vector3 direction)
        {
            if (State == CatState.Dropped) return;

            Vector3 spawnPos = fromPosition + direction * 1.2f;

            if (_worldInstance != null)
            {
                if (_worldInstance.TryGetComponent<CatAnchorVisualController>(out var catVis))
                {
                    catVis.DropOnGround(spawnPos, direction);
                }
                else
                {
                    _worldInstance.transform.position = spawnPos;
                    _worldInstance.SetActive(true);
                }
            }
            else if (catWorldPrefab != null)
            {
                _worldInstance = Instantiate(catWorldPrefab, spawnPos, Quaternion.identity);
                if (_worldInstance.TryGetComponent<CatAnchorVisualController>(out var newCatVis))
                {
                    newCatVis.DropOnGround(spawnPos, direction);
                }
            }

            if (catHeldUI != null) catHeldUI.SetActive(false);

            if (currentArchetype != null && currentArchetype.PassiveBehavior != null)
            {
                currentArchetype.PassiveBehavior.OnDetached(_boundPlayer, this);
            }

            SetState(CatState.Dropped);
        }

        public void PickUpCat()
        {
            if (State != CatState.Dropped) return;

            if (_boundPlayer == null) _boundPlayer = FindAnyObjectByType<PlayerController>();

            if (_worldInstance != null) 
            {
                if (_worldInstance.TryGetComponent<CatAnchorVisualController>(out var catVis))
                {
                    Transform socket = null; // Can be linked via PlayerController if needed later
                    catVis.PickUpByPlayer(socket);
                }
                _worldInstance.SetActive(false);
            }
            if (catHeldUI != null) catHeldUI.SetActive(true);

            CurrentContainmentLinks = MaxContainmentLinks;
            _damageAccumulator = 0f;
            _lastDamageTime = Time.time;
            GameEvents.RaiseContainmentLinksChanged(CurrentContainmentLinks, MaxContainmentLinks);

            if (currentArchetype != null && currentArchetype.PassiveBehavior != null)
            {
                currentArchetype.PassiveBehavior.OnAttached(_boundPlayer, this);
            }

            SetState(CatState.Held);
        }

        public void NotifyPlayerDamaged(ref float damageAmount)
        {
            if (State != CatState.Held) return;

            if (_boundPlayer == null)
                _boundPlayer = FindAnyObjectByType<PlayerController>();

            // 1. Passive Behavior Absorptions (e.g. Bastet Kinetic Barrier)
            if (currentArchetype != null && currentArchetype.PassiveBehavior != null)
            {
                currentArchetype.PassiveBehavior.OnPlayerDamaged(ref damageAmount, _boundPlayer, this);
            }

            // 2. Containment Links Strain
            _lastDamageTime = Time.time;
            _linkRegenTimer = 0f;

            float damagePerLink = currentArchetype != null ? currentArchetype.DamagePerContainmentLink : 15f;
            _damageAccumulator += damageAmount;

            while (_damageAccumulator >= damagePerLink && CurrentContainmentLinks > 0)
            {
                _damageAccumulator -= damagePerLink;
                CurrentContainmentLinks--;
                GameEvents.RaiseContainmentLinksChanged(CurrentContainmentLinks, MaxContainmentLinks);
                GameEvents.RaiseCameraShakeRequested(0.35f, 0.15f);
                CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
                Debug.LogWarning($"<color=orange>[CatSystem]</color> Containment Link Severed! ({CurrentContainmentLinks}/{MaxContainmentLinks})");
            }

            if (CurrentContainmentLinks <= 0)
            {
                EjectCat();
            }
        }

        public void NotifyEnemyKilled(Vector3 enemyPosition)
        {
            if (State == CatState.Held && currentArchetype != null && currentArchetype.PassiveBehavior != null)
            {
                currentArchetype.PassiveBehavior.OnEnemyKilled(enemyPosition, this);
            }
        }

        public void EjectCat()
        {
            if (State != CatState.Held) return;

            Debug.LogWarning("<color=red>[CatSystem]</color> All Containment Links collapsed! Quantum Cat Ejected!");
            GameEvents.RaiseCameraShakeRequested(0.85f, 0.35f);
            CatKeeper.Core.MobileHaptics.TriggerHeavyWarning();

            Vector3 ejectPos = transform.position;
            Vector3 ejectDir = transform.forward;

            if (_boundPlayer != null)
            {
                ejectPos = _boundPlayer.transform.position;
                ejectDir = _boundPlayer.transform.forward;
                _boundPlayer.DropCat();
            }
            else
            {
                DropCat(ejectPos, ejectDir);
            }

            if (_worldInstance != null && _worldInstance.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = false;
                Vector3 launchForce = (ejectDir * 4.5f) + (Vector3.up * 4.2f);
                rb.AddForce(launchForce, ForceMode.Impulse);
            }

            GameEvents.RaiseCatEjected(ejectPos);
        }

        public Transform GetWorldCatTransform()
        {
            return _worldInstance != null ? _worldInstance.transform : transform;
        }

        public void OnTossStarted(Vector3 startPos)
        {
            if (catHeldUI != null) catHeldUI.SetActive(false);

            if (_boundPlayer != null)
            {
                _boundPlayer.DropCat(); // syncs player visual arms
            }

            if (_worldInstance != null)
            {
                if (_worldInstance.TryGetComponent<CatAnchorVisualController>(out var catVis))
                {
                    catVis.DropOnGround(startPos + Vector3.up * 0.8f, Vector3.forward);
                }
                else
                {
                    _worldInstance.transform.position = startPos + Vector3.up * 0.8f;
                    _worldInstance.SetActive(true);
                }
                
                if (_worldInstance.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.isKinematic = true;
                    rb.linearVelocity = Vector3.zero;
                }
            }

            if (currentArchetype != null && currentArchetype.PassiveBehavior != null)
            {
                currentArchetype.PassiveBehavior.OnDetached(_boundPlayer, this);
            }

            SetState(CatState.Dropped);
            Debug.Log("<color=cyan>[CatSystem]</color> Quantum Toss started!");
        }

        public void OnTossCompleted(Vector3 landingPoint)
        {
            // 1. Verifica se aterrissou diretamente em um Pedestal
            var pedestals = FindObjectsByType<PedestalAnchor>(FindObjectsSortMode.None);
            if (pedestals != null)
            {
                foreach (var p in pedestals)
                {
                    if (p != null && Vector3.Distance(landingPoint, p.CatSnapPoint.position) <= 1.5f)
                    {
                        p.PlaceCat(this);
                        return;
                    }
                }
            }

            // Fallback para pedestalAnchor principal da cena
            float snapThreshold = 1.5f + HangarManager.PermanentPedestalSnapBonus;
            if (pedestalAnchor != null && Vector3.Distance(landingPoint, pedestalAnchor.position) <= snapThreshold)
            {
                SnapToPedestal(null);
                return;
            }

            // 2. Aterrissagem no chão livre
            if (_worldInstance != null)
            {
                _worldInstance.transform.position = landingPoint;
                if (_worldInstance.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.isKinematic = false;
                }
            }

            GameEvents.RaiseCameraShakeRequested(0.35f, 0.20f);
            CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
            Debug.Log($"<color=cyan>[CatSystem]</color> Cat landed freely at {landingPoint}");
        }

        public void SnapToPedestal(PedestalAnchor anchor)
        {
            if (anchor != null)
            {
                pedestalAnchor = anchor.CatSnapPoint;
            }

            if (_worldInstance != null && pedestalAnchor != null)
            {
                if (_worldInstance.TryGetComponent<CatAnchorVisualController>(out var catVis))
                {
                    catVis.MountOnPedestal(pedestalAnchor);
                }
                else
                {
                    _worldInstance.transform.position = pedestalAnchor.position;
                    _worldInstance.transform.rotation = pedestalAnchor.rotation;
                }
                if (_worldInstance.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.isKinematic = true;
                    rb.linearVelocity = Vector3.zero;
                }
            }

            SetState(CatState.Dropped);
            GameEvents.RaiseCameraShakeRequested(0.25f, 0.15f);
            CatKeeper.Core.MobileHaptics.TriggerMediumImpact();
            Debug.Log("<color=cyan>[CatSystem]</color> Gato acoplado com perfeição ao Pedestal magnético!");
        }

        public void ResetCatToPedestal()
        {
            _isCatLost = false;

            if (_worldInstance != null && _worldInstance != gameObject)
            {
#if UNITY_EDITOR
                if (!Application.isEditor || !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(_worldInstance))
#endif
                {
                    _worldInstance.transform.SetParent(null);
                }

                _worldInstance.transform.position = _initialPos;
                _worldInstance.transform.rotation = _initialRot;
                _worldInstance.SetActive(true);
            }
            else if (catWorldPrefab != null)
            {
                _worldInstance = Instantiate(catWorldPrefab, _initialPos, _initialRot);
            }

            if (startInPlayerArms)
            {
                PickUpCat();
                Debug.Log("[CatSystem] Gato iniciado diretamente nos braços do jogador.");
            }
            else
            {
                if (catHeldUI != null) catHeldUI.SetActive(false);
                SetState(CatState.Dropped);
                Debug.Log("[CatSystem] Gato resetado no pedestal e visível para inimigos.");
            }
        }

        public void CatLost()
        {
            if (_isCatLost) return;
            _isCatLost = true;

            OnRealityCollapsed?.Invoke();
            if (SessionManager.Instance != null) SessionManager.Instance.TriggerGameOver();
        }

        private void SetState(CatState next)
        {
            if (State == next) return;
            State = next;

            if (State == CatState.Dropped)
            {
                StartPedestalPulse();
            }
            else
            {
                StopPedestalPulse();
            }

            OnCatStateChanged?.Invoke(next);
            PlayStateAudio(next);
        }

        private void StartPedestalPulse()
        {
            StopPedestalPulse();
            if (gameObject.activeInHierarchy)
            {
                _pedestalPulseCoroutine = StartCoroutine(PedestalMagneticPulseRoutine());
            }
        }

        private void StopPedestalPulse()
        {
            if (_pedestalPulseCoroutine != null)
            {
                StopCoroutine(_pedestalPulseCoroutine);
                _pedestalPulseCoroutine = null;
            }
        }

        private IEnumerator PedestalMagneticPulseRoutine()
        {
            var wait = new WaitForSeconds(pedestalPulseInterval);
            while (State == CatState.Dropped)
            {
                yield return wait;

                Transform pullTarget = pedestalAnchor != null ? pedestalAnchor : (_worldInstance != null ? _worldInstance.transform : transform);
                Vector3 targetPos = pullTarget.position;

                int pulledCount = 0;
                var activePickups = PickupBase.ActivePickups;
                for (int i = 0; i < activePickups.Count; i++)
                {
                    var p = activePickups[i];
                    if (p != null && p.gameObject.activeInHierarchy)
                    {
                        float effectivePulseRadius = pedestalPulseRadius + QuantumSurgeManager.PedestalAttractionRadiusBonus;
                        if (Vector3.Distance(p.transform.position, targetPos) <= effectivePulseRadius)
                        {
                            p.ForceMagnetPull(pullTarget, pedestalPullSpeed);
                            pulledCount++;
                        }
                    }
                }

                if (pulledCount > 0)
                {
                    OnPedestalPulseTriggered?.Invoke(targetPos);
                    CatKeeper.Core.MobileHaptics.TriggerLightImpact();
                    Debug.Log($"<color=cyan>[CatSystem]</color> Pedestal Magnetic Pulse attracted {pulledCount} pickups!");
                }
            }
        }

        private void PlayStateAudio(CatState s)
        {
            if (audioSource == null) return;
            AudioClip clip = (s == CatState.Dropped) ? droppedMeow : (s == CatState.Captured ? capturedMeow : null);
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        public void TriggerAlert() => OnAlert?.Invoke();
    }
}