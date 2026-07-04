using MinigamePlatform.Chat.DTOs;

namespace MinigamePlatform.Chat.Events
{
    public class ChatMessageReceivedEvent
    {
        public ChatMessageDto Message { get; }

        public ChatMessageReceivedEvent(ChatMessageDto message)
        {
            Message = message;
        }
    }
}
