namespace BorderlandHarvest
{
    public interface IState
    {
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }

    /// <summary>
    /// Generic StateMachine reused by both GameManager (Cycle Loop) and WorkerAI.
    /// </summary>
    public class StateMachine<TOwner>
    {
        public TOwner Owner { get; }
        public IState CurrentState { get; private set; }

        public StateMachine(TOwner owner)
        {
            Owner = owner;
        }

        public void ChangeState(IState nextState)
        {
            if (nextState == null || nextState == CurrentState) return;
            CurrentState?.Exit();
            CurrentState = nextState;
            CurrentState.Enter();
        }

        public void Tick(float deltaTime)
        {
            CurrentState?.Tick(deltaTime);
        }
    }
}
