using System;
using MinigamePlatform.Chat.DTOs;

namespace MinigamePlatform.UI.Chat
{
    /// <summary>
    /// View interface for the Chat panel.
    /// Implemented by ChatView MonoBehaviour.
    /// </summary>
    public interface IChatView
    {
        // ── Output methods (Presenter → View) ────────────────────────────────
        void AddMessage(ChatMessageDto message);
        void ClearHistory();
        void SetInputText(string text);
        void SetInputInteractable(bool interactable);

        // ── Input events (View → Presenter) ──────────────────────────────────
        event Action<string> OnSendMessageRequested; // text content
    }
}
