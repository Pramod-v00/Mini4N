using UnityEngine;
using MinigamePlatform.UI.SeekerSelection;

namespace MinigamePlatform.Core.GameStateMachine
{
    /// <summary>
    /// Game state for SELECTING_SEEKER match phase.
    /// Activates SeekerSelectionPresenter and displays ISeekerSelectionView.
    /// </summary>
    public class SelectingSeekerState : IGameState
    {
        private readonly GameStateMachine stateMachine;
        private readonly SeekerSelectionPresenter presenter;
        private readonly ISeekerSelectionView view;

        public SelectingSeekerState(
            GameStateMachine stateMachine,
            SeekerSelectionPresenter presenter,
            ISeekerSelectionView view)
        {
            this.stateMachine = stateMachine;
            this.presenter = presenter;
            this.view = view;
        }

        public void Enter()
        {
            Debug.Log("[SelectingSeekerState] Entering seeker selection phase...");
            view?.Show(true);
            presenter?.Activate();
        }

        public void Exit()
        {
            Debug.Log("[SelectingSeekerState] Exiting seeker selection phase.");
            view?.Show(false);
            presenter?.Deactivate();
        }

        public void Update()
        {
            presenter?.Update();
        }
    }
}
