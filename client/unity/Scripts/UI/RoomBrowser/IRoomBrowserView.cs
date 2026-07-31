using System;
using System.Collections.Generic;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.RoomBrowser
{
    /// <summary>
    /// View interface for the Room Browser screen.
    /// Implemented by RoomBrowserView MonoBehaviour.
    /// Presenters depend on this abstraction, not the concrete MonoBehaviour.
    /// </summary>
    public interface IRoomBrowserView
    {
        // ── Lifecycle ─────────────────────────────────────────────────────────
        void Show(bool visible);

        // ── Output methods (Presenter → View) ────────────────────────────────
        void SetPublicRooms(List<RoomResponse> rooms);
        void SetAvailableGames(List<GameResponse> games);
        void SetAvailableMaps(List<MapResponse> maps);
        void ShowLoading(bool show);
        void ShowError(string message);
        void ClearError();

        // ── Input events (View → Presenter) ──────────────────────────────────
        event Action OnRefreshRequested;
        event Action<string> OnSearchRequested;       // search query string
        event Action OnCreateRoomRequested;
        event Action<long> OnJoinPublicRoomRequested; // roomId from selected row
        event Action<string> OnJoinByCodeRequested;   // room code string

        // ── Create Room dialog events ─────────────────────────────────────────
        event Action<CreateRoomRequest> OnSubmitCreateRoom;
        event Action OnCancelCreateRoom;
        void ShowCreateRoomDialog(bool show);
    }
}
