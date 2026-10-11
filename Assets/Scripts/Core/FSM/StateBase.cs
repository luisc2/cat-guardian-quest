using System;
using System.Collections.Generic;

namespace CatKeeper.Core.FSM
{
    public abstract class StateBase<TContext> : IState<TContext>
    {
        protected StateMachine<TContext> Machine { get; private set; }

        public void Initialize(StateMachine<TContext> machine)
        {
            Machine = machine;
        }

        public virtual void Enter(TContext context) { }
        public virtual void Update(TContext context) { }
        public virtual void FixedUpdate(TContext context) { }
        public virtual void Exit(TContext context) { }

        protected void TransitionTo<TState>() where TState : IState<TContext>
        {
            Machine.ChangeState<TState>();
        }
    }
}
