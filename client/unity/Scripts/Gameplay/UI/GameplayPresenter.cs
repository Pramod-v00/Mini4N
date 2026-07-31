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
using MinigamePlatform.Gameplay.DTOs;
using MinigamePlatform.Gameplay.Events;
using MinigamePlatform.Gameplay.Services;
using MinigamePlatform.Core.GameStateMachine;

namespace MinigamePlatform.Gameplay.UI
{
    /// <summary>
    /// Presenter for the active gameplay phase (SEEKING & FINISHED).
    /// Binds IGameplayView with GameplayService and EventBus.
    ///
    /// STRICT RULE ENFORCEMENT:
    /// - Never determines winners, tag hits, push success, or cooldowns locally.
    /// - Operates strictly as a passive responder to backend events.
    /// </summary>
    public class GameplayPresenter
    {
        private readonly IGameplayView view;
        private readonly GameplayService gameplayService;
        private readonly LobbyService lobbyService;
        private readonly AuthService authService;
        private readonly EventBus eventBus;
        private readonly GameStateMachine stateMachine;
        private readonly Func<LobbyRoomState> lobbyRoomStateFactory;

        private CancellationTokenSource lifetimeCts;
        private bool isActive;
        private Vector3 localPlayerPosition;

        public GameplayPresenter(
            IGameplayView view,
            GameplayService gameplayService,
            LobbyService lobbyService,
            AuthService authService,
            EventBus eventBus,
            GameStateMachine stateMachine,
            Func<LobbyRoomState> lobbyRoomStateFactory)
        {
            this.view = view;
            this.gameplayService = gameplayService;
            this.lobbyService = lobbyService;
            this.authService = authService;
            this.eventBus = eventBus;
            this.stateMachine = stateMachine;
            this.lobbyRoomStateFactory = lobbyRoomStateFactory;
        }

        public void Activate()
        {
            if (isActive) return;
            isActive = true;
            lifetimeCts = new CancellationTokenSource();

            view.OnTagRequested += HandleTagRequested;
            view.OnPushRequested += HandlePushRequested;
            view.OnReturnToLobbyRequested += HandleReturnToLobbyRequested;

            eventBus.Subscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            eventBus.Subscribe<PlayerTaggedEvent>(HandlePlayerTagged);
            eventBus.Subscribe<PlayerPushedEvent>(HandlePlayerPushed);
            eventBus.Subscribe<MatchFinishedEvent>(HandleMatchFinished);
            eventBus.Subscribe<LobbyErrorEvent>(HandleLobbyError);

            RenderGameplayHUD();
        }

        public void Deactivate()
        {
            if (!isActive) return;
            isActive = false;

            view.OnTagRequested -= HandleTagRequested;
            view.OnPushRequested -= HandlePushRequested;
            view.OnReturnToLobbyRequested -= HandleReturnToLobbyRequested;

            eventBus.Unsubscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            eventBus.Unsubscribe<PlayerTaggedEvent>(HandlePlayerTagged);
            eventBus.Unsubscribe<PlayerPushedEvent>(HandlePlayerPushed);
            eventBus.Unsubscribe<MatchFinishedEvent>(HandleMatchFinished);
            eventBus.Unsubscribe<LobbyErrorEvent>(HandleLobbyError);

            lifetimeCts?.Cancel();
            lifetimeCts?.Dispose();
            lifetimeCts = null;
        }

        public void SetLocalPlayerPosition(Vector3 position)
        {
            localPlayerPosition = position;
        }

        public Vector3 GetLocalPlayerPosition() => localPlayerPosition;

        private void RenderGameplayHUD()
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

            view.UpdateRoleDisplay(localRole);

            // Calculate hider counts from room player list
            int totalHiders = 0;
            int aliveHiders = 0;

            if (room.Players != null)
            {
                for (int i = 0; i < room.Players.Count; i++)
                {
                    var p = room.Players[i];
                    if (p.MatchRole == MatchRole.HIDER || (room.SeekerUserId.HasValue && p.UserId != room.SeekerUserId.Value))
                    {
                        totalHiders++;
                        if (!p.Eliminated) aliveHiders++;
                    }
                }
            }

            view.UpdatePlayerStats(aliveHiders, totalHiders);
            view.SetActionButtons(showTagButton: localRole == MatchRole.SEEKER, showPushButton: localRole == MatchRole.HIDER);
        }

        // ── View Event Handlers ──────────────────────────────────────────────

        private void HandleTagRequested()
        {
            if (!isActive) return;

            var room = lobbyService.CurrentRoom;
            if (room?.Players == null) return;

            // Find closest active hider to tag
            long localId = authService.CurrentProfile?.Id ?? 0;
            long targetId = 0;

            foreach (var p in room.Players)
            {
                if (p.UserId != localId && !p.Eliminated)
                {
                    targetId = p.UserId;
                    break;
                }
            }

            if (targetId == 0)
            {
                view.ShowError("No active target in range!");
                return;
            }

            // Transmit action request to backend for authoritative verification
            gameplayService.SendTagAsync(targetId, localPlayerPosition.x, localPlayerPosition.y, localPlayerPosition.z, lifetimeCts.Token)
                .Forget("GameplayPresenter.SendTagAsync");
        }

        private void HandlePushRequested(long targetUserId)
        {
            if (!isActive) return;

            if (targetUserId == 0)
            {
                var room = lobbyService.CurrentRoom;
                if (room?.Players != null)
                {
                    long localId = authService.CurrentProfile?.Id ?? 0;
                    foreach (var p in room.Players)
                    {
                        if (p.UserId != localId)
                        {
                            targetUserId = p.UserId;
                            break;
                        }
                    }
                }
            }

            if (targetUserId == 0)
            {
                view.ShowError("No target selected to push!");
                return;
            }

            // Transmit push request to backend
            Vector3 impulse = localPlayerPosition.normalized * 3f;
            gameplayService.SendPushAsync(targetUserId, impulse.x, impulse.y, impulse.z, lifetimeCts.Token)
                .Forget("GameplayPresenter.SendPushAsync");
        }

        private void HandleReturnToLobbyRequested()
        {
            if (lobbyRoomStateFactory != null)
            {
                stateMachine.ChangeState(lobbyRoomStateFactory());
            }
        }

        // ── Real-Time EventBus Handlers (Backend Events Only) ────────────────

        private void HandleRoomStateUpdated(RoomStateUpdatedEvent evt)
        {
            RenderGameplayHUD();
        }

        private void HandlePlayerTagged(PlayerTaggedEvent evt)
        {
            RenderGameplayHUD();

            long localId = authService.CurrentProfile?.Id ?? 0;
            if (evt.TargetUserId == localId)
            {
                view.ShowError("You have been tagged!");
            }
        }

        private void HandlePlayerPushed(PlayerPushedEvent evt)
        {
            long localId = authService.CurrentProfile?.Id ?? 0;
            if (evt.Push != null && evt.Push.TargetUserId == localId)
            {
                view.ShowError("You were pushed!");
            }
        }

        private void HandleMatchFinished(MatchFinishedEvent evt)
        {
            long localId = authService.CurrentProfile?.Id ?? 0;
            bool isLocalWinner = evt.WinnerUserId == localId;

            var room = lobbyService.CurrentRoom;
            string winnerName = "Hiders";
            if (evt.WinnerUserId == room?.SeekerUserId)
            {
                winnerName = "The Seeker";
            }

            string subtext = $"Match Over! Winner: {winnerName}";
            view.ShowMatchFinished(evt.WinnerUserId, isLocalWinner, subtext);
        }

        private void HandleLobbyError(LobbyErrorEvent evt)
        {
            view.ShowError($"[{evt.Code}] {evt.Message}");
        }
    }
}
