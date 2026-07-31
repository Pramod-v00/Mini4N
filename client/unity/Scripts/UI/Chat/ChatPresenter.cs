using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Utilities;
using MinigamePlatform.Chat;
using MinigamePlatform.Chat.DTOs;
using MinigamePlatform.Authentication;
using MinigamePlatform.Lobby.Events;

namespace MinigamePlatform.UI.Chat
{
    /// <summary>
    /// Presenter for the Chat panel.
    /// Bridges IChatView with ChatService.
    /// Lives alongside LobbyRoomPresenter — both are active during the lobby room screen.
    /// </summary>
    public class ChatPresenter
    {
        private readonly IChatView view;
        private readonly ChatService chatService;
        private readonly AuthService authService;
        private readonly EventBus eventBus;

        private CancellationTokenSource lifetimeCts;
        private bool isActive;
        private long currentRoomId;

        public ChatPresenter(
            IChatView view,
            ChatService chatService,
            AuthService authService,
            EventBus eventBus)
        {
            this.view = view;
            this.chatService = chatService;
            this.authService = authService;
            this.eventBus = eventBus;
        }

        // ── Lifecycle ─────────────────────────────────────────────────────────
        /// <summary>Call when entering the lobby room with a known roomId.</summary>
        public void Activate(long roomId)
        {
            if (isActive) return;
            isActive = true;
            currentRoomId = roomId;
            lifetimeCts = new CancellationTokenSource();

            view.OnSendMessageRequested += HandleSend;

            // Wire service callbacks
            chatService.OnMessageReceived += HandleMessageReceived;
            chatService.OnHistoryCleared  += HandleHistoryCleared;

            // Replay cached history (messages received before this panel opened)
            view.ClearHistory();
            foreach (var msg in chatService.MessageHistory)
            {
                view.AddMessage(msg);
            }

            view.SetInputInteractable(true);
        }

        public void Deactivate()
        {
            if (!isActive) return;
            isActive = false;

            view.OnSendMessageRequested -= HandleSend;
            chatService.OnMessageReceived -= HandleMessageReceived;
            chatService.OnHistoryCleared  -= HandleHistoryCleared;

            lifetimeCts?.Cancel();
            lifetimeCts?.Dispose();
            lifetimeCts = null;

            view.SetInputInteractable(false);
            view.SetInputText(string.Empty);
        }

        // ── View event handler ─────────────────────────────────────────────────
        private void HandleSend(string text)
        {
            if (!isActive || string.IsNullOrWhiteSpace(text)) return;
            SendAsync(text, lifetimeCts.Token).Forget();
        }

        private async Task SendAsync(string text, CancellationToken ct)
        {
            view.SetInputInteractable(false);
            try
            {
                await chatService.SendChatMessageAsync(currentRoomId, text, ct);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ChatPresenter] Send failed: {ex.Message}");
            }
            finally
            {
                view.SetInputInteractable(isActive);
            }
        }

        // ── Service callbacks ──────────────────────────────────────────────────
        private void HandleMessageReceived(ChatMessageDto message)
        {
            view.AddMessage(message);
        }

        private void HandleHistoryCleared()
        {
            view.ClearHistory();
        }
    }
}
