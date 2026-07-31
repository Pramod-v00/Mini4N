using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.RoomBrowser
{
    /// <summary>
    /// Reusable prefab component that represents a single public room row
    /// in the Room Browser list. Designed for UI object pooling with ResetUI().
    /// Wire fields in Inspector.
    /// </summary>
    public class RoomRowUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text roomCodeLabel;
        [SerializeField] private TMP_Text hostLabel;
        [SerializeField] private TMP_Text gameLabel;
        [SerializeField] private TMP_Text mapLabel;
        [SerializeField] private TMP_Text playerCountLabel;
        [SerializeField] private TMP_Text matchStateLabel;
        [SerializeField] private Button joinButton;

        private Action onJoinClicked;

        public void Populate(RoomResponse room, Action onJoin)
        {
            onJoinClicked = onJoin;

            if (roomCodeLabel != null)    roomCodeLabel.text    = room.RoomCode;
            if (hostLabel != null)        hostLabel.text        = room.HostDisplayName;
            if (gameLabel != null)        gameLabel.text        = room.SelectedGameName  ?? "—";
            if (mapLabel != null)         mapLabel.text         = room.SelectedMapName   ?? "—";
            if (playerCountLabel != null) playerCountLabel.text = $"{room.Players?.Count ?? 0}/{room.MaxPlayers}";
            if (matchStateLabel != null)  matchStateLabel.text  = room.MatchState.ToString();

            joinButton?.onClick.RemoveAllListeners();
            joinButton?.onClick.AddListener(() => onJoinClicked?.Invoke());

            // Disable Join button if room is not in WAITING state
            if (joinButton != null)
            {
                joinButton.interactable = room.MatchState == MatchState.WAITING;
            }
        }

        /// <summary>
        /// Resets component state when returned to an object pool or recycled.
        /// </summary>
        public void ResetUI()
        {
            onJoinClicked = null;
            if (roomCodeLabel != null) roomCodeLabel.text = string.Empty;
            if (hostLabel != null) hostLabel.text = string.Empty;
            if (gameLabel != null) gameLabel.text = string.Empty;
            if (mapLabel != null) mapLabel.text = string.Empty;
            if (playerCountLabel != null) playerCountLabel.text = string.Empty;
            if (matchStateLabel != null) matchStateLabel.text = string.Empty;
            joinButton?.onClick.RemoveAllListeners();
        }
    }
}
