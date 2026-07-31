using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.SeekerSelection
{
    /// <summary>
    /// MonoBehaviour implementation of ISeekerSelectionView.
    /// Wire fields in the Unity Inspector.
    /// </summary>
    public class SeekerSelectionView : MonoBehaviour, ISeekerSelectionView
    {
        [Header("Root")]
        [SerializeField] private GameObject rootPanel;

        [Header("Header & Countdown")]
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text countdownLabel;

        [Header("Player List")]
        [SerializeField] private Transform playerListContainer;
        [SerializeField] private GameObject playerSeekerRowPrefab;
        [SerializeField] private Button randomSeekerButton;

        [Header("Error Feedback")]
        [SerializeField] private TMP_Text errorLabel;

        public event Action<long?> OnSelectSeekerRequested;

        private readonly List<GameObject> spawnedRows = new List<GameObject>();

        private void Awake()
        {
            randomSeekerButton?.onClick.AddListener(() => OnSelectSeekerRequested?.Invoke(null));
        }

        public void Show(bool visible)
        {
            if (rootPanel != null) rootPanel.SetActive(visible);
            if (!visible) ClearError();
        }

        public void UpdateCountdown(int remainingSeconds)
        {
            if (countdownLabel != null)
            {
                countdownLabel.text = remainingSeconds > 0
                    ? $"Selecting seeker in {remainingSeconds}s..."
                    : "Selecting seeker...";
            }
        }

        public void UpdatePlayerList(List<RoomPlayerResponse> players, long? currentSeekerId, bool isHost)
        {
            if (randomSeekerButton != null)
            {
                randomSeekerButton.gameObject.SetActive(isHost);
            }

            if (players == null || playerSeekerRowPrefab == null || playerListContainer == null) return;

            int neededCount = players.Count;

            // Ensure pool capacity
            while (spawnedRows.Count < neededCount)
            {
                var newRow = Instantiate(playerSeekerRowPrefab, playerListContainer);
                spawnedRows.Add(newRow);
            }

            // Update active rows
            for (int i = 0; i < spawnedRows.Count; i++)
            {
                var rowObj = spawnedRows[i];

                if (i < neededCount)
                {
                    rowObj.SetActive(true);
                    var player = players[i];

                    var nameText = rowObj.transform.Find("NameText")?.GetComponent<TMP_Text>();
                    var statusText = rowObj.transform.Find("StatusText")?.GetComponent<TMP_Text>();
                    var selectButton = rowObj.transform.Find("SelectButton")?.GetComponent<Button>();

                    if (nameText != null) nameText.text = player.DisplayName;
                    bool isSeeker = currentSeekerId.HasValue && currentSeekerId.Value == player.UserId;
                    if (statusText != null) statusText.text = isSeeker ? "★ SEEKER" : string.Empty;

                    if (selectButton != null)
                    {
                        selectButton.gameObject.SetActive(isHost);
                        selectButton.onClick.RemoveAllListeners();
                        long targetId = player.UserId;
                        selectButton.onClick.AddListener(() => OnSelectSeekerRequested?.Invoke(targetId));
                    }
                }
                else
                {
                    rowObj.SetActive(false);
                }
            }
        }

        public void ShowError(string message)
        {
            if (errorLabel != null)
            {
                errorLabel.text = message;
                errorLabel.gameObject.SetActive(!string.IsNullOrEmpty(message));
            }
        }

        private void ClearError()
        {
            if (errorLabel != null)
            {
                errorLabel.text = string.Empty;
                errorLabel.gameObject.SetActive(false);
            }
        }
    }
}
