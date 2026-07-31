using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.RoomBrowser
{
    /// <summary>
    /// MonoBehaviour implementation of IRoomBrowserView.
    /// Wire all serialized fields to the Unity Canvas in the Inspector.
    /// </summary>
    public class RoomBrowserView : MonoBehaviour, IRoomBrowserView
    {
        // ── Root ──────────────────────────────────────────────────────────────
        [Header("Root")]
        [SerializeField] private GameObject rootPanel;

        // ── Room List ─────────────────────────────────────────────────────────
        [Header("Room List")]
        [SerializeField] private Transform roomListContainer;
        [SerializeField] private GameObject roomRowPrefab;
        [SerializeField] private TMP_InputField searchInputField;
        [SerializeField] private Button searchButton;
        [SerializeField] private Button refreshButton;
        [SerializeField] private TMP_InputField joinByCodeInputField;
        [SerializeField] private Button joinByCodeButton;

        // ── Create Room Dialog ─────────────────────────────────────────────────
        [Header("Create Room Dialog")]
        [SerializeField] private GameObject createRoomDialog;
        [SerializeField] private TMP_Dropdown gameTypeDropdown;
        [SerializeField] private TMP_Dropdown mapTypeDropdown;
        [SerializeField] private TMP_Dropdown visibilityDropdown;
        [SerializeField] private TMP_InputField maxPlayersInputField;
        [SerializeField] private Button createRoomOpenButton;
        [SerializeField] private Button createRoomSubmitButton;
        [SerializeField] private Button createRoomCancelButton;

        // ── Feedback ──────────────────────────────────────────────────────────
        [Header("Feedback")]
        [SerializeField] private GameObject loadingOverlay;
        [SerializeField] private TMP_Text errorLabel;

        // ── Internal state ────────────────────────────────────────────────────
        private List<GameResponse> availableGames = new List<GameResponse>();
        private List<MapResponse> availableMaps = new List<MapResponse>();
        private readonly List<GameObject> spawnedRows = new List<GameObject>();

        // ── IRoomBrowserView events ───────────────────────────────────────────
        public event Action OnRefreshRequested;
        public event Action<string> OnSearchRequested;
        public event Action OnCreateRoomRequested;
        public event Action<long> OnJoinPublicRoomRequested;
        public event Action<string> OnJoinByCodeRequested;
        public event Action<CreateRoomRequest> OnSubmitCreateRoom;
        public event Action OnCancelCreateRoom;

        // ──────────────────────────────────────────────────────────────────────
        private void Awake()
        {
            refreshButton?.onClick.AddListener(() => OnRefreshRequested?.Invoke());
            searchButton?.onClick.AddListener(() => OnSearchRequested?.Invoke(searchInputField?.text ?? string.Empty));
            joinByCodeButton?.onClick.AddListener(() =>
            {
                string code = joinByCodeInputField?.text?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(code)) OnJoinByCodeRequested?.Invoke(code);
            });
            createRoomOpenButton?.onClick.AddListener(() => OnCreateRoomRequested?.Invoke());
            createRoomSubmitButton?.onClick.AddListener(HandleSubmitCreateRoom);
            createRoomCancelButton?.onClick.AddListener(() => OnCancelCreateRoom?.Invoke());

            // Populate static visibility dropdown
            visibilityDropdown?.ClearOptions();
            visibilityDropdown?.AddOptions(new System.Collections.Generic.List<string> { "PUBLIC", "PRIVATE" });
        }

        // ── IRoomBrowserView implementation ────────────────────────────────────
        public void Show(bool visible)
        {
            rootPanel?.SetActive(visible);
        }

        public void SetPublicRooms(List<RoomResponse> rooms)
        {
            // Clear existing rows
            foreach (var row in spawnedRows)
            {
                Destroy(row);
            }
            spawnedRows.Clear();

            if (rooms == null || roomListContainer == null || roomRowPrefab == null) return;

            string query = searchInputField?.text?.ToLowerInvariant() ?? string.Empty;

            foreach (var room in rooms)
            {
                // Client-side search filter
                bool matchesSearch = string.IsNullOrEmpty(query) ||
                    room.RoomCode.ToLowerInvariant().Contains(query) ||
                    room.HostDisplayName.ToLowerInvariant().Contains(query) ||
                    (room.SelectedGameName?.ToLowerInvariant().Contains(query) ?? false);

                if (!matchesSearch) continue;

                GameObject rowObj = Instantiate(roomRowPrefab, roomListContainer);
                spawnedRows.Add(rowObj);

                var row = rowObj.GetComponent<RoomRowUI>();
                if (row != null)
                {
                    row.Populate(room, () => OnJoinPublicRoomRequested?.Invoke(room.Id));
                }
            }
        }

        public void SetAvailableGames(List<GameResponse> games)
        {
            availableGames = games ?? new List<GameResponse>();
            if (gameTypeDropdown == null) return;

            gameTypeDropdown.ClearOptions();
            var options = new System.Collections.Generic.List<string> { "— Select Game —" };
            foreach (var g in availableGames)
            {
                options.Add(g.Name);
            }
            gameTypeDropdown.AddOptions(options);

            // Refresh map dropdown when game selection changes
            gameTypeDropdown.onValueChanged.RemoveAllListeners();
            gameTypeDropdown.onValueChanged.AddListener(OnGameDropdownChanged);
        }

        public void SetAvailableMaps(List<MapResponse> maps)
        {
            availableMaps = maps ?? new List<MapResponse>();
            RefreshMapDropdown(null);
        }

        public void ShowLoading(bool show)
        {
            loadingOverlay?.SetActive(show);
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

        public void ShowCreateRoomDialog(bool show)
        {
            createRoomDialog?.SetActive(show);
        }

        // ── Private helpers ────────────────────────────────────────────────────
        private void OnGameDropdownChanged(int index)
        {
            if (index <= 0 || index > availableGames.Count) { RefreshMapDropdown(null); return; }
            string gameTypeId = availableGames[index - 1].GameTypeId;
            RefreshMapDropdown(gameTypeId);
        }

        private void RefreshMapDropdown(string gameTypeId)
        {
            if (mapTypeDropdown == null) return;

            mapTypeDropdown.ClearOptions();
            var options = new System.Collections.Generic.List<string> { "— Select Map —" };
            foreach (var m in availableMaps)
            {
                if (gameTypeId == null || m.GameTypeId == gameTypeId)
                {
                    options.Add(m.Name);
                }
            }
            mapTypeDropdown.AddOptions(options);
        }

        private void HandleSubmitCreateRoom()
        {
            int gameIndex = (gameTypeDropdown?.value ?? 0) - 1;
            int mapIndex  = (mapTypeDropdown?.value ?? 0) - 1;
            int visIndex  = visibilityDropdown?.value ?? 0;

            if (gameIndex < 0 || gameIndex >= availableGames.Count) return;
            if (mapIndex  < 0 || mapIndex  >= availableMaps.Count)  return;

            if (!int.TryParse(maxPlayersInputField?.text, out int maxPlayers) || maxPlayers < 2 || maxPlayers > 8)
            {
                ShowError("Max players must be between 2 and 8.");
                return;
            }

            var visibility = visIndex == 0 ? RoomVisibility.PUBLIC : RoomVisibility.PRIVATE;

            var request = new CreateRoomRequest
            {
                Visibility   = visibility,
                MaxPlayers   = maxPlayers,
                GameTypeId   = availableGames[gameIndex].GameTypeId,
                MapTypeId    = availableMaps[mapIndex].MapTypeId
            };

            OnSubmitCreateRoom?.Invoke(request);
        }
    }
}
