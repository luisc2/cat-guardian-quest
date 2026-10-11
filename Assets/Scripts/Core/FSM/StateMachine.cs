using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatKeeper.Core.FSM
{
    public class StateMachine<TContext>
    {
        private readonly TContext _context;
        private readonly Dictionary<Type, IState<TContext>> _states = new Dictionary<Type, IState<TContext>>();
        
        public IState<TContext> CurrentState { get; private set; }
        public IState<TContext> PreviousState { get; private set; }

        public event Action<IState<TContext>> OnStateChanged;

        public StateMachine(TContext context)
        {
            _context = context;
        }

        public void AddState<TState>(TState state) where TState : IState<TContext>
        {
            var type = typeof(TState);
            if (!_states.ContainsKey(type))
            {
                if (state is StateBase<TContext> baseState)
                {
                    baseState.Initialize(this);
                }
                _states.Add(type, state);
            }
        }

        public void ChangeState<TState>() where TState : IState<TContext>
        {
            var type = typeof(TState);
            if (_states.TryGetValue(type, out var nextState))
            {
                if (CurrentState == nextState) return;

                PreviousState = CurrentState;
                CurrentState?.Exit(_context);
                
                CurrentState = nextState;
                CurrentState.Enter(_context);
                
                OnStateChanged?.Invoke(CurrentState);
            }
            else
            {
                Debug.LogError($"[StateMachine] State {type.Name} not registered!");
            }
        }

        public void Update()
        {
            CurrentState?.Update(_context);
        }

        public void FixedUpdate()
        {
            CurrentState?.FixedUpdate(_context);
        }
    }
}
