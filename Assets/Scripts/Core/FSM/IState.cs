namespace CatKeeper.Core.FSM
{
    public interface IState<TContext>
    {
        void Enter(TContext context);
        void Update(TContext context);
        void FixedUpdate(TContext context);
        void Exit(TContext context);
    }
}
