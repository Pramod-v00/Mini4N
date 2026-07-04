using System;
using Newtonsoft.Json;

namespace MinigamePlatform.Chat.DTOs
{
    [Serializable]
    public class ChatMessageDto
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("roomId")]
        public long RoomId { get; set; }

        [JsonProperty("userId")]
        public long UserId { get; set; }

        [JsonProperty("displayName")]
        public string DisplayName { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }

        [JsonProperty("sentAt")]
        public string SentAt { get; set; }
    }
}
