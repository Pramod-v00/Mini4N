using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Utilities;
using MinigamePlatform.Lobby;
using MinigamePlatform.Lobby.DTOs;
using MinigamePlatform.Lobby.Events;
using MinigamePlatform.Authentication;

namespace MinigamePlatform.UI.SeekerSelection
{
    /// <summary>
    /// Presenter for the Seeker Selection screen.
    /// Manages timer countdown to seekerSelectionDeadline, drives ISeekerSelectionView,
    /// and invokes LobbyService.SelectSeekerAsync() when a seeker is assigned.
    /// </summary>
    public class SeekerSelectionPresenter
    {
        private readonly ISeekerSelectionView view;
        private readonly LobbyService lobbyService;
        private readonly AuthService authService;
        private readonly EventBus eventBus;

        private CancellationTokenSource lifetimeCts;
        private bool isActive;

        public SeekerSelectionPresenter(
            ISeekerSelectionView view,
            LobbyService lobbyService,
            AuthService authService,
            EventBus eventBus)
        {
            this.view = view;
            this.lobbyService = lobbyService;
            this.authService = authService;
            this.eventBus = eventBus;
        }

        public void Activate()
        {
            if (isActive) return;
            isActive = true;
            lifetimeCts = new CancellationTokenSource();

            view.OnSelectSeekerRequested += HandleSelectSeekerRequested;
            eventBus.Subscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            eventBus.Subscribe<SeekerSelectedEvent>(HandleSeekerSelected);
            eventBus.Subscribe<LobbyErrorEvent>(HandleLobbyError);

            RenderCurrentRoom();
        }

        public void Deactivate()
        {
            if (!isActive) return;
            isActive = false;

            view.OnSelectSeekerRequested -= HandleSelectSeekerRequested;
            eventBus.Unsubscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            eventBus.Unsubscribe<SeekerSelectedEvent>(HandleSeekerSelected);
            eventBus.Unsubscribe<LobbyErrorEvent>(HandleLobbyError);

            lifetimeCts?.Cancel();
            lifetimeCts?.Dispose();
            lifetimeCts = null;
        }

        public void Update()
        {
            if (!isActive) return;

            var room = lobbyService.CurrentRoom;
            if (room?.SeekerSelectionDeadline.HasValue == true)
            {
                var remaining = (room.SeekerSelectionDeadline.Value - DateTimeOffset.UtcNow).TotalSeconds;
                int seconds = Mathf.Max(0, Mathf.CeilToInt((float)remaining));
                view.UpdateCountdown(seconds);
            }
        }

        private void RenderCurrentRoom()
        {
            var room = lobbyService.CurrentRoom;
            if (room == null) return;

            long localId = authService.CurrentProfile?.Id ?? 0;
            bool isHost = room.HostUserId == localId;

            view.UpdatePlayerList(room.Players, room.SeekerUserId, isHost);
        }

        private void HandleSelectSeekerRequested(long? targetUserId)
        {
            if (!isActive) return;
            SelectSeekerAsync(targetUserId, lifetimeCts.Token).Forget("SeekerSelectionPresenter.SelectSeekerAsync");
        }

        private async Task SelectSeekerAsync(long? targetUserId, CancellationToken cancellationToken)
        {
            try
            {
                await lobbyService.SelectSeekerAsync(targetUserId, cancellationToken);
            }
            catch (Exception ex)
            {
                view.ShowError($"Seeker assignment failed: {ex.Message}");
            }
        }

        private void HandleRoomStateUpdated(RoomStateUpdatedEvent evt)
        {
            RenderCurrentRoom();
        }

        private void HandleSeekerSelected(SeekerSelectedEvent evt)
        {
            RenderCurrentRoom();
        }

        private void HandleLobbyError(LobbyErrorEvent evt)
        {
            view.ShowError(evt.Message);
        }
    }
}
