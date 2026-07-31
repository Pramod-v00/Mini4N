using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Utilities;
using MinigamePlatform.Networking;
using MinigamePlatform.Authentication;
using MinigamePlatform.Lobby.DTOs;
using MinigamePlatform.Lobby.Events;
using MinigamePlatform.Gameplay.DTOs;
using MinigamePlatform.Networking.Contracts;

namespace MinigamePlatform.Lobby
{
    /// <summary>
    /// High-level lobby operations: create/join/leave rooms, toggle ready,
    /// select game and map, kick players, start matches, and reconnect.
    ///
    /// Subscribes to EventBus to keep currentRoom in sync with server-driven state changes.
    /// </summary>
    public class LobbyService
    {
        private readonly ApiClient apiClient;
        private readonly StompClient stompClient;
        private readonly AuthService authService;
        private readonly EventBus eventBus;

        private RoomResponse currentRoom;
        private readonly List<string> subscribedTopics = new List<string>();

        public RoomResponse CurrentRoom => currentRoom;
        public bool IsInRoom => currentRoom != null;

        public LobbyService(ApiClient apiClient, StompClient stompClient, AuthService authService, EventBus eventBus)
        {
            this.apiClient = apiClient;
            this.stompClient = stompClient;
            this.authService = authService;
            this.eventBus = eventBus;

            // Listen to server-driven room state changes
            this.eventBus.Subscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            this.eventBus.Subscribe<RoomDeletedEvent>(HandleRoomDeleted);
            this.eventBus.Subscribe<PlayerLeftEvent>(HandlePlayerLeft);
        }

        // ── Room & Metadata Query API ─────────────────────────────────────────

        public async Task<List<RoomResponse>> GetPublicRoomsAsync(CancellationToken cancellationToken = default)
        {
            string token = authService.AccessToken;
            return await apiClient.GetAsync<List<RoomResponse>>(ApiEndpoints.RoomsPublic, token, cancellationToken);
        }

        public async Task<List<GameResponse>> GetGamesAsync(CancellationToken cancellationToken = default)
        {
            string token = authService.AccessToken;
            return await apiClient.GetAsync<List<GameResponse>>(ApiEndpoints.Games, token, cancellationToken);
        }

        public async Task<List<MapResponse>> GetMapsAsync(string gameTypeId = null, CancellationToken cancellationToken = default)
        {
            string token = authService.AccessToken;
            string endpoint = string.IsNullOrEmpty(gameTypeId)
                ? ApiEndpoints.Maps
                : $"{ApiEndpoints.Maps}?gameTypeId={gameTypeId}";
            return await apiClient.GetAsync<List<MapResponse>>(endpoint, token, cancellationToken);
        }

        // ── Room Management ───────────────────────────────────────────────────

        public async Task CreateRoomAsync(CreateRoomRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                string token = authService.AccessToken;
                RoomResponse room = await apiClient.PostAsync<RoomResponse>(ApiEndpoints.Rooms, request, token, cancellationToken);
                await EnterRoomAndSubscribeAsync(room, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("CREATE_ROOM_FAILED", ex.Message));
                throw;
            }
        }

        public async Task JoinRoomByCodeAsync(string roomCode, CancellationToken cancellationToken = default)
        {
            try
            {
                string token = authService.AccessToken;
                var request = new JoinRoomRequest { RoomCode = roomCode };
                RoomResponse room = await apiClient.PostAsync<RoomResponse>(ApiEndpoints.RoomsJoin, request, token, cancellationToken);
                await EnterRoomAndSubscribeAsync(room, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("JOIN_ROOM_FAILED", ex.Message));
                throw;
            }
        }

        public async Task LeaveRoomAsync(CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = $"{ApiEndpoints.Rooms}/{currentRoom.Id}/leave";
                // Result is ignored — cleanup always happens in finally
                await apiClient.PostAsync<RoomResponse>(endpoint, null, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                Debug.LogWarning($"[LobbyService] Leave room API call failed (local cleanup will proceed): {ex.Message}");
            }
            finally
            {
                await CleanUpRoomSessionAsync(CancellationToken.None);
            }
        }

        /// <summary>
        /// Toggles ready state via STOMP WebSocket.
        /// Uses typed ReadyPayload to guarantee camelCase JSON serialization.
        /// The REST alternative (POST /api/rooms/{id}/ready) is available via ToggleReadyRestAsync.
        /// </summary>
        public async Task ToggleReadyAsync(bool ready, CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string readyTopic = NetworkTopics.AppReady(currentRoom.Id);
                // Use typed DTO — anonymous objects serialize as PascalCase by default
                var payload = new ReadyPayload { Ready = ready };
                await stompClient.SendAsync(readyTopic, payload, cancellationToken);
            }
            catch (Exception ex)
            {
                eventBus.Publish(new LobbyErrorEvent("READY_FAILED", ex.Message));
                throw;
            }
        }

        /// <summary>
        /// REST alternative for toggling ready status (e.g. when WebSocket is unavailable).
        /// </summary>
        public async Task ToggleReadyRestAsync(bool ready, CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = $"{ApiEndpoints.Rooms}/{currentRoom.Id}/ready";
                var payload = new ReadyPayload { Ready = ready };
                currentRoom = await apiClient.PostAsync<RoomResponse>(endpoint, payload, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("READY_FAILED", ex.Message));
                throw;
            }
        }

        public async Task SelectGameAsync(string gameTypeId, CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = $"{ApiEndpoints.Rooms}/{currentRoom.Id}/game";
                var request = new SelectGameRequest { GameTypeId = gameTypeId };
                currentRoom = await apiClient.PutAsync<RoomResponse>(endpoint, request, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("SELECT_GAME_FAILED", ex.Message));
                throw;
            }
        }

        public async Task SelectMapAsync(string mapTypeId, CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = $"{ApiEndpoints.Rooms}/{currentRoom.Id}/map";
                var request = new SelectMapRequest { MapTypeId = mapTypeId };
                currentRoom = await apiClient.PutAsync<RoomResponse>(endpoint, request, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("SELECT_MAP_FAILED", ex.Message));
                throw;
            }
        }

        public async Task KickPlayerAsync(long targetUserId, CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = $"{ApiEndpoints.Rooms}/{currentRoom.Id}/kick/{targetUserId}";
                currentRoom = await apiClient.PostAsync<RoomResponse>(endpoint, null, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("KICK_FAILED", ex.Message));
                throw;
            }
        }

        public async Task TransferHostAsync(long targetUserId, CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = $"{ApiEndpoints.Rooms}/{currentRoom.Id}/transfer-host";
                // newHostUserId matches backend field name (fixed in TransferHostRequest DTO)
                var request = new TransferHostRequest { NewHostUserId = targetUserId };
                currentRoom = await apiClient.PostAsync<RoomResponse>(endpoint, request, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("TRANSFER_HOST_FAILED", ex.Message));
                throw;
            }
        }

        public async Task StartMatchAsync(CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = ApiEndpoints.RoomStart(currentRoom.Id);
                currentRoom = await apiClient.PostAsync<RoomResponse>(endpoint, null, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("START_MATCH_FAILED", ex.Message));
                throw;
            }
        }

        public async Task SelectSeekerAsync(long? userId, CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = ApiEndpoints.RoomSeeker(currentRoom.Id);
                // userId can be null — backend picks randomly if omitted
                var request = new SelectSeekerRequest { UserId = userId };
                currentRoom = await apiClient.PostAsync<RoomResponse>(endpoint, request, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("SELECT_SEEKER_FAILED", ex.Message));
                throw;
            }
        }

        public async Task ReportMapLoadedAsync(CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                // Send via STOMP (no payload needed — server uses authenticated user identity)
                string topic = NetworkTopics.AppMapLoaded(currentRoom.Id);
                await stompClient.SendAsync(topic, null, cancellationToken);
            }
            catch (Exception ex)
            {
                eventBus.Publish(new LobbyErrorEvent("REPORT_MAP_LOADED_FAILED", ex.Message));
                throw;
            }
        }

        public async Task ReturnToLobbyAsync(CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = $"{ApiEndpoints.Rooms}/{currentRoom.Id}/return-lobby";
                currentRoom = await apiClient.PostAsync<RoomResponse>(endpoint, null, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("RETURN_LOBBY_FAILED", ex.Message));
                throw;
            }
        }

        public async Task ReconnectRoomAsync(CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                string token = authService.AccessToken;
                string endpoint = ApiEndpoints.RoomReconnect(currentRoom.Id);
                currentRoom = await apiClient.PostAsync<RoomResponse>(endpoint, null, token, cancellationToken);
                Debug.Log($"[LobbyService] Reconnect succeeded for room {currentRoom.RoomCode}.");
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("RECONNECT_ROOM_FAILED", ex.Message));
                throw;
            }
        }

        // ── Internal Helpers ──────────────────────────────────────────────────

        private async Task EnterRoomAndSubscribeAsync(RoomResponse room, CancellationToken cancellationToken)
        {
            currentRoom = room;

            // Fetch the server-resolved subscription topic list for this room
            string subEndpoint = ApiEndpoints.RoomSubscriptions(room.Id);
            string token = authService.AccessToken;
            List<string> topics = await apiClient.GetAsync<List<string>>(subEndpoint, token, cancellationToken);

            foreach (string topic in topics)
            {
                await stompClient.SubscribeAsync(topic, cancellationToken);
                subscribedTopics.Add(topic);
            }

            Debug.Log($"[LobbyService] Entered room '{room.RoomCode}' and subscribed to {topics.Count} topics.");
        }

        private async Task CleanUpRoomSessionAsync(CancellationToken cancellationToken)
        {
            foreach (string topic in subscribedTopics)
            {
                try
                {
                    await stompClient.UnsubscribeAsync(topic, cancellationToken);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LobbyService] Unsubscribe failed for topic '{topic}': {ex.Message}");
                }
            }

            subscribedTopics.Clear();
            currentRoom = null;

            Debug.Log("[LobbyService] Room session cleaned up.");
        }

        // ── EventBus Handlers (Main Thread) ───────────────────────────────────

        private void HandleRoomStateUpdated(RoomStateUpdatedEvent evt)
        {
            if (currentRoom != null && evt.RoomState.Id == currentRoom.Id)
            {
                currentRoom = evt.RoomState;
            }
        }

        private void HandleRoomDeleted(RoomDeletedEvent evt)
        {
            if (currentRoom != null && currentRoom.Id == evt.RoomId)
            {
                _ = CleanUpRoomSessionAsync(CancellationToken.None);
            }
        }

        private void HandlePlayerLeft(PlayerLeftEvent evt)
        {
            // If the kicked/left player is the local user, clean up the room session
            if (currentRoom != null &&
                currentRoom.Id == evt.RoomId &&
                authService.CurrentProfile != null &&
                evt.UserId == authService.CurrentProfile.Id)
            {
                Debug.Log("[LobbyService] Local player left or was kicked from the room.");
                _ = CleanUpRoomSessionAsync(CancellationToken.None);
            }
        }
    }
}
