using MinigamePlatform.UI.LobbyRoom;
using MinigamePlatform.UI.Chat;

namespace MinigamePlatform.Core.GameStateMachine
{
    /// <summary>
    /// Game state for active lobby room view and chat panel.
    /// Controls showing/hiding room views and activating room/chat presenters.
    /// </summary>
    public class LobbyRoomState : IGameState
    {
        private readonly GameStateMachine stateMachine;
        private readonly LobbyRoomPresenter presenter;
        private readonly ILobbyRoomView view;
        private readonly ChatPresenter chatPresenter;
        private readonly IChatView chatView;
        private readonly long roomId;

        public LobbyRoomState(
            GameStateMachine stateMachine,
            LobbyRoomPresenter presenter,
            ILobbyRoomView view,
            ChatPresenter chatPresenter = null,
            IChatView chatView = null,
            long roomId = 0)
        {
            this.stateMachine = stateMachine;
            this.presenter = presenter;
            this.view = view;
            this.chatPresenter = chatPresenter;
            this.chatView = chatView;
            this.roomId = roomId;
        }

        public void Enter()
        {
            view.Show(true);
            presenter.Activate();

            if (chatView != null && chatPresenter != null)
            {
                chatView.Show(true);
                chatPresenter.Activate(roomId);
            }
        }

        public void Exit()
        {
            view.Show(false);
            presenter.Deactivate();

            if (chatView != null && chatPresenter != null)
            {
                chatView.Show(false);
                chatPresenter.Deactivate();
            }
        }

        public void Update()
        {
            presenter.Update();
        }
    }
}
