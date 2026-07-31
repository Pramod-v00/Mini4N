using UnityEngine;
using MinigamePlatform.Gameplay.Services;
using MinigamePlatform.Gameplay.UI;

namespace MinigamePlatform.Core.GameStateMachine
{
    /// <summary>
    /// Game state for SEEKING match phase (active gameplay round).
    /// Activates GameplayPresenter, displays IGameplayView HUD, and starts
    /// the GameplayService position heartbeat routine.
    /// </summary>
    public class SeekingState : IGameState
    {
        private readonly GameStateMachine stateMachine;
        private readonly GameplayService gameplayService;
        private readonly GameplayPresenter presenter;
        private readonly IGameplayView view;

        public SeekingState(
            GameStateMachine stateMachine,
            GameplayService gameplayService,
            GameplayPresenter presenter,
            IGameplayView view)
        {
            this.stateMachine = stateMachine;
            this.gameplayService = gameplayService;
            this.presenter = presenter;
            this.view = view;
        }

        public void Enter()
        {
            Debug.Log("[SeekingState] Entering active SEEKING gameplay round...");
            view?.Show(true);
            presenter?.Activate();

            // Start periodic position heartbeat transmission to backend
            gameplayService?.StartHeartbeatLoop(() => presenter.GetLocalPlayerPosition(), intervalMs: 2000);
        }

        public void Exit()
        {
            Debug.Log("[SeekingState] Exiting SEEKING gameplay round.");
            gameplayService?.StopHeartbeatLoop();
            view?.Show(false);
            presenter?.Deactivate();
        }

        public void Update()
        {
        }
    }
}
