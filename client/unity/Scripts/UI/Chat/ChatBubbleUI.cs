using System;
using UnityEngine;
using TMPro;
using MinigamePlatform.Chat.DTOs;

namespace MinigamePlatform.UI.Chat
{
    /// <summary>
    /// Reusable prefab component for a single chat bubble.
    /// Designed for UI object pooling with ResetUI().
    /// Wire fields to Text elements in the Inspector.
    /// </summary>
    public class ChatBubbleUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text senderLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private TMP_Text timestampLabel;
        [SerializeField] private GameObject systemMessageBadge; // shown for system/server messages

        public void Populate(ChatMessageDto message)
        {
            // Determine display name: prefer DisplayName, fall back to @Username, then "System"
            string senderName = !string.IsNullOrEmpty(message.DisplayName)
                ? message.DisplayName
                : (!string.IsNullOrEmpty(message.Username) ? $"@{message.Username}" : "System");

            if (senderLabel != null) senderLabel.text = senderName;
            if (bodyLabel != null)   bodyLabel.text   = message.Message;

            if (timestampLabel != null)
            {
                DateTime displayTime;
                if (!string.IsNullOrEmpty(message.SentAt) &&
                    DateTime.TryParse(message.SentAt, null,
                        System.Globalization.DateTimeStyles.RoundtripKind, out DateTime parsed))
                {
                    displayTime = parsed.ToLocalTime();
                }
                else
                {
                    displayTime = DateTime.Now;
                }
                timestampLabel.text = displayTime.ToString("HH:mm");
            }

            // System message: no userId (userId == 0) or no username
            bool isSystem = message.UserId == 0 || string.IsNullOrEmpty(message.Username);
            systemMessageBadge?.SetActive(isSystem);
        }

        /// <summary>
        /// Resets component state when returned to an object pool or recycled.
        /// </summary>
        public void ResetUI()
        {
            if (senderLabel != null) senderLabel.text = string.Empty;
            if (bodyLabel != null) bodyLabel.text = string.Empty;
            if (timestampLabel != null) timestampLabel.text = string.Empty;
            systemMessageBadge?.SetActive(false);
        }
    }
}
