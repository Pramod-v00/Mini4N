using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Utilities;
using MinigamePlatform.Networking;
using MinigamePlatform.Networking.Contracts;
using MinigamePlatform.Lobby;
using MinigamePlatform.Authentication;
using MinigamePlatform.Gameplay.DTOs;
using MinigamePlatform.Gameplay.Events;

namespace MinigamePlatform.Gameplay.Services
{
    /// <summary>
    /// Service responsible for transmitting player gameplay actions (heartbeat, tag, push)
    /// to the backend and listening for authoritative gameplay broadcasts.
    ///
    /// ARCHITECTURAL MANDATE:
    /// - The backend is the single source of truth.
    /// - This service ONLY sends action requests and receives backend events.
    /// - Never evaluates tag success, push success, cooldowns, or winner state locally.
    /// </summary>
    public class GameplayService
    {
        private readonly StompClient stompClient;
        private readonly ApiClient apiClient;
        private readonly AuthService authService;
        private readonly LobbyService lobbyService;
        private readonly EventBus eventBus;

        private CancellationTokenSource heartbeatCts;
        private bool isSendingHeartbeats;

        public GameplayService(
            StompClient stompClient,
            ApiClient apiClient,
            AuthService authService,
            LobbyService lobbyService,
            EventBus eventBus)
        {
            this.stompClient = stompClient;
            this.apiClient = apiClient;
            this.authService = authService;
            this.lobbyService = lobbyService;
            this.eventBus = eventBus;
        }

        // ── Action Request Transmitters ──────────────────────────────────────

        /// <summary>
        /// Sends player position heartbeat to backend.
        /// Destination: STOMP /app/room.{roomId}.heartbeat or REST POST /api/rooms/{roomId}/gameplay/heartbeat
        /// </summary>
        public async Task SendHeartbeatAsync(double x, double y, double z, CancellationToken cancellationToken = default)
        {
            var room = lobbyService.CurrentRoom;
            if (room == null) return;

            var payload = new HeartbeatPayload { X = x, Y = y, Z = z };

            if (stompClient.IsConnected)
            {
                string destination = ApiEndpoints.RoomHeartbeatStomp(room.Id);
                await stompClient.SendAsync(destination, payload, cancellationToken);
            }
            else
            {
                string token = authService.AccessToken;
                string url = ApiEndpoints.GameplayHeartbeat(room.Id);
                await apiClient.PostAsync<object>(url, payload, token, cancellationToken);
            }
        }

        /// <summary>
        /// Sends a tag request to the backend.
        /// Seeker sends target hider userId and current seeker position.
        /// The server validates range, seeker role, target role, and rate limits.
        /// </summary>
        public async Task SendTagAsync(long targetUserId, double x, double y, double z, CancellationToken cancellationToken = default)
        {
            var room = lobbyService.CurrentRoom;
            if (room == null) return;

            var payload = new TagPayload
            {
                TargetUserId = targetUserId,
                X = x,
                Y = y,
                Z = z
            };

            if (stompClient.IsConnected)
            {
                string destination = ApiEndpoints.RoomTagStomp(room.Id);
                await stompClient.SendAsync(destination, payload, cancellationToken);
            }
            else
            {
                string token = authService.AccessToken;
                string url = ApiEndpoints.GameplayTag(room.Id);
                await apiClient.PostAsync<object>(url, payload, token, cancellationToken);
            }
        }

        /// <summary>
        /// Sends a push request to the backend.
        /// Player sends target userId and physical impulse vector.
        /// The server validates range, push cooldown, and rate limits.
        /// </summary>
        public async Task SendPushAsync(long targetUserId, double impulseX, double impulseY, double impulseZ, CancellationToken cancellationToken = default)
        {
            var room = lobbyService.CurrentRoom;
            if (room == null) return;

            var payload = new PushPayload
            {
                TargetUserId = targetUserId,
                ImpulseX = impulseX,
                ImpulseY = impulseY,
                ImpulseZ = impulseZ
            };

            if (stompClient.IsConnected)
            {
                string destination = ApiEndpoints.RoomPushStomp(room.Id);
                await stompClient.SendAsync(destination, payload, cancellationToken);
            }
            else
            {
                string token = authService.AccessToken;
                string url = ApiEndpoints.GameplayPush(room.Id);
                await apiClient.PostAsync<object>(url, payload, token, cancellationToken);
            }
        }

        // ── Periodic Heartbeat Loop ──────────────────────────────────────────

        /// <summary>
        /// Starts automatic periodic position transmission during active match.
        /// </summary>
        public void StartHeartbeatLoop(Func<Vector3> getLocalPosition, int intervalMs = 2000)
        {
            StopHeartbeatLoop();
            isSendingHeartbeats = true;
            heartbeatCts = new CancellationTokenSource();
            Task.Run(() => HeartbeatRoutine(getLocalPosition, intervalMs, heartbeatCts.Token))
                .Forget("GameplayService.HeartbeatRoutine");
        }

        public void StopHeartbeatLoop()
        {
            isSendingHeartbeats = false;
            if (heartbeatCts != null)
            {
                heartbeatCts.Cancel();
                heartbeatCts.Dispose();
                heartbeatCts = null;
            }
        }

        private async Task HeartbeatRoutine(Func<Vector3> getLocalPosition, int intervalMs, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested && isSendingHeartbeats)
            {
                try
                {
                    if (getLocalPosition != null)
                    {
                        Vector3 pos = getLocalPosition();
                        await SendHeartbeatAsync(pos.x, pos.y, pos.z, cancellationToken);
                    }
                    await Task.Delay(intervalMs, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GameplayService] Heartbeat send error: {ex.Message}");
                }
            }
        }
    }
}
