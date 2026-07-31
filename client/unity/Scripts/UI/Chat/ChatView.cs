using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MinigamePlatform.Chat.DTOs;

namespace MinigamePlatform.UI.Chat
{
    /// <summary>
    /// MonoBehaviour implementation of IChatView.
    /// Wire all serialized fields to the Unity Canvas in the Inspector.
    /// Supports auto-scroll, timestamps, and Enter-key send.
    /// </summary>
    public class ChatView : MonoBehaviour, IChatView
    {
        // ── Root ──────────────────────────────────────────────────────────────
        [Header("Chat Root")]
        [SerializeField] private GameObject rootPanel;

        // ── Message Feed ──────────────────────────────────────────────────────
        [Header("Message Feed")]
        [SerializeField] private Transform messageContainer;
        [SerializeField] private GameObject messageBubblePrefab;
        [SerializeField] private ScrollRect scrollRect;

        // ── Input ─────────────────────────────────────────────────────────────
        [Header("Input")]
        [SerializeField] private TMP_InputField messageInputField;
        [SerializeField] private Button sendButton;

        // ── Settings ─────────────────────────────────────────────────────────
        [Header("Settings")]
        [Tooltip("Max number of visible message bubbles before oldest are culled.")]
        [SerializeField] private int maxMessages = 100;

        // ── IChatView events ──────────────────────────────────────────────────
        public event Action<string> OnSendMessageRequested;

        // ── Internal ──────────────────────────────────────────────────────────
        private readonly Queue<GameObject> spawnedBubbles = new Queue<GameObject>();

        // ─────────────────────────────────────────────────────────────────────
        private void Awake()
        {
            sendButton?.onClick.AddListener(HandleSendClicked);

            if (messageInputField != null)
            {
                // Submit on Enter (single-line mode)
                messageInputField.onSubmit.AddListener(OnInputSubmit);
            }
        }

        // ── IChatView implementation ───────────────────────────────────────────
        public void AddMessage(ChatMessageDto message)
        {
            if (messageBubblePrefab == null || messageContainer == null) return;

            // Cull oldest bubble if at capacity
            if (spawnedBubbles.Count >= maxMessages)
            {
                var oldest = spawnedBubbles.Dequeue();
                Destroy(oldest);
            }

            var bubbleObj = Instantiate(messageBubblePrefab, messageContainer);
            spawnedBubbles.Enqueue(bubbleObj);

            var bubble = bubbleObj.GetComponent<ChatBubbleUI>();
            if (bubble != null)
            {
                bubble.Populate(message);
            }

            // Auto-scroll to bottom after layout rebuild
            StartCoroutine(ScrollToBottomNextFrame());
        }

        public void ClearHistory()
        {
            foreach (var bubble in spawnedBubbles)
            {
                Destroy(bubble);
            }
            spawnedBubbles.Clear();
        }

        public void SetInputText(string text)
        {
            if (messageInputField != null)
            {
                messageInputField.SetTextWithoutNotify(text);
            }
        }

        public void SetInputInteractable(bool interactable)
        {
            if (messageInputField != null) messageInputField.interactable = interactable;
            if (sendButton != null)        sendButton.interactable        = interactable;
        }

        // ── Private helpers ────────────────────────────────────────────────────
        private void HandleSendClicked()
        {
            string text = messageInputField?.text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(text)) return;

            OnSendMessageRequested?.Invoke(text);
            SetInputText(string.Empty);
            messageInputField?.ActivateInputField();
        }

        private void OnInputSubmit(string text)
        {
            HandleSendClicked();
        }

        private IEnumerator ScrollToBottomNextFrame()
        {
            // Wait for the layout group to rebuild before scrolling
            yield return null;
            yield return null;
            if (scrollRect != null) scrollRect.verticalNormalizedPosition = 0f;
        }
    }
}
