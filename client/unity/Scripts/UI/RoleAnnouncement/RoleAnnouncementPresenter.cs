using System;
using UnityEngine;
using Utilities;
using MinigamePlatform.Lobby;
using MinigamePlatform.Lobby.DTOs;
using MinigamePlatform.Lobby.Events;
using MinigamePlatform.Authentication;

namespace MinigamePlatform.UI.RoleAnnouncement
{
    /// <summary>
    /// Presenter for the Role Announcement & Hide Countdown screen.
    /// Resolves local player's role (SEEKER vs HIDER) and ticks the hide countdown.
    /// </summary>
    public class RoleAnnouncementPresenter
    {
        private readonly IRoleAnnouncementView view;
        private readonly LobbyService lobbyService;
        private readonly AuthService authService;
        private readonly EventBus eventBus;

        private bool isActive;

        public RoleAnnouncementPresenter(
            IRoleAnnouncementView view,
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

            eventBus.Subscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            eventBus.Subscribe<MatchStateChangedEvent>(HandleMatchStateChanged);

            RenderRoleAndCountdown();
        }

        public void Deactivate()
        {
            if (!isActive) return;
            isActive = false;

            eventBus.Unsubscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            eventBus.Unsubscribe<MatchStateChangedEvent>(HandleMatchStateChanged);
        }

        public void Update()
        {
            if (!isActive) return;

            var room = lobbyService.CurrentRoom;
            if (room?.HideCountdownEndsAt.HasValue == true)
            {
                var remaining = (room.HideCountdownEndsAt.Value - DateTimeOffset.UtcNow).TotalSeconds;
                int seconds = Mathf.Max(0, Mathf.CeilToInt((float)remaining));
                view.UpdateCountdown(seconds);
            }
        }

        private void RenderRoleAndCountdown()
        {
            var room = lobbyService.CurrentRoom;
            if (room == null) return;

            long localId = authService.CurrentProfile?.Id ?? 0;
            var localPlayer = room.Players?.Find(p => p.UserId == localId);

            MatchRole localRole = MatchRole.HIDER;
            if (localPlayer?.MatchRole.HasValue == true)
            {
                localRole = localPlayer.MatchRole.Value;
            }
            else if (room.SeekerUserId.HasValue && room.SeekerUserId.Value == localId)
            {
                localRole = MatchRole.SEEKER;
            }

            int remainingSeconds = 0;
            if (room.HideCountdownEndsAt.HasValue)
            {
                var remaining = (room.HideCountdownEndsAt.Value - DateTimeOffset.UtcNow).TotalSeconds;
                remainingSeconds = Mathf.Max(0, Mathf.CeilToInt((float)remaining));
            }

            view.DisplayRole(localRole, remainingSeconds);
        }

        private void HandleRoomStateUpdated(RoomStateUpdatedEvent evt) => RenderRoleAndCountdown();
        private void HandleMatchStateChanged(MatchStateChangedEvent evt) => RenderRoleAndCountdown();
    }
}
