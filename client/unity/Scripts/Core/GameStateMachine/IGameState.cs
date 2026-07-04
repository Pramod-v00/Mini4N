namespace MinigamePlatform.Core.GameStateMachine
{
    public interface IGameState
    {
        void Enter();
        void Exit();
        void Update();
    }
}
