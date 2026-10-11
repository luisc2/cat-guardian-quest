using System;
using System.Collections.Generic;
using UnityEngine;

using CatKeeper.Core;

namespace CatKeeper
{
    /// <summary>
    /// Scene-scoped Service Locator and Central Context Hub for CatKeeper maps.
    /// Replaces static singleton spaghetti with contractual map anchors and provides
    /// the atomic zero-allocation ResetSessionState() routine.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)] // Runs before gameplay systems
    public class GameContext : MonoBehaviour, IMapAnchors, ISessionState
    {
        public static GameContext Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        [Header("Contractual Map Anchors")]
        [SerializeField] private Transform activePlayer;
        [SerializeField] private Transform pedestalAnchor;
        [SerializeField] private Camera activeCamera;
        [SerializeField] private Transform[] mapSpawnPoints;
        [SerializeField] private ArenaLimboRescue limboRescue;

        [Header("Cached Core Components")]
        private PlayerController _playerController;
        private PlayerCombat _playerCombat;
        private CatSystem _catSystem;
        private WaveManager _waveManager;

        private Vector3 _playerSpawnPosition;
        private Quaternion _playerSpawnRotation;
        private readonly List<Transform> _spawnPointsList = new List<Transform>(16);

        // ── Public Accessors ──────────────────────────────────────────────────
        public Transform ActivePlayer => activePlayer;
        public Transform PlayerTransform => activePlayer;
        public Transform CatTransform => _catSystem != null ? _catSystem.transform : null;
        public Transform PedestalAnchor => pedestalAnchor;
        public Camera ActiveCamera => activeCamera;
        public IReadOnlyList<Transform> MapSpawnPoints => _spawnPointsList;
        public PlayerController PlayerController => _playerController;
        public PlayerCombat PlayerCombat => _playerCombat;
        public CatSystem CatSystem => _catSystem;
        public WaveManager WaveManager => _waveManager;

        private void Awake()
        {
            Instance = this;
            ResolveMapAnchors();
        }

        private void OnDestroy()
        {
        }

        /// <summary>
        /// Contractual dynamic discovery of map anchors via standard tags and hierarchy.
        /// Enforces plug-and-play map contract across SampleScene, Map02, and future sectors.
        /// </summary>
        [Header("Meta Configuration")]
        [SerializeField] private CatRegistrySO _catRegistry;

        public void ResolveMapAnchors()
        {
            // 1. Player
            if (activePlayer == null)
            {
                var playerGo = GameObject.FindWithTag("Player");
                if (playerGo != null)
                {
                    activePlayer = playerGo.transform;
                }
            }

            if (activePlayer != null)
            {
                _playerSpawnPosition = activePlayer.position;
                _playerSpawnRotation = activePlayer.rotation;
                _playerController = activePlayer.GetComponent<PlayerController>();
                _playerCombat = activePlayer.GetComponent<PlayerCombat>();
            }

            // 2. Pedestal / Quantum Cat Anchor
            if (pedestalAnchor == null)
            {
                var pedGo = GameObject.FindWithTag("Pedestal");
                if (pedGo == null) pedGo = GameObject.Find("Pedestal");
                if (pedGo != null) pedestalAnchor = pedGo.transform;
            }

            // 3. Camera
            if (activeCamera == null)
            {
                activeCamera = Camera.main;
            }

            // 4. Subsystems
            _catSystem = FindFirstObjectByType<CatSystem>();
            _waveManager = FindFirstObjectByType<WaveManager>();

            // 5. Map Spawn Points
            _spawnPointsList.Clear();
            if (mapSpawnPoints != null && mapSpawnPoints.Length > 0)
            {
                _spawnPointsList.AddRange(mapSpawnPoints);
            }
            else
            {
                var foundSpawns = GameObject.FindGameObjectsWithTag("SpawnPoint");
                if (foundSpawns != null && foundSpawns.Length > 0)
                {
                    for (int i = 0; i < foundSpawns.Length; i++)
                    {
                        if (foundSpawns[i] != null)
                            _spawnPointsList.Add(foundSpawns[i].transform);
                    }
                }
                else if (_waveManager != null && _waveManager.SpawnPoints != null && _waveManager.SpawnPoints.Length > 0)
                {
                    for (int i = 0; i < _waveManager.SpawnPoints.Length; i++)
                    {
                        if (_waveManager.SpawnPoints[i] != null)
                            _spawnPointsList.Add(_waveManager.SpawnPoints[i]);
                    }
                    mapSpawnPoints = _spawnPointsList.ToArray();
                }
            }

            // 6. Limbo Rescue
            if (limboRescue == null)
            {
                limboRescue = FindFirstObjectByType<ArenaLimboRescue>();
            }

            ValidateContract();
        }

        private void ValidateContract()
        {
            bool valid = true;
            if (activePlayer == null)
            {
                Debug.LogWarning("[GameContext] Contract Warning: No 'Player' tag or ActivePlayer anchor found!");
                valid = false;
            }
            if (pedestalAnchor == null)
            {
                Debug.LogWarning("[GameContext] Contract Warning: No 'Pedestal' tag or PedestalAnchor found!");
                valid = false;
            }
            if (_spawnPointsList.Count == 0)
            {
                Debug.LogWarning("[GameContext] Contract Warning: No 'SpawnPoint' tags or MapSpawnPoints found!");
                valid = false;
            }

            if (valid)
            {
                Debug.Log($"<color=cyan>[GameContext]</color> Map Contract Validated! Player: {activePlayer.name}, Pedestal: {pedestalAnchor.name}, SpawnPoints: {_spawnPointsList.Count}");
            }
        }

        /// <summary>
        /// Atomic Zero-Allocation reset of the entire gameplay session.
        /// Cleans all pooled entities, resets cat, resets player state and starts wave loop
        /// without heavy scene reloading.
        /// </summary>
        public void ResetSessionState()
        {
            Debug.Log("<color=yellow>[GameContext]</color> ResetSessionState() executing atomic zero-alloc reset...");

            // 1. Unpause time scale
            Time.timeScale = 1f;

            // 2. Clear all active pooled entities
            if (CatKeeperPoolManager.Instance != null)
                CatKeeperPoolManager.Instance.ReleaseAll();

            if (ObjectPooler.Instance != null)
                ObjectPooler.Instance.ReleaseAll();

            // 3. Reset Cat System
            if (_catSystem != null)
            {
                if (_catRegistry != null && SaveManager.Instance != null)
                {
                    string selectedId = SaveManager.Instance.SelectedCatId;
                    var selectedCat = _catRegistry.GetCatById(selectedId);
                    if (selectedCat != null) _catSystem.SetArchetype(selectedCat);
                }

                _catSystem.ResetCatToPedestal();
                _catSystem.RestoreStability(100f);
            }

            // 4. Reset Player Position and State
            if (activePlayer != null)
            {
                activePlayer.SetPositionAndRotation(_playerSpawnPosition, _playerSpawnRotation);

                if (_playerController != null)
                {
                    _playerController.enabled = true;
                }

                if (_playerCombat != null)
                {
                    _playerCombat.ResetCombatState();
                }

                if (PlayerBuffManager.Instance != null)
                {
                    PlayerBuffManager.Instance.ClearAllBuffs();
                }
            }

            // 5. Reset Wave System
            if (_waveManager != null)
            {
                _waveManager.ResetWaves();
            }

            // 6. Reset Session & Match Stats
            if (MatchStatsTracker.Instance != null)
            {
                MatchStatsTracker.Instance.ResetStats();
            }

            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.ResetSession();
            }

            // 7. Notify event observers
            GameEvents.RaiseSessionReset();

            Debug.Log("<color=green>[GameContext]</color> Session successfully reset to initial state!");
        }
    }
}

