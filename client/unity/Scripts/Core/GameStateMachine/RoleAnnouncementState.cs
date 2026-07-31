using UnityEngine;
using MinigamePlatform.UI.RoleAnnouncement;

namespace MinigamePlatform.Core.GameStateMachine
{
    /// <summary>
    /// Game state for HIDE_COUNTDOWN match phase.
    /// Displays local player's assigned role (SEEKER or HIDER) and ticks down
    /// the remaining hide countdown timer.
    /// </summary>
    public class RoleAnnouncementState : IGameState
    {
        private readonly GameStateMachine stateMachine;
        private readonly RoleAnnouncementPresenter presenter;
        private readonly IRoleAnnouncementView view;

        public RoleAnnouncementState(
            GameStateMachine stateMachine,
            RoleAnnouncementPresenter presenter,
            IRoleAnnouncementView view)
        {
            this.stateMachine = stateMachine;
            this.presenter = presenter;
            this.view = view;
        }

        public void Enter()
        {
            Debug.Log("[RoleAnnouncementState] Entering role announcement and hide countdown state...");
            view?.Show(true);
            presenter?.Activate();
        }

        public void Exit()
        {
            Debug.Log("[RoleAnnouncementState] Exiting role announcement and hide countdown state.");
            view?.Show(false);
            presenter?.Deactivate();
        }

        public void Update()
        {
            presenter?.Update();
        }
    }
}
