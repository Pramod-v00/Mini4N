using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Utilities;
using MinigamePlatform.Lobby;
using MinigamePlatform.Lobby.DTOs;
using MinigamePlatform.Lobby.Events;
using MinigamePlatform.Authentication;
using MinigamePlatform.Authentication.Events;
using MinigamePlatform.Core.GameStateMachine;

namespace MinigamePlatform.UI.RoomBrowser
{
    /// <summary>
    /// Presenter for the Room Browser screen.
    /// Drives IRoomBrowserView using LobbyService and the EventBus.
    /// Transitions to LobbyRoomState via GameStateMachine after joining or creating a room.
    /// </summary>
    public class RoomBrowserPresenter
    {
        private readonly IRoomBrowserView view;
        private readonly LobbyService lobbyService;
        private readonly AuthService authService;
        private readonly EventBus eventBus;
        private readonly GameStateMachine stateMachine;

        // The LobbyRoomState to transition into after joining a room
        // Injected from the composition root (e.g. GameBootstrapper)
        private readonly Func<LobbyRoomState> lobbyRoomStateFactory;

        private CancellationTokenSource lifetimeCts;
        private bool isActive;

        public RoomBrowserPresenter(
            IRoomBrowserView view,
            LobbyService lobbyService,
            AuthService authService,
            EventBus eventBus,
            GameStateMachine stateMachine,
            Func<LobbyRoomState> lobbyRoomStateFactory)
        {
            this.view = view;
            this.lobbyService = lobbyService;
            this.authService = authService;
            this.eventBus = eventBus;
            this.stateMachine = stateMachine;
            this.lobbyRoomStateFactory = lobbyRoomStateFactory;
        }

        // ── Called by LobbyBrowserState.Enter/Exit ────────────────────────────
        public void Activate()
        {
            if (isActive) return;
            isActive = true;
            lifetimeCts = new CancellationTokenSource();

            view.OnRefreshRequested      += HandleRefresh;
            view.OnSearchRequested       += HandleSearch;
            view.OnCreateRoomRequested   += HandleCreateRoomRequested;
            view.OnJoinPublicRoomRequested += HandleJoinPublicRoom;
            view.OnJoinByCodeRequested   += HandleJoinByCode;
            view.OnSubmitCreateRoom      += HandleSubmitCreateRoom;
            view.OnCancelCreateRoom      += HandleCancelCreateRoom;

            eventBus.Subscribe<LobbyErrorEvent>(HandleLobbyError);
            eventBus.Subscribe<SessionExpiredEvent>(HandleSessionExpired);

            // Initial data load
            LoadInitialDataAsync(lifetimeCts.Token).Forget();
        }

        public void Deactivate()
        {
            if (!isActive) return;
            isActive = false;

            view.OnRefreshRequested      -= HandleRefresh;
            view.OnSearchRequested       -= HandleSearch;
            view.OnCreateRoomRequested   -= HandleCreateRoomRequested;
            view.OnJoinPublicRoomRequested -= HandleJoinPublicRoom;
            view.OnJoinByCodeRequested   -= HandleJoinByCode;
            view.OnSubmitCreateRoom      -= HandleSubmitCreateRoom;
            view.OnCancelCreateRoom      -= HandleCancelCreateRoom;

            eventBus.Unsubscribe<LobbyErrorEvent>(HandleLobbyError);
            eventBus.Unsubscribe<SessionExpiredEvent>(HandleSessionExpired);

            lifetimeCts?.Cancel();
            lifetimeCts?.Dispose();
            lifetimeCts = null;
        }

        public void Update() { /* future: polling timer for auto-refresh */ }

        // ── Data loading ───────────────────────────────────────────────────────
        private async Task LoadInitialDataAsync(CancellationToken ct)
        {
            view.ShowLoading(true);
            view.ClearError();
            try
            {
                // Load games and maps for the create-room dialog
                var games = await lobbyService.GetGamesAsync(ct);
                view.SetAvailableGames(games);

                var maps = await lobbyService.GetMapsAsync(null, ct);
                view.SetAvailableMaps(maps);

                // Load public rooms
                var rooms = await lobbyService.GetPublicRoomsAsync(ct);
                view.SetPublicRooms(rooms);
            }
            catch (OperationCanceledException) { /* presenter deactivated */ }
            catch (Exception ex)
            {
                view.ShowError($"Failed to load rooms: {ex.Message}");
            }
            finally
            {
                view.ShowLoading(false);
            }
        }

        private async Task RefreshRoomsAsync(CancellationToken ct)
        {
            view.ShowLoading(true);
            view.ClearError();
            try
            {
                var rooms = await lobbyService.GetPublicRoomsAsync(ct);
                view.SetPublicRooms(rooms);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                view.ShowError($"Refresh failed: {ex.Message}");
            }
            finally
            {
                view.ShowLoading(false);
            }
        }

        // ── View event handlers ────────────────────────────────────────────────
        private void HandleRefresh()
        {
            if (!isActive) return;
            RefreshRoomsAsync(lifetimeCts.Token).Forget();
        }

        private void HandleSearch(string query)
        {
            // Search is client-side filtering — just re-render current rooms
            // by having the view apply its filter. Trigger a refresh to get fresh data.
            if (!isActive) return;
            RefreshRoomsAsync(lifetimeCts.Token).Forget();
        }

        private void HandleCreateRoomRequested()
        {
            view.ShowCreateRoomDialog(true);
            view.ClearError();
        }

        private void HandleCancelCreateRoom()
        {
            view.ShowCreateRoomDialog(false);
            view.ClearError();
        }

        private void HandleJoinPublicRoom(long roomId)
        {
            if (!isActive) return;
            JoinByRoomIdAsync(roomId, lifetimeCts.Token).Forget();
        }

        private void HandleJoinByCode(string roomCode)
        {
            if (!isActive) return;
            JoinByCodeAsync(roomCode, lifetimeCts.Token).Forget();
        }

        private void HandleSubmitCreateRoom(CreateRoomRequest request)
        {
            if (!isActive) return;
            CreateRoomAsync(request, lifetimeCts.Token).Forget();
        }

        // ── Room join/create flows ─────────────────────────────────────────────
        private async Task JoinByRoomIdAsync(long roomId, CancellationToken ct)
        {
            view.ShowLoading(true);
            view.ClearError();
            try
            {
                // Join by code requires a code. Rooms expose their code in the list.
                // We find it by calling GetRoom (would need an additional method).
                // Best path: fetch public rooms again and find the code.
                var rooms = await lobbyService.GetPublicRoomsAsync(ct);
                var target = rooms?.Find(r => r.Id == roomId);
                if (target == null) { view.ShowError("Room not found."); return; }

                await lobbyService.JoinRoomByCodeAsync(target.RoomCode, ct);
                OnRoomJoined();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                view.ShowError($"Join failed: {ex.Message}");
            }
            finally
            {
                view.ShowLoading(false);
            }
        }

        private async Task JoinByCodeAsync(string roomCode, CancellationToken ct)
        {
            view.ShowLoading(true);
            view.ClearError();
            try
            {
                await lobbyService.JoinRoomByCodeAsync(roomCode, ct);
                OnRoomJoined();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                view.ShowError($"Join failed: {ex.Message}");
            }
            finally
            {
                view.ShowLoading(false);
            }
        }

        private async Task CreateRoomAsync(CreateRoomRequest request, CancellationToken ct)
        {
            view.ShowLoading(true);
            view.ClearError();
            try
            {
                await lobbyService.CreateRoomAsync(request, ct);
                view.ShowCreateRoomDialog(false);
                OnRoomJoined();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                view.ShowError($"Create room failed: {ex.Message}");
            }
            finally
            {
                view.ShowLoading(false);
            }
        }

        private void OnRoomJoined()
        {
            stateMachine.ChangeState(lobbyRoomStateFactory());
        }

        // ── EventBus handlers ──────────────────────────────────────────────────
        private void HandleLobbyError(LobbyErrorEvent evt)
        {
            view.ShowError(evt.Message);
        }

        private void HandleSessionExpired(SessionExpiredEvent evt)
        {
            view.ShowError("Session expired. Please restart the application.");
        }
    }
}
