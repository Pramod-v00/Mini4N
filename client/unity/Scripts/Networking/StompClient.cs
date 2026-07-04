using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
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

namespace MinigamePlatform.Networking
{
    public class StompClient
    {
        private readonly IWebSocketConnection webSocket;
        private readonly EventBus eventBus;
        
        private string accessToken;
        private readonly ConcurrentDictionary<string, string> activeSubscriptions = new ConcurrentDictionary<string, string>();
        private int subIdCounter = 0;
        
        private CancellationTokenSource heartbeatCts;
        private readonly int heartbeatIntervalMs = 10000; // 10 seconds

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

        private async void HandleSocketConnected()
        {
            // Send CONNECT frame
            StompFrame connectFrame = new StompFrame("CONNECT");
            connectFrame.SetHeader("accept-version", "1.1,1.2");
            connectFrame.SetHeader("heart-beat", "10000,10000");
            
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
                _ = webSocket.CloseAsync(CancellationToken.None);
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
            if (message == "\n" || message == "\r\n")
            {
                // Heartbeat ping from server
                return;
            }

            List<StompFrame> frames = StompFrame.ParseFrames(message);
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
                        Debug.LogError($"[StompClient] STOMP Error received: {frame.Body}");
                        break;
                    default:
                        Debug.LogWarning($"[StompClient] Unhandled STOMP Command: {frame.Command}");
                        break;
                }
            }
        }

        private async void RestoreSubscriptions()
        {
            foreach (var sub in activeSubscriptions)
            {
                try
                {
                    await SendSubscribeFrameAsync(sub.Key, sub.Value, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[StompClient] Failed to restore subscription to {sub.Key}: {ex.Message}");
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

        private void DispatchMessage(StompFrame frame)
        {
            string destination = frame.GetHeader("destination");
            string body = frame.Body;

            if (string.IsNullOrEmpty(body)) return;

            try
            {
                // Parse standard server-to-client ContractEnvelope
                JObject envelope = JObject.Parse(body);
                string contractVersion = envelope.Value<string>("contractVersion");
                string eventName = envelope.Value<string>("event");
                JToken payloadToken = envelope["payload"];

                if (contractVersion != NetworkContractVersion.Current)
                {
                    Debug.LogWarning($"[StompClient] Contract version mismatch: client={NetworkContractVersion.Current}, server={contractVersion}");
                }

                long roomId = ExtractRoomId(destination);

                MainThreadDispatcher.RunOnMainThread(() =>
                {
                    RouteEvent(eventName, payloadToken, roomId);
                });
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StompClient] Error dispatching message: {ex.Message}. Raw body: {body}");
            }
        }

        private void RouteEvent(string eventName, JToken payloadToken, long roomId)
        {
            if (payloadToken == null) return;

            try
            {
                switch (eventName)
                {
                    case "RoomStateSync":
                        var roomState = payloadToken.ToObject<RoomResponse>();
                        eventBus.Publish(new RoomStateUpdatedEvent(roomState));
                        break;
                    case "ChatMessage":
                        var chatMsg = payloadToken.ToObject<ChatMessageDto>();
                        eventBus.Publish(new ChatMessageReceivedEvent(chatMsg));
                        break;
                    case "PlayerJoined":
                        long joinedUser = payloadToken.Value<long>();
                        eventBus.Publish(new PlayerJoinedEvent(roomId, joinedUser));
                        break;
                    case "PlayerLeft":
                        long leftUser = payloadToken.Value<long>();
                        eventBus.Publish(new PlayerLeftEvent(roomId, leftUser));
                        break;
                    case "PlayerReady":
                        long readyUser = payloadToken.Value<long>();
                        eventBus.Publish(new PlayerReadyEvent(roomId, readyUser));
                        break;
                    case "PlayerUnready":
                        long unreadyUser = payloadToken.Value<long>();
                        eventBus.Publish(new PlayerUnreadyEvent(roomId, unreadyUser));
                        break;
                    case "HostChanged":
                        long newHost = payloadToken.Value<long>();
                        eventBus.Publish(new HostChangedEvent(roomId, newHost));
                        break;
                    case "GameChanged":
                        string gameId = payloadToken.Value<string>();
                        eventBus.Publish(new GameChangedEvent(roomId, gameId));
                        break;
                    case "MapChanged":
                        string mapId = payloadToken.Value<string>();
                        eventBus.Publish(new MapChangedEvent(roomId, mapId));
                        break;
                    case "MatchPreparing":
                        long prepRoom = payloadToken.Value<long>();
                        eventBus.Publish(new MatchPreparingEvent(prepRoom));
                        break;
                    case "SeekerSelected":
                        long seekerUser = payloadToken.Value<long>();
                        eventBus.Publish(new SeekerSelectedEvent(roomId, seekerUser));
                        break;
                    case "MapLoaded":
                        long loadedUser = payloadToken.Value<long>();
                        eventBus.Publish(new MapLoadedEvent(roomId, loadedUser));
                        break;
                    case "MatchStateChanged":
                        string stateStr = payloadToken.Value<string>("state");
                        string reason = payloadToken.Value<string>("reason");
                        if (Enum.TryParse(stateStr, out MatchState state))
                        {
                            eventBus.Publish(new MatchStateChangedEvent(roomId, state, reason));
                        }
                        break;
                    case "PlayerDisconnected":
                        long discUser = payloadToken.Value<long>();
                        eventBus.Publish(new PlayerDisconnectedEvent(roomId, discUser));
                        break;
                    case "PlayerReconnected":
                        long reconUser = payloadToken.Value<long>();
                        eventBus.Publish(new PlayerReconnectedEvent(roomId, reconUser));
                        break;
                    case "RoomDeleted":
                        long deletedRoom = payloadToken.Value<long>();
                        eventBus.Publish(new RoomDeletedEvent(deletedRoom));
                        break;
                    case "Error":
                        string code = payloadToken.Value<string>("code");
                        string message = payloadToken.Value<string>("message");
                        eventBus.Publish(new LobbyErrorEvent(code, message));
                        break;
                    default:
                        Debug.LogWarning($"[StompClient] Unrecognized WebSocket event name: {eventName}");
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StompClient] Failed to deserialize or route event '{eventName}': {ex}");
            }
        }

        private long ExtractRoomId(string destination)
        {
            if (string.IsNullOrEmpty(destination)) return 0;
            string[] parts = destination.Split('.');
            if (parts.Length > 1 && long.TryParse(parts[1], out long roomId))
            {
                return roomId;
            }
            return 0;
        }

        private void StartHeartbeat()
        {
            StopHeartbeat();
            heartbeatCts = new CancellationTokenSource();
            _ = Task.Run(() => HeartbeatLoop(heartbeatCts.Token));
        }

        private void StopHeartbeat()
        {
            if (heartbeatCts != null)
            {
                heartbeatCts.Cancel();
                heartbeatCts.Dispose();
                heartbeatCts = null;
            }
        }

        private async Task HeartbeatLoop(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(heartbeatIntervalMs, cancellationToken);
                    if (IsConnected)
                    {
                        // STOMP heartbeats can be simple newlines sent over WS
                        await webSocket.SendAsync("\n", cancellationToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // clean exit
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StompClient] Error in heartbeat loop: {ex.Message}");
            }
        }
    }
}
