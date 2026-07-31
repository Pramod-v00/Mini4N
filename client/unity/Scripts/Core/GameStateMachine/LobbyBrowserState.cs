using MinigamePlatform.UI.RoomBrowser;

namespace MinigamePlatform.Core.GameStateMachine
{
    public class LobbyBrowserState : IGameState
    {
        private readonly GameStateMachine stateMachine;
        private readonly RoomBrowserPresenter presenter;
        private readonly IRoomBrowserView view;

        public LobbyBrowserState(GameStateMachine stateMachine, RoomBrowserPresenter presenter, IRoomBrowserView view)
        {
            this.stateMachine = stateMachine;
            this.presenter = presenter;
            this.view = view;
        }

        public void Enter()
        {
            view.Show(true);
            presenter.Activate();
        }

        public void Exit()
        {
            view.Show(false);
            presenter.Deactivate();
        }

        public void Update()
        {
            presenter.Update();
        }
    }
}
