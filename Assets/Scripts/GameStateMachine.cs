using System;
using UnityEngine;

namespace CatKeeper
{
    /// <summary>
    /// Explicit, zero-allocation Hierarchical Game State Machine.
    /// Manages top-level game loop transitions.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameStateMachine : MonoBehaviour
    {
        public static GameStateMachine Instance { get; private set; }

        public CatKeeper.Core.FSM.StateMachine<GameStateMachine> Machine { get; private set; }

        // Keep the old enum and event for external observers so we don't break UI/Analytics
        public enum GameStateType { SpawningWave, WaveGracePeriod, BossEvent, GameOver }
        public static event Action<GameStateType> OnGameStateChanged;

        [Header("State Machine Monitoring")]
        [SerializeField] private GameStateType _currentEnumState = GameStateType.WaveGracePeriod;
        public GameStateType CurrentState => _currentEnumState;

        // Limpa o static ao recarregar o domínio (entra/sai do Play Mode no Editor)
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Outro GSM já existe: destruímos APENAS o componente intruso, não o GameObject inteiro
                Debug.LogWarning($"[GameStateMachine] Duplicata detectada em '{gameObject.name}'. Destruindo componente duplicado.");
                Destroy(this);
                return;
            }
            Instance = this;

            Machine = new CatKeeper.Core.FSM.StateMachine<GameStateMachine>(this);

            // Add States
            Machine.AddState(new SpawningWaveState());
            Machine.AddState(new WaveGracePeriodState());
            Machine.AddState(new BossEventState());
            Machine.AddState(new GameOverState());

            // Default
            Machine.ChangeState<WaveGracePeriodState>();
        }

        private void Update()
        {
            if (Machine == null) return;
            Machine.Update();
        }

        private void FixedUpdate()
        {
            if (Machine == null) return;
            Machine.FixedUpdate();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Legacy API bridge for WaveManager.
        /// </summary>
        public void ChangeState(GameStateType newState)
        {
            if (_currentEnumState == newState) return;
            
            _currentEnumState = newState;
            Debug.Log($"<color=orange>[GameStateMachine]</color> State Transition ➔ {newState}");
            OnGameStateChanged?.Invoke(newState);

            switch (newState)
            {
                case GameStateType.SpawningWave: Machine.ChangeState<SpawningWaveState>(); break;
                case GameStateType.WaveGracePeriod: Machine.ChangeState<WaveGracePeriodState>(); break;
                case GameStateType.BossEvent: Machine.ChangeState<BossEventState>(); break;
                case GameStateType.GameOver: Machine.ChangeState<GameOverState>(); break;
            }
        }

        // --- HSM States ---
        public class BaseGameState : CatKeeper.Core.FSM.StateBase<GameStateMachine> { }

        public class SpawningWaveState : BaseGameState
        {
            public override void Enter(GameStateMachine ctx) { /* Wave spawning logic / triggers */ }
        }

        public class WaveGracePeriodState : BaseGameState
        {
            public override void Enter(GameStateMachine ctx) { /* Preparation phase logic */ }
        }

        // BossEvent as a logical Sub-state / specialized execution of SpawningWave
        public class BossEventState : SpawningWaveState
        {
            public override void Enter(GameStateMachine ctx)
            {
                base.Enter(ctx); // Inherits SpawningWave properties
                Debug.Log("<color=red>[HSM]</color> Boss Event Substate Triggered!");
            }
        }

        public class GameOverState : BaseGameState
        {
            public override void Enter(GameStateMachine ctx) { /* Clean up, stop spawning */ }
        }
    }
}
