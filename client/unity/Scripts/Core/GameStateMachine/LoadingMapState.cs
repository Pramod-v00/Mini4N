using System;
using UnityEngine;
using MinigamePlatform.Lobby;
using MinigamePlatform.Lobby.DTOs;
using MinigamePlatform.Lobby.Events;
using MinigamePlatform.Core.SceneLoading;
using Utilities;

namespace MinigamePlatform.Core.GameStateMachine
{
    /// <summary>
    /// State entered when the match state transitions to LOADING_MAP.
    /// Uses SceneLoader to load the map scene asynchronously and send
    /// the map-loaded ACK to the server.
    /// </summary>
    public class LoadingMapState : IGameState
    {
        private readonly GameStateMachine stateMachine;
        private readonly LobbyService lobbyService;
        private readonly EventBus eventBus;
        private readonly SceneLoader sceneLoader;

        public LoadingMapState(
            GameStateMachine stateMachine,
            LobbyService lobbyService,
            EventBus eventBus,
            SceneLoader sceneLoader)
        {
            this.stateMachine = stateMachine;
            this.lobbyService = lobbyService;
            this.eventBus = eventBus;
            this.sceneLoader = sceneLoader;
        }

        public void Enter()
        {
            Debug.Log("[LoadingMapState] Entering map loading state...");
            eventBus.Subscribe<MatchStateChangedEvent>(HandleMatchStateChanged);

            string mapTypeId = lobbyService.CurrentRoom?.SelectedMapTypeId;
            StartLoadingMap(mapTypeId);
        }

        public void Exit()
        {
            Debug.Log("[LoadingMapState] Exiting map loading state.");
            eventBus.Unsubscribe<MatchStateChangedEvent>(HandleMatchStateChanged);
        }

        public void Update()
        {
        }

        private async void StartLoadingMap(string mapTypeId)
        {
            try
            {
                if (sceneLoader != null)
                {
                    await sceneLoader.LoadMapSceneAsync(mapTypeId);
                }
                else
                {
                    await lobbyService.ReportMapLoadedAsync();
                    Debug.Log("[LoadingMapState] Map loaded reported to server.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LoadingMapState] Failed to load map or report map loaded: {ex.Message}");
            }
        }

        private void HandleMatchStateChanged(MatchStateChangedEvent evt)
        {
            if (evt.State == MatchState.HIDE_COUNTDOWN || evt.State == MatchState.SEEKING)
            {
                Debug.Log($"[LoadingMapState] Match state changed to {evt.State}. Ready for active gameplay.");
            }
        }
    }
}

