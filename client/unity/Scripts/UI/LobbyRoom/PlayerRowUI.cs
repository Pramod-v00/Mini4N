using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.LobbyRoom
{
    /// <summary>
    /// Reusable prefab component for a single player row inside the Lobby Room player list.
    /// Designed for UI object pooling with ResetUI().
    /// Wire fields in the Inspector.
    /// </summary>
    public class PlayerRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text displayNameLabel;
        [SerializeField] private TMP_Text usernameLabel;
        [SerializeField] private GameObject hostBadge;
        [SerializeField] private GameObject readyIndicator;
        [SerializeField] private GameObject localBadge;          // "(You)" badge
        [SerializeField] private TMP_Text connectionStateLabel;
        [SerializeField] private TMP_Text roleLabel;             // SEEKER / HIDER

        // Host-only action buttons (hidden for non-hosts)
        [SerializeField] private Button kickButton;
        [SerializeField] private Button transferHostButton;
        [SerializeField] private Button pickSeekerButton;

        public void Populate(
            RoomPlayerResponse player,
            bool isLocal,
            bool isHostPlayer,
            Action onKick,
            Action onTransferHost,
            Action onPickSeeker)
        {
            if (displayNameLabel != null) displayNameLabel.text = player.DisplayName;
            if (usernameLabel != null)    usernameLabel.text    = $"@{player.Username}";

            if (hostBadge != null)       hostBadge.SetActive(isHostPlayer);
            if (localBadge != null)      localBadge.SetActive(isLocal);
            if (readyIndicator != null)  readyIndicator.SetActive(player.Ready);

            if (connectionStateLabel != null)
            {
                connectionStateLabel.text = player.ConnectionState switch
                {
                    PlayerConnectionState.CONNECTED    => "●",
                    PlayerConnectionState.DISCONNECTED => "○",
                    _                                  => "◌"
                };
                connectionStateLabel.color = player.ConnectionState == PlayerConnectionState.CONNECTED
                    ? new Color(0.2f, 0.8f, 0.3f)
                    : new Color(0.8f, 0.2f, 0.2f);
            }

            if (roleLabel != null)
            {
                roleLabel.text = player.MatchRole.HasValue ? player.MatchRole.Value.ToString() : string.Empty;
                roleLabel.gameObject.SetActive(player.MatchRole.HasValue);
            }

            // Wire host action buttons (visible only when the local player is host)
            kickButton?.onClick.RemoveAllListeners();
            kickButton?.onClick.AddListener(() => onKick?.Invoke());

            transferHostButton?.onClick.RemoveAllListeners();
            transferHostButton?.onClick.AddListener(() => onTransferHost?.Invoke());

            pickSeekerButton?.onClick.RemoveAllListeners();
            pickSeekerButton?.onClick.AddListener(() => onPickSeeker?.Invoke());

            // Never show kick/transfer on the local player's own row
            kickButton?.gameObject.SetActive(!isLocal);
            transferHostButton?.gameObject.SetActive(!isLocal);
            pickSeekerButton?.gameObject.SetActive(!isLocal);
        }

        /// <summary>
        /// Resets component state when returned to an object pool or recycled.
        /// </summary>
        public void ResetUI()
        {
            if (displayNameLabel != null) displayNameLabel.text = string.Empty;
            if (usernameLabel != null) usernameLabel.text = string.Empty;
            if (hostBadge != null) hostBadge.SetActive(false);
            if (readyIndicator != null) readyIndicator.SetActive(false);
            if (localBadge != null) localBadge.SetActive(false);
            if (connectionStateLabel != null) connectionStateLabel.text = string.Empty;
            if (roleLabel != null) roleLabel.gameObject.SetActive(false);

            kickButton?.onClick.RemoveAllListeners();
            transferHostButton?.onClick.RemoveAllListeners();
            pickSeekerButton?.onClick.RemoveAllListeners();
        }
    }
}
