using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Utilities;
using MinigamePlatform.Lobby.DTOs;
using MinigamePlatform.Lobby.Events;
using MinigamePlatform.Chat.DTOs;
using MinigamePlatform.Chat.Events;
using MinigamePlatform.Gameplay.DTOs;
using MinigamePlatform.Gameplay.Events;
using MinigamePlatform.Networking.Contracts;

namespace MinigamePlatform.Networking
{
    public delegate void StompEventHandler(JToken payloadToken, long roomId);

    /// <summary>
    /// Manages the STOMP protocol layer over a raw WebSocket connection.
    /// Handles CONNECT/SUBSCRIBE/UNSUBSCRIBE/SEND frames, STOMP heartbeats,
    /// subscription restoration on reconnect, and dispatching server events
    /// to the EventBus on the Unity main thread.
    /// </summary>
    public class StompClient
    {
        private readonly IWebSocketConnection webSocket;
        private readonly EventBus eventBus;

        private string accessToken;
        private readonly ConcurrentDictionary<string, string> activeSubscriptions = new ConcurrentDictionary<string, string>();
        private readonly ConcurrentDictionary<string, StompEventHandler> eventRegistry = new ConcurrentDictionary<string, StompEventHandler>();
        private int subIdCounter = 0;

        private CancellationTokenSource heartbeatCts;
        private readonly object heartbeatLock = new object();

        /// <summary>STOMP client heartbeat interval. Must be <= server heartbeat (10s).</summary>
        private const int HeartbeatIntervalMs = 10000;

        public bool IsConnected => webSocket.IsConnected;

        public event Action OnConnected;
        public event Action OnDisconnected;

        public StompClient(IWebSocketConnection webSocket, EventBus eventBus)
        {
            this.webSocket = webSocket;
            this.eventBus = eventBus;

            this.webSocket.OnConnected += HandleSocketConnected;
            this.webSocket.OnDisconnected += HandleSocketDisconnected;
            this.webSocket.OnMessageReceived += HandleSocketMessage;
            this.webSocket.OnErrorOccurred += HandleSocketError;

            RegisterDefaultHandlers();
        }

        public async Task ConnectAsync(string uri, string token, CancellationToken cancellationToken)
        {
            this.accessToken = token;
            await webSocket.ConnectAsync(uri, cancellationToken);
        }

        public async Task DisconnectAsync(CancellationToken cancellationToken)
        {
            StopHeartbeat();
            activeSubscriptions.Clear();
            if (webSocket.IsConnected)
            {
                StompFrame disconnectFrame = new StompFrame("DISCONNECT");
                try
                {
                    await webSocket.SendAsync(disconnectFrame.ToString(), cancellationToken);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[StompClient] Error sending DISCONNECT frame: {ex.Message}");
                }
            }
            await webSocket.CloseAsync(cancellationToken);
        }

        public async Task SubscribeAsync(string destination, CancellationToken cancellationToken)
        {
            string subId = $"sub-{Interlocked.Increment(ref subIdCounter)}";
            activeSubscriptions.TryAdd(destination, subId);

            if (IsConnected)
            {
                await SendSubscribeFrameAsync(destination, subId, cancellationToken);
            }
        }

        public async Task UnsubscribeAsync(string destination, CancellationToken cancellationToken)
        {
            if (activeSubscriptions.TryRemove(destination, out string subId))
            {
                if (IsConnected)
                {
                    StompFrame unsubscribeFrame = new StompFrame("UNSUBSCRIBE");
                    unsubscribeFrame.SetHeader("id", subId);
                    await webSocket.SendAsync(unsubscribeFrame.ToString(), cancellationToken);
                }
            }
        }

        public async Task SendAsync(string destination, object payload, CancellationToken cancellationToken)
        {
            if (!IsConnected)
            {
                throw new InvalidOperationException("STOMP client is not connected.");
            }

            StompFrame sendFrame = new StompFrame("SEND");
            sendFrame.SetHeader("destination", destination);
            if (payload != null)
            {
                sendFrame.Body = JsonConvert.SerializeObject(payload);
                sendFrame.SetHeader("content-type", "application/json");
            }

            await webSocket.SendAsync(sendFrame.ToString(), cancellationToken);
        }

        /// <summary>
        /// Registers a custom event handler for a named server event.
        /// Replaces any existing handler for the same event name.
        /// </summary>
        public void RegisterHandler(string eventName, StompEventHandler handler)
        {
            if (string.IsNullOrEmpty(eventName) || handler == null) return;
            eventRegistry[eventName] = handler;
        }

        public void UnregisterHandler(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            eventRegistry.TryRemove(eventName, out _);
        }

        // ── Default Handler Registration ─────────────────────────────────────

        private void RegisterDefaultHandlers()
        {
            // Room state & chat
            RegisterHandler("RoomStateSync", (payload, roomId) =>
                eventBus.Publish(new RoomStateUpdatedEvent(payload.ToObject<RoomResponse>())));

            RegisterHandler("ChatMessage", (payload, roomId) =>
                eventBus.Publish(new ChatMessageReceivedEvent(payload.ToObject<ChatMessageDto>())));

            // Player lifecycle events (payload is the userId as a raw long)
            RegisterHandler("PlayerJoined", (payload, roomId) =>
                eventBus.Publish(new PlayerJoinedEvent(roomId, payload.Value<long>())));

            RegisterHandler("PlayerLeft", (payload, roomId) =>
                eventBus.Publish(new PlayerLeftEvent(roomId, payload.Value<long>())));

            RegisterHandler("PlayerReady", (payload, roomId) =>
                eventBus.Publish(new PlayerReadyEvent(roomId, payload.Value<long>())));

            RegisterHandler("PlayerUnready", (payload, roomId) =>
                eventBus.Publish(new PlayerUnreadyEvent(roomId, payload.Value<long>())));

            RegisterHandler("HostChanged", (payload, roomId) =>
                eventBus.Publish(new HostChangedEvent(roomId, payload.Value<long>())));

            RegisterHandler("GameChanged", (payload, roomId) =>
                eventBus.Publish(new GameChangedEvent(roomId, payload.Value<string>())));

            RegisterHandler("MapChanged", (payload, roomId) =>
                eventBus.Publish(new MapChangedEvent(roomId, payload.Value<string>())));

            // Match lifecycle events
            RegisterHandler("MatchPreparing", (payload, roomId) =>
                eventBus.Publish(new MatchPreparingEvent(payload.Value<long>())));

            // MatchStarting: payload is roomId (long)
            RegisterHandler("MatchStarting", (payload, roomId) =>
                eventBus.Publish(new MatchStartingEvent(payload.Value<long>())));

            RegisterHandler("SeekerSelected", (payload, roomId) =>
                eventBus.Publish(new SeekerSelectedEvent(roomId, payload.Value<long>())));

            RegisterHandler("MapLoaded", (payload, roomId) =>
                eventBus.Publish(new MapLoadedEvent(roomId, payload.Value<long>())));

            RegisterHandler("MatchStateChanged", (payload, roomId) =>
            {
                string stateStr = payload.Value<string>("state");
                string reason = payload.Value<string>("reason");
                if (Enum.TryParse(stateStr, out MatchState state))
                {
                    eventBus.Publish(new MatchStateChangedEvent(roomId, state, reason));
                }
                else
                {
                    Debug.LogWarning($"[StompClient] Unknown MatchState value: '{stateStr}'");
                }
            });

            // Gameplay events — position/combat
            RegisterHandler("PlayerPosition", (payload, roomId) =>
            {
                var pos = payload.ToObject<PlayerPositionPayload>();
                eventBus.Publish(new PlayerPositionEvent(roomId, pos));
            });

            RegisterHandler("PlayerTagged", (payload, roomId) =>
            {
                var tagPayload = payload.ToObject<PlayerTaggedPayload>();
                eventBus.Publish(new PlayerTaggedEvent(roomId, tagPayload.TargetUserId, tagPayload.SeekerUserId));
            });

            RegisterHandler("PlayerPushed", (payload, roomId) =>
            {
                var pushPayload = payload.ToObject<PlayerPushedPayload>();
                eventBus.Publish(new PlayerPushedEvent(roomId, pushPayload));
            });

            RegisterHandler("MatchFinished", (payload, roomId) =>
            {
                var finishedPayload = payload.ToObject<MatchFinishedPayload>();
                eventBus.Publish(new MatchFinishedEvent(roomId, finishedPayload.WinnerUserId));
            });

            // Connection events
            RegisterHandler("PlayerDisconnected", (payload, roomId) =>
                eventBus.Publish(new PlayerDisconnectedEvent(roomId, payload.Value<long>())));

            RegisterHandler("PlayerReconnected", (payload, roomId) =>
                eventBus.Publish(new PlayerReconnectedEvent(roomId, payload.Value<long>())));

            // Room deletion — payload is roomId (long)
            RegisterHandler("RoomDeleted", (payload, roomId) =>
                eventBus.Publish(new RoomDeletedEvent(payload.Value<long>())));

            // Private user errors from /user/queue/errors
            RegisterHandler("Error", (payload, roomId) =>
                eventBus.Publish(new LobbyErrorEvent(payload.Value<string>("code"), payload.Value<string>("message"))));
        }

        // ── Socket Event Handlers ─────────────────────────────────────────────

        private void HandleSocketConnected()
        {
            // Fire-and-forget the async STOMP CONNECT frame; exceptions are logged.
            HandleSocketConnectedAsync().Forget("StompClient.HandleSocketConnected");
        }

        private async Task HandleSocketConnectedAsync()
        {
            StompFrame connectFrame = new StompFrame("CONNECT");
            connectFrame.SetHeader("accept-version", "1.1,1.2");
            // Inform server of our heartbeat capability (10s send, 10s expect)
            connectFrame.SetHeader("heart-beat", $"{HeartbeatIntervalMs},{HeartbeatIntervalMs}");

            if (!string.IsNullOrEmpty(accessToken))
            {
                connectFrame.SetHeader("Authorization", $"Bearer {accessToken}");
            }

            try
            {
                await webSocket.SendAsync(connectFrame.ToString(), CancellationToken.None);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StompClient] Failed to send CONNECT frame: {ex.Message}");
                await webSocket.CloseAsync(CancellationToken.None);
            }
        }

        private void HandleSocketDisconnected()
        {
            StopHeartbeat();
            OnDisconnected?.Invoke();
        }

        private void HandleSocketError(Exception ex)
        {
            Debug.LogError($"[StompClient] Socket error: {ex.Message}");
        }

        private void HandleSocketMessage(string message)
        {
            // STOMP heartbeat: server sends a bare newline
            if (message == "\n" || message == "\r\n")
            {
                return;
            }

            var frames = StompFrame.ParseFrames(message);
            foreach (StompFrame frame in frames)
            {
                switch (frame.Command)
                {
                    case "CONNECTED":
                        Debug.Log("[StompClient] STOMP Connection established.");
                        StartHeartbeat();
                        RestoreSubscriptions();
                        OnConnected?.Invoke();
                        break;
                    case "MESSAGE":
                        DispatchMessage(frame);
                        break;
                    case "ERROR":
                        Debug.LogError($"[StompClient] STOMP ERROR frame received: {frame.Body}");
                        break;
                    case "RECEIPT":
                        // Receipt frames can be used to confirm sends if receipt headers are set
                        Debug.Log($"[StompClient] RECEIPT: {frame.GetHeader("receipt-id")}");
                        break;
                    default:
                        Debug.LogWarning($"[StompClient] Unhandled STOMP command: '{frame.Command}'");
                        break;
                }
            }
        }

        private void RestoreSubscriptions()
        {
            RestoreSubscriptionsAsync().Forget("StompClient.RestoreSubscriptions");
        }

        private async Task RestoreSubscriptionsAsync()
        {
            foreach (var sub in activeSubscriptions)
            {
                try
                {
                    await SendSubscribeFrameAsync(sub.Key, sub.Value, CancellationToken.None);
                    Debug.Log($"[StompClient] Restored subscription: {sub.Key}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[StompClient] Failed to restore subscription '{sub.Key}': {ex.Message}");
                }
            }
        }

        private async Task SendSubscribeFrameAsync(string destination, string subId, CancellationToken cancellationToken)
        {
            StompFrame subscribeFrame = new StompFrame("SUBSCRIBE");
            subscribeFrame.SetHeader("id", subId);
            subscribeFrame.SetHeader("destination", destination);
            await webSocket.SendAsync(subscribeFrame.ToString(), cancellationToken);
        }

        // ── Message Dispatch ──────────────────────────────────────────────────

        private void DispatchMessage(StompFrame frame)
        {
            string destination = frame.GetHeader("destination");
            string body = frame.Body;

            if (string.IsNullOrEmpty(body)) return;

            try
            {
                JObject envelope = JObject.Parse(body);
                string contractVersion = envelope.Value<string>("contractVersion");
                string eventName = envelope.Value<string>("event");
                JToken payloadToken = envelope["payload"];

                if (contractVersion != NetworkContractVersion.Current)
                {
                    Debug.LogWarning($"[StompClient] Contract version mismatch — client: {NetworkContractVersion.Current}, server: {contractVersion}. Event: {eventName}");
                }

                long roomId = ExtractRoomId(destination);

                // Dispatch to EventBus on Unity main thread
                MainThreadDispatcher.RunOnMainThread(() =>
                {
                    RouteEvent(eventName, payloadToken, roomId);
                });
            }
            catch (JsonException ex)
            {
                Debug.LogError($"[StompClient] Failed to parse message envelope: {ex.Message}\nRaw body: {body}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StompClient] Unexpected error dispatching message: {ex.Message}");
            }
        }

        private void RouteEvent(string eventName, JToken payloadToken, long roomId)
        {
            if (payloadToken == null)
            {
                Debug.LogWarning($"[StompClient] Event '{eventName}' has null payload — ignoring.");
                return;
            }

            try
            {
                if (eventRegistry.TryGetValue(eventName, out var handler))
                {
                    handler.Invoke(payloadToken, roomId);
                }
                else
                {
                    Debug.LogWarning($"[StompClient] No handler registered for event: '{eventName}'");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StompClient] Handler for '{eventName}' threw an exception: {ex}");
            }
        }

        /// <summary>
        /// Extracts roomId from STOMP destination strings.
        /// Handles formats: /topic/room.{roomId}.state  →  parts[2] = roomId
        ///                   /app/room.{roomId}.chat    →  parts[2] = roomId
        ///                   /user/queue/errors          →  no roomId → returns 0
        /// </summary>
        private static long ExtractRoomId(string destination)
        {
            if (string.IsNullOrEmpty(destination)) return 0;

            // Expected format: /topic/room.{roomId}.suffix  or  /app/room.{roomId}.suffix
            // Split the path portion on '/' first, then '.'
            // e.g. "/topic/room.42.state" → ["", "topic", "room.42.state"]
            string[] pathParts = destination.Split('/');
            if (pathParts.Length < 3) return 0;

            // The segment "room.{roomId}.{suffix}" is the last path component
            string roomSegment = pathParts[pathParts.Length - 1];
            // For /user/queue/errors, roomSegment = "errors" — no roomId
            string[] dotParts = roomSegment.Split('.');
            // dotParts[0] = "room", dotParts[1] = roomId, dotParts[2] = suffix
            if (dotParts.Length >= 2 && long.TryParse(dotParts[1], out long roomId))
            {
                return roomId;
            }

            return 0;
        }

        // ── Heartbeat ─────────────────────────────────────────────────────────

        private void StartHeartbeat()
        {
            lock (heartbeatLock)
            {
                StopHeartbeat();
                heartbeatCts = new CancellationTokenSource();
                Task.Run(() => HeartbeatLoop(heartbeatCts.Token)).Forget("StompClient.HeartbeatLoop");
            }
        }

        private void StopHeartbeat()
        {
            lock (heartbeatLock)
            {
                if (heartbeatCts != null)
                {
                    heartbeatCts.Cancel();
                    heartbeatCts.Dispose();
                    heartbeatCts = null;
                }
            }
        }

        private async Task HeartbeatLoop(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(HeartbeatIntervalMs, cancellationToken);
                    if (IsConnected)
                    {
                        await webSocket.SendAsync("\n", CancellationToken.None);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Expected on disconnect — clean exit
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StompClient] Error in heartbeat loop: {ex.Message}");
            }
        }
    }
}
