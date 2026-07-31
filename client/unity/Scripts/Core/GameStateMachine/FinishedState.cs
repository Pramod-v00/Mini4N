using UnityEngine;
using MinigamePlatform.Gameplay.UI;

namespace MinigamePlatform.Core.GameStateMachine
{
    /// <summary>
    /// Game state for FINISHED match phase.
    /// Displays match summary and winner announcement driven by authoritative backend events.
    /// </summary>
    public class FinishedState : IGameState
    {
        private readonly GameStateMachine stateMachine;
        private readonly GameplayPresenter presenter;
        private readonly IGameplayView view;

        public FinishedState(
            GameStateMachine stateMachine,
            GameplayPresenter presenter,
            IGameplayView view)
        {
            this.stateMachine = stateMachine;
            this.presenter = presenter;
            this.view = view;
        }

        public void Enter()
        {
            Debug.Log("[FinishedState] Entering match FINISHED summary state...");
            view?.Show(true);
            presenter?.Activate();
        }

        public void Exit()
        {
            Debug.Log("[FinishedState] Exiting match FINISHED summary state.");
            view?.Show(false);
            presenter?.Deactivate();
        }

        public void Update()
        {
        }
    }
}
