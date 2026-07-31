using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Utilities;
using MinigamePlatform.Networking;
using MinigamePlatform.Networking.Contracts;
using MinigamePlatform.Chat.DTOs;
using MinigamePlatform.Chat.Events;
using MinigamePlatform.Authentication;
using MinigamePlatform.Authentication.Events;
using MinigamePlatform.Lobby.Events;
using MinigamePlatform.Gameplay.DTOs;

namespace MinigamePlatform.Chat
{
    /// <summary>
    /// Manages room chat: sending STOMP messages, caching received messages,
    /// and raising events for the ChatPresenter to consume on the main thread.
    /// </summary>
    public class ChatService
    {
        private readonly StompClient stompClient;
        private readonly EventBus eventBus;
        private readonly AuthService authService;

        private readonly List<ChatMessageDto> messageHistory = new List<ChatMessageDto>();
        public IReadOnlyList<ChatMessageDto> MessageHistory => messageHistory;

        public event Action<ChatMessageDto> OnMessageReceived;
        public event Action OnHistoryCleared;

        public ChatService(StompClient stompClient, EventBus eventBus, AuthService authService)
        {
            this.stompClient = stompClient;
            this.eventBus    = eventBus;
            this.authService = authService;

            // Subscribe to STOMP-delivered chat events
            this.eventBus.Subscribe<ChatMessageReceivedEvent>(HandleChatMessageReceived);

            // Clear history when local player leaves a room or session ends
            this.eventBus.Subscribe<PlayerLeftEvent>(HandlePlayerLeft);
            this.eventBus.Subscribe<RoomDeletedEvent>(HandleRoomDeleted);
            this.eventBus.Subscribe<UserLoggedOutEvent>(HandleUserLoggedOut);
        }

        // ── Public API ─────────────────────────────────────────────────────────
        public async Task SendChatMessageAsync(long roomId, string text, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            try
            {
                string topic  = NetworkTopics.AppChat(roomId);
                // Use typed DTO with [JsonProperty("message")] to guarantee camelCase field name
                var payload = new ChatPayload { Message = text.Trim() };
                await stompClient.SendAsync(topic, payload, cancellationToken);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ChatService] Failed to send chat message: {ex.Message}");
                throw;
            }
        }

        public void ClearHistory()
        {
            messageHistory.Clear();
            OnHistoryCleared?.Invoke();
        }

        // ── EventBus handlers ──────────────────────────────────────────────────
        private void HandleChatMessageReceived(ChatMessageReceivedEvent evt)
        {
            var message = evt.Message;
            messageHistory.Add(message);
            OnMessageReceived?.Invoke(message);
        }

        private void HandlePlayerLeft(PlayerLeftEvent evt)
        {
            // Clear history only if the local player left
            long localId = authService.CurrentProfile?.Id ?? 0;
            if (localId != 0 && evt.UserId == localId)
            {
                ClearHistory();
            }
        }

        private void HandleRoomDeleted(RoomDeletedEvent evt)
        {
            ClearHistory();
        }

        private void HandleUserLoggedOut(UserLoggedOutEvent evt)
        {
            ClearHistory();
        }
    }
}
