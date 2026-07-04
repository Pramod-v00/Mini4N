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
using MinigamePlatform.Networking.Contracts;

namespace MinigamePlatform.Lobby
{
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

            // Listen to server-driven room state changes from EventBus (routed by StompClient)
            this.eventBus.Subscribe<RoomStateUpdatedEvent>(HandleRoomStateUpdated);
            this.eventBus.Subscribe<RoomDeletedEvent>(HandleRoomDeleted);
            this.eventBus.Subscribe<PlayerLeftEvent>(HandlePlayerLeft);
        }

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
                await apiClient.PostAsync<RoomResponse>(endpoint, null, token, cancellationToken);
            }
            catch (ApiException ex)
            {
                Debug.LogWarning($"[LobbyService] Leave room API call failed (we will still clean up locally): {ex.Message}");
            }
            finally
            {
                await CleanUpRoomSessionAsync(cancellationToken);
            }
        }

        public async Task ToggleReadyAsync(bool ready, CancellationToken cancellationToken = default)
        {
            if (currentRoom == null) return;

            try
            {
                // Toggle ready status via STOMP /app/room.{id}.ready payload
                string readyTopic = NetworkTopics.AppReady(currentRoom.Id);
                var payload = new { ready = ready };
                await stompClient.SendAsync(readyTopic, payload, cancellationToken);
            }
            catch (Exception ex)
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
                // Can be sent via REST or WS. Let's send via STOMP mapping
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
                Debug.Log("[LobbyService] Reconnect to room API succeeded.");
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new LobbyErrorEvent("RECONNECT_ROOM_FAILED", ex.Message));
                throw;
            }
        }

        private async Task EnterRoomAndSubscribeAsync(RoomResponse room, CancellationToken cancellationToken)
        {
            currentRoom = room;

            // 1. Fetch resolved topics from server
            string subEndpoint = ApiEndpoints.RoomSubscriptions(room.Id);
            string token = authService.AccessToken;
            List<string> topics = await apiClient.GetAsync<List<string>>(subEndpoint, token, cancellationToken);

            // 2. Subscribe to each topic
            foreach (string topic in topics)
            {
                await stompClient.SubscribeAsync(topic, cancellationToken);
                subscribedTopics.Add(topic);
            }

            Debug.Log($"[LobbyService] Joined room {room.RoomCode} and subscribed to {topics.Count} topics.");
        }

        private async Task CleanUpRoomSessionAsync(CancellationToken cancellationToken)
        {
            // Unsubscribe all active room topics
            foreach (string topic in subscribedTopics)
            {
                try
                {
                    await stompClient.UnsubscribeAsync(topic, cancellationToken);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LobbyService] Unsubscribe error for topic {topic}: {ex.Message}");
                }
            }
            subscribedTopics.Clear();
            currentRoom = null;
        }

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
            // If the kicked/left player is our local user, clean up room session
            if (currentRoom != null && currentRoom.Id == evt.RoomId && authService.CurrentProfile != null && evt.UserId == authService.CurrentProfile.Id)
            {
                Debug.Log("[LobbyService] You were kicked or left the room.");
                _ = CleanUpRoomSessionAsync(CancellationToken.None);
            }
        }
    }
}
