using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using VContainer;

namespace CatKeeper
{
    /// <summary>
    /// PickupBase — Polymorphic abstract base class for all physical in-game pickups and collectibles.
    /// Encapsulates ballistic drop physics, idle hover bobbing, magnetic attraction to player,
    /// and pool lifecycle. Concrete pickups (DataFragment, HealthVial, AmmoCrate, etc.)
    /// override OnCollected to implement their unique reward logic.
    /// </summary>
    [DisallowMultipleComponent]
    public abstract class PickupBase : MonoBehaviour, IMicroGravityTarget
    {
        public static readonly List<PickupBase> ActivePickups = new List<PickupBase>(64);

        // ── Inspector: Physics & Movement ─────────────────────────────────────
        [Header("Drop Physics")]
        [FormerlySerializedAs("gravity")]
        [SerializeField] protected float _gravity = -18f;
        [FormerlySerializedAs("groundY")]
        [SerializeField] protected float _groundY = 0.25f;
        [FormerlySerializedAs("bounceDamping")]
        [SerializeField] protected float _bounceDamping = 0.45f;

        [Header("Idle Bobbing & Spin")]
        [FormerlySerializedAs("rotateSpeed")]
        [SerializeField] protected float _rotateSpeed = 160f;
        [FormerlySerializedAs("bobFrequency")]
        [SerializeField] protected float _bobFrequency = 4f;
        [FormerlySerializedAs("bobAmplitude")]
        [SerializeField] protected float _bobAmplitude = 0.08f;

        [Header("Magnetic Attraction")]
        [FormerlySerializedAs("magnetRadius")]
        [SerializeField] protected float _magnetRadius = 4.5f;
        [FormerlySerializedAs("holdingCatMagnetRadius")]
        [SerializeField] protected float _holdingCatMagnetRadius = 6.8f;
        [FormerlySerializedAs("magnetAccel")]
        [SerializeField] protected float _magnetAccel = 24f;
        [FormerlySerializedAs("maxMagnetSpeed")]
        [SerializeField] protected float _maxMagnetSpeed = 16f;
        [FormerlySerializedAs("collectRadius")]
        [SerializeField] protected float _collectRadius = 0.65f;

        // ── Runtime State ─────────────────────────────────────────────────────
        protected Vector3 _velocity;
        protected bool _isGrounded;
        protected bool _isForcePulled;
        protected float _restY;
        protected float _timeAlive;
        protected float _currentMagnetSpeed;

        protected Transform _playerTransform;
        protected CatSystem _catSystem;
        protected PooledObject _poolTag;

        protected bool _isInMicroGravity;
        protected float _defaultGravity = -18f;
        protected float _defaultBobAmplitude = 0.08f;

        public void ForceMagnetPull(Transform target, float speed)
        {
            if (target != null) _playerTransform = target;
            _isForcePulled = true;
            _currentMagnetSpeed = speed;
        }

        // ── Unity Lifecycle ───────────────────────────────────────────────────
        protected virtual void Awake()
        {
            TryGetComponent(out _poolTag);
            _defaultGravity = _gravity;
            _defaultBobAmplitude = _bobAmplitude;
        }

        protected virtual void OnEnable()
        {
            ActivePickups.Add(this);

            if (_playerTransform == null)
            {
                if (_mapAnchors != null && _mapAnchors.ActivePlayer != null)
                {
                    _playerTransform = _mapAnchors.ActivePlayer;
                }
                else
                {
                    GameObject playerGO = GameObject.FindGameObjectWithTag("Player");
                    if (playerGO != null) _playerTransform = playerGO.transform;
                }
            }

            if (_catSystem == null)
                _catSystem = CatSystem.Instance;

            _isInMicroGravity = false;
            _gravity = _defaultGravity;
            _bobAmplitude = _defaultBobAmplitude;

            _isGrounded = false;
            _isForcePulled = false;
            _timeAlive = 0f;
            _currentMagnetSpeed = 0f;
            _restY = _groundY;

            // Random initial pop arc
            _velocity = new Vector3(
                Random.Range(-1.6f, 1.6f),
                Random.Range(3.0f, 4.8f),
                Random.Range(-1.6f, 1.6f)
            );
        }

        protected virtual void OnDisable()
        {
            ActivePickups.Remove(this);
        }

        private CatKeeper.Core.IMapAnchors _mapAnchors;

        [Inject]
        public void Construct(CatKeeper.Core.IMapAnchors mapAnchors)
        {
            _mapAnchors = mapAnchors;
        }

        protected virtual void Update()
        {
            _timeAlive += Time.deltaTime;

            if (_playerTransform == null)
            {
                if (_mapAnchors != null)
                    _playerTransform = _mapAnchors.ActivePlayer;
                if (_playerTransform == null) return;
            }

            // Target player waist center
            Vector3 playerTarget = _playerTransform.position + Vector3.up * 0.7f;
            float distToPlayer = Vector3.Distance(transform.position, playerTarget);

            bool isHoldingCat = _catSystem != null && _catSystem.IsHeld;
            float baseRadius = isHoldingCat ? _holdingCatMagnetRadius : _magnetRadius;
            float effectiveMagnetRadius = baseRadius * QuantumSurgeManager.EntropyOrbMagnetMultiplier;

            if (_isForcePulled || distToPlayer <= effectiveMagnetRadius)
            {
                // Magnetic homing phase
                float targetMaxSpeed = Mathf.Max(_maxMagnetSpeed, _currentMagnetSpeed);
                _currentMagnetSpeed = Mathf.Min(targetMaxSpeed, _currentMagnetSpeed + _magnetAccel * Time.deltaTime);
                Vector3 homingDir = (playerTarget - transform.position).normalized;
                transform.position += homingDir * (_currentMagnetSpeed * Time.deltaTime);

                if (distToPlayer <= _collectRadius)
                {
                    ExecuteCollect(_playerTransform.gameObject);
                    return;
                }
            }
            else
            {
                // Ballistic drop and ground settle
                if (!_isGrounded)
                {
                    _velocity.y += _gravity * Time.deltaTime;
                    transform.position += _velocity * Time.deltaTime;

                    if (transform.position.y <= _groundY)
                    {
                        Vector3 pos = transform.position;
                        pos.y = _groundY;
                        transform.position = pos;

                        if (_velocity.y < -2.0f)
                        {
                            _velocity.y = -_velocity.y * _bounceDamping;
                            _velocity.x *= 0.5f;
                            _velocity.z *= 0.5f;
                        }
                        else
                        {
                            _isGrounded = true;
                            _velocity = Vector3.zero;
                            _restY = pos.y;
                        }
                    }
                }
                else
                {
                    // Gentle hovering bob
                    float bobOffset = Mathf.Sin(_timeAlive * _bobFrequency) * _bobAmplitude;
                    Vector3 pos = transform.position;
                    pos.y = _restY + bobOffset;
                    transform.position = pos;
                }
            }

            // Continuous rotation
            transform.Rotate(Vector3.up, _rotateSpeed * Time.deltaTime, Space.World);
            transform.Rotate(Vector3.right, _rotateSpeed * 0.5f * Time.deltaTime, Space.Self);
        }

        // ── Template Method Pattern ───────────────────────────────────────────

        private void ExecuteCollect(GameObject collector)
        {
            OnCollected(collector);
            CatKeeper.Core.MobileHaptics.TriggerLightImpact();

            if (_poolTag != null)
                _poolTag.ReturnToPool();
            else if (CatKeeperPoolManager.Instance != null)
                CatKeeperPoolManager.Return(gameObject);
            else
                gameObject.SetActive(false);
        }

        /// <summary>
        /// Concrete classes implement this to grant items, currency, buffs, etc.
        /// </summary>
        /// <param name="collector">The GameObject that triggered the collection.</param>
        protected abstract void OnCollected(GameObject collector);

        // ── IMicroGravityTarget Implementation ──────────────────────────────────
        public virtual void OnEnterMicroGravity(float dragMultiplier, float dashDistanceMultiplier)
        {
            _isInMicroGravity = true;
            _gravity = -2.2f; // gentle floating in vacuum
            _bobAmplitude = _defaultBobAmplitude * 2.2f;
        }

        public virtual void OnExitMicroGravity()
        {
            _isInMicroGravity = false;
            _gravity = _defaultGravity;
            _bobAmplitude = _defaultBobAmplitude;
        }
    }
}
