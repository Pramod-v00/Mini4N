using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.LobbyRoom
{
    /// <summary>
    /// MonoBehaviour implementation of ILobbyRoomView.
    /// Wire all serialized fields to Unity Canvas elements in the Inspector.
    /// </summary>
    public class LobbyRoomView : MonoBehaviour, ILobbyRoomView
    {
        // ── Root ──────────────────────────────────────────────────────────────
        [Header("Root")]
        [SerializeField] private GameObject rootPanel;

        // ── Room Header ───────────────────────────────────────────────────────
        [Header("Room Header")]
        [SerializeField] private TMP_Text roomCodeLabel;
        [SerializeField] private TMP_Text matchStateLabel;
        [SerializeField] private TMP_Text playerCountLabel;
        [SerializeField] private TMP_Text selectedGameLabel;
        [SerializeField] private TMP_Text selectedMapLabel;

        // ── Player List ───────────────────────────────────────────────────────
        [Header("Player List")]
        [SerializeField] private Transform playerListContainer;
        [SerializeField] private GameObject playerRowPrefab;

        // ── Local Player Actions ───────────────────────────────────────────────
        [Header("Local Player Actions")]
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text readyButtonLabel;
        [SerializeField] private Button leaveButton;

        // ── Host Controls ─────────────────────────────────────────────────────
        [Header("Host Controls")]
        [SerializeField] private GameObject hostControlsPanel;
        [SerializeField] private TMP_Dropdown gameDropdown;
        [SerializeField] private TMP_Dropdown mapDropdown;
        [SerializeField] private Button startMatchButton;

        // ── Feedback ──────────────────────────────────────────────────────────
        [Header("Feedback")]
        [SerializeField] private TMP_Text errorLabel;

        // ── Internal state ─────────────────────────────────────────────────────
        private List<GameResponse> availableGames = new List<GameResponse>();
        private List<MapResponse> availableMaps   = new List<MapResponse>();
        private readonly List<GameObject> spawnedRows = new List<GameObject>();
        private bool isReady = false;

        // ── ILobbyRoomView events ─────────────────────────────────────────────
        public event Action OnLeaveRequested;
        public event Action<bool> OnReadyToggled;
        public event Action OnStartMatchRequested;
        public event Action<string> OnSelectGameRequested;
        public event Action<string> OnSelectMapRequested;
        public event Action<long> OnKickPlayerRequested;
        public event Action<long> OnTransferHostRequested;
        public event Action<long?> OnSelectSeekerRequested;

        // ─────────────────────────────────────────────────────────────────────
        private void Awake()
        {
            leaveButton?.onClick.AddListener(() => OnLeaveRequested?.Invoke());

            readyButton?.onClick.AddListener(() =>
            {
                isReady = !isReady;
                UpdateReadyButtonLabel();
                OnReadyToggled?.Invoke(isReady);
            });

            startMatchButton?.onClick.AddListener(() => OnStartMatchRequested?.Invoke());

            gameDropdown?.onValueChanged.AddListener(OnGameDropdownChanged);
            mapDropdown?.onValueChanged.AddListener(OnMapDropdownChanged);
        }

        // ── ILobbyRoomView implementation ──────────────────────────────────────
        public void Show(bool visible)
        {
            rootPanel?.SetActive(visible);
        }

        public void UpdateRoomHeader(RoomResponse room)
        {
            if (roomCodeLabel != null)    roomCodeLabel.text    = $"Room: {room.RoomCode}";
            if (matchStateLabel != null)  matchStateLabel.text  = room.MatchState.ToString();
            if (playerCountLabel != null) playerCountLabel.text = $"{room.Players?.Count ?? 0}/{room.MaxPlayers} Players";
            if (selectedGameLabel != null) selectedGameLabel.text = room.SelectedGameName ?? "No game selected";
            if (selectedMapLabel != null)  selectedMapLabel.text  = room.SelectedMapName  ?? "No map selected";
        }

        public void UpdatePlayerList(List<RoomPlayerResponse> players, long localPlayerId, long hostUserId)
        {
            foreach (var row in spawnedRows) Destroy(row);
            spawnedRows.Clear();

            if (players == null || playerListContainer == null || playerRowPrefab == null) return;

            foreach (var player in players)
            {
                var rowObj = Instantiate(playerRowPrefab, playerListContainer);
                spawnedRows.Add(rowObj);

                var row = rowObj.GetComponent<PlayerRowUI>();
                if (row != null)
                {
                    bool isLocal = player.UserId == localPlayerId;
                    bool isHost  = player.UserId == hostUserId;

                    row.Populate(
                        player,
                        isLocal,
                        isHost,
                        onKick:         () => OnKickPlayerRequested?.Invoke(player.UserId),
                        onTransferHost: () => OnTransferHostRequested?.Invoke(player.UserId),
                        onPickSeeker:   () => OnSelectSeekerRequested?.Invoke(player.UserId)
                    );
                }
            }
        }

        public void SetAvailableGames(List<GameResponse> games, string selectedGameTypeId)
        {
            availableGames = games ?? new List<GameResponse>();
            if (gameDropdown == null) return;

            gameDropdown.onValueChanged.RemoveAllListeners();
            gameDropdown.ClearOptions();

            var options = new System.Collections.Generic.List<string> { "— Select Game —" };
            int selectedIndex = 0;
            for (int i = 0; i < availableGames.Count; i++)
            {
                options.Add(availableGames[i].Name);
                if (availableGames[i].GameTypeId == selectedGameTypeId) selectedIndex = i + 1;
            }
            gameDropdown.AddOptions(options);
            gameDropdown.SetValueWithoutNotify(selectedIndex);
            gameDropdown.onValueChanged.AddListener(OnGameDropdownChanged);
        }

        public void SetAvailableMaps(List<MapResponse> maps, string selectedMapTypeId)
        {
            availableMaps = maps ?? new List<MapResponse>();
            if (mapDropdown == null) return;

            mapDropdown.onValueChanged.RemoveAllListeners();
            mapDropdown.ClearOptions();

            var options = new System.Collections.Generic.List<string> { "— Select Map —" };
            int selectedIndex = 0;
            for (int i = 0; i < availableMaps.Count; i++)
            {
                options.Add(availableMaps[i].Name);
                if (availableMaps[i].MapTypeId == selectedMapTypeId) selectedIndex = i + 1;
            }
            mapDropdown.AddOptions(options);
            mapDropdown.SetValueWithoutNotify(selectedIndex);
            mapDropdown.onValueChanged.AddListener(OnMapDropdownChanged);
        }

        public void SetReadyButtonState(bool ready)
        {
            isReady = ready;
            UpdateReadyButtonLabel();
        }

        public void SetStartButtonInteractable(bool canStart)
        {
            if (startMatchButton != null) startMatchButton.interactable = canStart;
        }

        public void ShowHostControls(bool show)
        {
            hostControlsPanel?.SetActive(show);
        }

        public void ShowError(string message)
        {
            if (errorLabel != null)
            {
                errorLabel.text = message;
                errorLabel.gameObject.SetActive(true);
            }
        }

        public void ClearError()
        {
            if (errorLabel != null)
            {
                errorLabel.text = string.Empty;
                errorLabel.gameObject.SetActive(false);
            }
        }

        // ── Private helpers ────────────────────────────────────────────────────
        private void UpdateReadyButtonLabel()
        {
            if (readyButtonLabel != null)
                readyButtonLabel.text = isReady ? "Unready" : "Ready";
        }

        private void OnGameDropdownChanged(int index)
        {
            if (index <= 0 || index > availableGames.Count) return;
            OnSelectGameRequested?.Invoke(availableGames[index - 1].GameTypeId);
        }

        private void OnMapDropdownChanged(int index)
        {
            if (index <= 0 || index > availableMaps.Count) return;
            OnSelectMapRequested?.Invoke(availableMaps[index - 1].MapTypeId);
        }
    }
}
