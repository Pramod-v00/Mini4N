using System;
using System.Collections.Generic;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.LobbyRoom
{
    /// <summary>
    /// View interface for the Lobby Room screen.
    /// Implemented by LobbyRoomView MonoBehaviour.
    /// </summary>
    public interface ILobbyRoomView
    {
        // ── Lifecycle ─────────────────────────────────────────────────────────
        void Show(bool visible);

        // ── Room display (Presenter → View) ───────────────────────────────────
        void UpdateRoomHeader(RoomResponse room);
        void UpdatePlayerList(List<RoomPlayerResponse> players, long localPlayerId, long hostUserId);
        void SetAvailableGames(List<GameResponse> games, string selectedGameTypeId);
        void SetAvailableMaps(List<MapResponse> maps, string selectedMapTypeId);
        void SetReadyButtonState(bool isReady);
        void SetStartButtonInteractable(bool canStart);
        void ShowHostControls(bool show);
        void ShowError(string message);
        void ClearError();

        // ── Player input events (View → Presenter) ────────────────────────────
        event Action OnLeaveRequested;
        event Action<bool> OnReadyToggled;           // true = ready
        event Action OnStartMatchRequested;
        event Action<string> OnSelectGameRequested;  // gameTypeId
        event Action<string> OnSelectMapRequested;   // mapTypeId
        event Action<long> OnKickPlayerRequested;    // userId
        event Action<long> OnTransferHostRequested;  // userId
        event Action<long?> OnSelectSeekerRequested; // nullable userId → null = random
    }
}
