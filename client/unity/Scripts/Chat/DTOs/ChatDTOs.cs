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

<<<<<<< HEAD
        [JsonProperty("displayName")]
        public string DisplayName { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }

        [JsonProperty("sentAt")]
        public string SentAt { get; set; }
=======
        /// <summary>Sender's display name (mapped from "displayName" backend field).</summary>
        [JsonProperty("displayName")]
        public string DisplayName { get; set; }

        /// <summary>Sender's @username.</summary>
        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }

        /// <summary>ISO-8601 timestamp string from the backend.</summary>
        [JsonProperty("sentAt")]
        public string SentAt { get; set; }

        /// <summary>
        /// Client-only: parsed timestamp for display formatting.
        /// Populated by the ChatService when the message is received.
        /// </summary>
        public DateTime ParsedTimestamp { get; set; }
    }

    /// <summary>Client-side enum for distinguishing system vs player chat messages.</summary>
    public enum ChatMessageType
    {
        PLAYER,
        SYSTEM
>>>>>>> a82e0a5 (feat(unity): complete milestone 3 & 4 gameplay implementation)
    }
}
