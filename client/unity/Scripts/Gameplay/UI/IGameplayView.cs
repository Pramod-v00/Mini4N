using System;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.Gameplay.UI
{
    /// <summary>
    /// Passive view contract for the active gameplay HUD and match summary dialogs.
    /// Presenter drives this view based strictly on backend events.
    /// </summary>
    public interface IGameplayView
    {
        event Action OnTagRequested;
        event Action<long> OnPushRequested;
        event Action OnReturnToLobbyRequested;

        void Show(bool visible);
        void UpdateRoleDisplay(MatchRole role);
        void UpdatePlayerStats(int aliveHidersCount, int totalHidersCount);
        void SetActionButtons(bool showTagButton, bool showPushButton);
        void SetTagButtonInteractable(bool interactable);
        void SetPushButtonInteractable(bool interactable);
        void ShowError(string message);
        void ShowMatchFinished(long? winnerUserId, bool isLocalPlayerWinner, string message);
    }
}
