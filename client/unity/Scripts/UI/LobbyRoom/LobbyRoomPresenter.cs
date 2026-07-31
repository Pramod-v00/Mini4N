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
using MinigamePlatform.Networking;
using MinigamePlatform.Networking.Contracts;
using MinigamePlatform.Core.GameStateMachine;

namespace MinigamePlatform.UI.LobbyRoom
{
    /// <summary>
    /// Presenter for the Lobby Room screen.
    /// Subscribes to EventBus events for real-time updates and delegates
    /// all actions to LobbyService. Resolves host vs player view state.
    /// </summary>
    public class LobbyRoomPresenter
    {
        private readonly ILobbyRoomView view;
        private readonly LobbyService lobbyService;
        private readonly AuthService authService;
        private readonly StompClient stompClient;
        private readonly EventBus eventBus;
        private readonly GameStateMachine stateMachine;
        private readonly Func<LobbyBrowserState> lobbyBrowserStateFactory;

        private CancellationTokenSource lifetimeCts;
        private bool isActive;

        // Cached game/map lists for dropdowns
        private List<GameResponse> availableGames = new List<GameResponse>();
        private List<MapResponse>  availableMaps  = new List<MapResponse>();

        public LobbyRoomPresenter(
            ILobbyRoomView view,
            LobbyService lobbyService,
            AuthService authService,
            StompClient stompClient,
            EventBus eventBus,
            GameStateMachine stateMachine,
            Func<LobbyBrowserState> lobbyBrowserStateFactory)
        {
            this.view = view;
            this.lobbyService = lobbyService;
            this.authService = authService;
            this.stompClient = stompClient;
            this.eventBus = eventBus;
            this.stateMachine = stateMachine;
            this.lobbyBrowserStateFactory = lobbyBrowserStateFactory;
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────
        public void Activate()
        {
            if (isActive) return;
            isActive = true;
            lifetimeCts = new CancellationTokenSource();

            // Wire view input events
            view.OnLeaveRequested        += HandleLeave;
            view.OnReadyToggled          += HandleReadyToggled;
            view.OnStartMatchRequested   += HandleStartMatch;
            view.OnSelectGameRequested   += HandleSelectGame;
            view.OnSelectMapRequested    += HandleSelectMap;
            view.OnKickPlayerRequested   += HandleKickPlayer;
            view.OnTransferHostRequested += HandleTransferHost;
            view.OnSelectSeekerRequested += HandleSelectSeeker;

            // Subscribe to real-time EventBus events
            eventBus.Subscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            eventBus.Subscribe<PlayerJoinedEvent>(HandlePlayerJoined);
            eventBus.Subscribe<PlayerLeftEvent>(HandlePlayerLeft);
            eventBus.Subscribe<PlayerReadyEvent>(HandlePlayerReady);
            eventBus.Subscribe<PlayerUnreadyEvent>(HandlePlayerUnready);
            eventBus.Subscribe<HostChangedEvent>(HandleHostChanged);
            eventBus.Subscribe<GameChangedEvent>(HandleGameChanged);
            eventBus.Subscribe<MapChangedEvent>(HandleMapChanged);
            eventBus.Subscribe<MatchPreparingEvent>(HandleMatchPreparing);
            eventBus.Subscribe<MatchStateChangedEvent>(HandleMatchStateChanged);
            eventBus.Subscribe<PlayerDisconnectedEvent>(HandlePlayerDisconnected);
            eventBus.Subscribe<PlayerReconnectedEvent>(HandlePlayerReconnected);
            eventBus.Subscribe<RoomDeletedEvent>(HandleRoomDeleted);
            eventBus.Subscribe<LobbyErrorEvent>(HandleLobbyError);

            // Load game/map metadata for dropdowns, then render initial state
            LoadMetadataAndRenderAsync(lifetimeCts.Token).Forget();
        }

        public void Deactivate()
        {
            if (!isActive) return;
            isActive = false;

            view.OnLeaveRequested        -= HandleLeave;
            view.OnReadyToggled          -= HandleReadyToggled;
            view.OnStartMatchRequested   -= HandleStartMatch;
            view.OnSelectGameRequested   -= HandleSelectGame;
            view.OnSelectMapRequested    -= HandleSelectMap;
            view.OnKickPlayerRequested   -= HandleKickPlayer;
            view.OnTransferHostRequested -= HandleTransferHost;
            view.OnSelectSeekerRequested -= HandleSelectSeeker;

            eventBus.Unsubscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            eventBus.Unsubscribe<PlayerJoinedEvent>(HandlePlayerJoined);
            eventBus.Unsubscribe<PlayerLeftEvent>(HandlePlayerLeft);
            eventBus.Unsubscribe<PlayerReadyEvent>(HandlePlayerReady);
            eventBus.Unsubscribe<PlayerUnreadyEvent>(HandlePlayerUnready);
            eventBus.Unsubscribe<HostChangedEvent>(HandleHostChanged);
            eventBus.Unsubscribe<GameChangedEvent>(HandleGameChanged);
            eventBus.Unsubscribe<MapChangedEvent>(HandleMapChanged);
            eventBus.Unsubscribe<MatchPreparingEvent>(HandleMatchPreparing);
            eventBus.Unsubscribe<MatchStateChangedEvent>(HandleMatchStateChanged);
            eventBus.Unsubscribe<PlayerDisconnectedEvent>(HandlePlayerDisconnected);
            eventBus.Unsubscribe<PlayerReconnectedEvent>(HandlePlayerReconnected);
            eventBus.Unsubscribe<RoomDeletedEvent>(HandleRoomDeleted);
            eventBus.Unsubscribe<LobbyErrorEvent>(HandleLobbyError);

            lifetimeCts?.Cancel();
            lifetimeCts?.Dispose();
            lifetimeCts = null;
        }

        public void Update() { /* reserved for future periodic sync */ }

        // ── Initial data load ─────────────────────────────────────────────────
        private async Task LoadMetadataAndRenderAsync(CancellationToken ct)
        {
            try
            {
                availableGames = await lobbyService.GetGamesAsync(ct);
                availableMaps  = await lobbyService.GetMapsAsync(null, ct);
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LobbyRoomPresenter] Failed to load game/map metadata: {ex.Message}");
            }

            RenderRoom(lobbyService.CurrentRoom);
        }

        // ── Full room re-render ────────────────────────────────────────────────
        private void RenderRoom(RoomResponse room)
        {
            if (room == null) return;

            long localId = authService.CurrentProfile?.Id ?? 0;
            bool isHost  = room.HostUserId == localId;

            view.ClearError();
            view.UpdateRoomHeader(room);
            view.UpdatePlayerList(room.Players, localId, room.HostUserId);
            view.ShowHostControls(isHost);
            view.SetAvailableGames(availableGames, room.SelectedGameTypeId);
            view.SetAvailableMaps(availableMaps, room.SelectedMapTypeId);

            // Reflect local player's ready state
            var localPlayer = room.Players?.Find(p => p.UserId == localId);
            view.SetReadyButtonState(localPlayer?.Ready ?? false);

            // Host can start if game and map are selected and all non-host players are ready
            bool allReady = true;
            if (room.Players != null && room.Players.Count > 0)
            {
                for (int i = 0; i < room.Players.Count; i++)
                {
                    var p = room.Players[i];
                    if (p.UserId != room.HostUserId && !p.Ready)
                    {
                        allReady = false;
                        break;
                    }
                }
            }
            else
            {
                allReady = false;
            }

            bool hasGame = !string.IsNullOrEmpty(room.SelectedGameTypeId);
            bool hasMap  = !string.IsNullOrEmpty(room.SelectedMapTypeId);
            view.SetStartButtonInteractable(isHost && allReady && hasGame && hasMap &&
                room.MatchState == MatchState.WAITING);
        }

        // ── View event handlers ────────────────────────────────────────────────
        private void HandleLeave()
        {
            if (!isActive) return;
            LeaveAsync(lifetimeCts.Token).Forget();
        }

        private async Task LeaveAsync(CancellationToken ct)
        {
            try
            {
                await lobbyService.LeaveRoomAsync(ct);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LobbyRoomPresenter] Leave error: {ex.Message}");
            }
            finally
            {
                ReturnToBrowser();
            }
        }

        private void HandleReadyToggled(bool ready)
        {
            if (!isActive) return;
            lobbyService.ToggleReadyAsync(ready, lifetimeCts.Token).Forget();
        }

        private void HandleStartMatch()
        {
            if (!isActive) return;
            lobbyService.StartMatchAsync(lifetimeCts.Token).Forget();
        }

        private void HandleSelectGame(string gameTypeId)
        {
            if (!isActive) return;
            lobbyService.SelectGameAsync(gameTypeId, lifetimeCts.Token).Forget();
        }

        private void HandleSelectMap(string mapTypeId)
        {
            if (!isActive) return;
            lobbyService.SelectMapAsync(mapTypeId, lifetimeCts.Token).Forget();
        }

        private void HandleKickPlayer(long userId)
        {
            if (!isActive) return;
            lobbyService.KickPlayerAsync(userId, lifetimeCts.Token).Forget();
        }

        private void HandleTransferHost(long userId)
        {
            if (!isActive) return;
            lobbyService.TransferHostAsync(userId, lifetimeCts.Token).Forget();
        }

        private void HandleSelectSeeker(long? userId)
        {
            if (!isActive) return;
            lobbyService.SelectSeekerAsync(userId, lifetimeCts.Token).Forget();
        }

        // ── Real-time EventBus handlers ────────────────────────────────────────
        private void HandleRoomStateUpdated(RoomStateUpdatedEvent evt)
        {
            RenderRoom(evt.RoomState);
        }

        private void HandlePlayerJoined(PlayerJoinedEvent evt)
        {
            RenderRoom(lobbyService.CurrentRoom);
        }

        private void HandlePlayerLeft(PlayerLeftEvent evt)
        {
            long localId = authService.CurrentProfile?.Id ?? 0;
            if (evt.UserId == localId)
            {
                // We were kicked
                ReturnToBrowser();
                return;
            }
            RenderRoom(lobbyService.CurrentRoom);
        }

        private void HandlePlayerReady(PlayerReadyEvent evt)       => RenderRoom(lobbyService.CurrentRoom);
        private void HandlePlayerUnready(PlayerUnreadyEvent evt)   => RenderRoom(lobbyService.CurrentRoom);
        private void HandleHostChanged(HostChangedEvent evt)        => RenderRoom(lobbyService.CurrentRoom);
        private void HandleGameChanged(GameChangedEvent evt)        => RenderRoom(lobbyService.CurrentRoom);
        private void HandleMapChanged(MapChangedEvent evt)          => RenderRoom(lobbyService.CurrentRoom);
        private void HandlePlayerDisconnected(PlayerDisconnectedEvent evt) => RenderRoom(lobbyService.CurrentRoom);
        private void HandlePlayerReconnected(PlayerReconnectedEvent evt)   => RenderRoom(lobbyService.CurrentRoom);

        private void HandleMatchPreparing(MatchPreparingEvent evt)
        {
            view.ShowError("Match is starting…");
            view.SetStartButtonInteractable(false);
        }

        private void HandleMatchStateChanged(MatchStateChangedEvent evt)
        {
            RenderRoom(lobbyService.CurrentRoom);

            // Transition out of lobby when match starts loading
            if (evt.State == MatchState.LOADING_MAP ||
                evt.State == MatchState.HIDE_COUNTDOWN ||
                evt.State == MatchState.SEEKING)
            {
                // Gameplay states will be handled in Milestone 3+
                Debug.Log($"[LobbyRoomPresenter] Match state → {evt.State}. Gameplay transition pending Milestone 3.");
            }
        }

        private void HandleRoomDeleted(RoomDeletedEvent evt)
        {
            view.ShowError("The room was closed by the host.");
            ReturnToBrowser();
        }

        private void HandleLobbyError(LobbyErrorEvent evt)
        {
            view.ShowError(evt.Message);
        }

        // ── Navigation ─────────────────────────────────────────────────────────
        private void ReturnToBrowser()
        {
            stateMachine.ChangeState(lobbyBrowserStateFactory());
        }
    }
}
