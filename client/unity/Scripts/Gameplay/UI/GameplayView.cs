using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.Gameplay.UI
{
    /// <summary>
    /// MonoBehaviour implementation of IGameplayView.
    /// Wire HUD UI elements and dialogs in the Unity Inspector.
    /// </summary>
    public class GameplayView : MonoBehaviour, IGameplayView
    {
        [Header("Root HUD")]
        [SerializeField] private GameObject rootHUD;

        [Header("Role & Stats UI")]
        [SerializeField] private TMP_Text roleBadgeText;
        [SerializeField] private TMP_Text hidersCountText;

        [Header("Gameplay Controls")]
        [SerializeField] private Button tagButton;
        [SerializeField] private Button pushButton;

        [Header("Match Finished Overlay")]
        [SerializeField] private GameObject finishedOverlay;
        [SerializeField] private TMP_Text finishedTitleText;
        [SerializeField] private TMP_Text finishedSubtext;
        [SerializeField] private Button returnToLobbyButton;

        [Header("Error Toast")]
        [SerializeField] private TMP_Text errorText;

        public event Action OnTagRequested;
        public event Action<long> OnPushRequested;
        public event Action OnReturnToLobbyRequested;

        private long selectedTargetUserId;

        private void Awake()
        {
            if (tagButton != null)
            {
                tagButton.onClick.AddListener(() => OnTagRequested?.Invoke());
            }

            if (pushButton != null)
            {
                pushButton.onClick.AddListener(() => OnPushRequested?.Invoke(selectedTargetUserId));
            }

            if (returnToLobbyButton != null)
            {
                returnToLobbyButton.onClick.AddListener(() => OnReturnToLobbyRequested?.Invoke());
            }
        }

        public void Show(bool visible)
        {
            if (rootHUD != null) rootHUD.SetActive(visible);
            if (!visible)
            {
                if (finishedOverlay != null) finishedOverlay.SetActive(false);
                ClearError();
            }
        }

        public void UpdateRoleDisplay(MatchRole role)
        {
            if (roleBadgeText != null)
            {
                roleBadgeText.text = role == MatchRole.SEEKER ? "★ SEEKER" : "HIDER";
                roleBadgeText.color = role == MatchRole.SEEKER
                    ? new Color(0.9f, 0.2f, 0.2f)
                    : new Color(0.2f, 0.6f, 0.9f);
            }
        }

        public void UpdatePlayerStats(int aliveHidersCount, int totalHidersCount)
        {
            if (hidersCountText != null)
            {
                hidersCountText.text = $"Alive Hiders: {aliveHidersCount} / {totalHidersCount}";
            }
        }

        public void SetActionButtons(bool showTagButton, bool showPushButton)
        {
            if (tagButton != null) tagButton.gameObject.SetActive(showTagButton);
            if (pushButton != null) pushButton.gameObject.SetActive(showPushButton);
        }

        public void SetTagButtonInteractable(bool interactable)
        {
            if (tagButton != null) tagButton.interactable = interactable;
        }

        public void SetPushButtonInteractable(bool interactable)
        {
            if (pushButton != null) pushButton.interactable = interactable;
        }

        public void SetSelectedTargetPlayer(long targetUserId)
        {
            selectedTargetUserId = targetUserId;
        }

        public void ShowError(string message)
        {
            if (errorText != null)
            {
                errorText.text = message;
                errorText.gameObject.SetActive(!string.IsNullOrEmpty(message));
            }
        }

        public void ShowMatchFinished(long? winnerUserId, bool isLocalPlayerWinner, string message)
        {
            if (finishedOverlay != null) finishedOverlay.SetActive(true);

            if (finishedTitleText != null)
            {
                finishedTitleText.text = isLocalPlayerWinner ? "VICTORY!" : "DEFEAT!";
                finishedTitleText.color = isLocalPlayerWinner ? Color.green : Color.red;
            }

            if (finishedSubtext != null)
            {
                finishedSubtext.text = message;
            }
        }

        private void ClearError()
        {
            if (errorText != null)
            {
                errorText.text = string.Empty;
                errorText.gameObject.SetActive(false);
            }
        }
    }
}
