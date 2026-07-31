using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using MinigamePlatform.Lobby;

namespace MinigamePlatform.Core.SceneLoading
{
    /// <summary>
    /// Handles asynchronous scene loading in Unity, reports progress,
    /// and automatically invokes LobbyService.ReportMapLoadedAsync() once the scene finishes loading.
    /// </summary>
    public class SceneLoader
    {
        private readonly MapSceneResolver mapSceneResolver;
        private readonly LobbyService lobbyService;

        public event Action<float> OnLoadProgressUpdated;
        public event Action OnLoadCompleted;

        public SceneLoader(MapSceneResolver mapSceneResolver, LobbyService lobbyService)
        {
            this.mapSceneResolver = mapSceneResolver;
            this.lobbyService = lobbyService;
        }

        /// <summary>
        /// Asynchronously loads the Unity scene associated with the given mapTypeId.
        /// Reports progress (0.0 to 1.0) and transmits the map-loaded ACK to the backend upon completion.
        /// </summary>
        public async Task LoadMapSceneAsync(string mapTypeId, CancellationToken cancellationToken = default)
        {
            string sceneName = mapSceneResolver.ResolveSceneName(mapTypeId);
            Debug.Log($"[SceneLoader] Starting asynchronous load for scene '{sceneName}' (mapTypeId: '{mapTypeId}')...");

            // Check if scene exists in build settings
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning($"[SceneLoader] Scene '{sceneName}' is not in Build Settings or cannot be loaded. Simulating load for development...");
                OnLoadProgressUpdated?.Invoke(1.0f);
                OnLoadCompleted?.Invoke();
                await ReportMapLoadedSafelyAsync(cancellationToken);
                return;
            }

            var asyncOp = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (asyncOp == null)
            {
                Debug.LogError($"[SceneLoader] LoadSceneAsync returned null for scene '{sceneName}'.");
                return;
            }

            while (!asyncOp.isDone)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    Debug.LogWarning($"[SceneLoader] Scene load for '{sceneName}' was cancelled.");
                    cancellationToken.ThrowIfCancellationRequested();
                }

                // Unity's progress goes from 0.0 to 0.9 while loading, then jumps to 1.0 when activated
                float progress = Mathf.Clamp01(asyncOp.progress / 0.9f);
                OnLoadProgressUpdated?.Invoke(progress);

                await Task.Yield();
            }

            OnLoadProgressUpdated?.Invoke(1.0f);
            OnLoadCompleted?.Invoke();
            Debug.Log($"[SceneLoader] Scene '{sceneName}' successfully loaded.");

            // Send map-loaded ACK packet to backend
            await ReportMapLoadedSafelyAsync(cancellationToken);
        }

        private async Task ReportMapLoadedSafelyAsync(CancellationToken cancellationToken)
        {
            try
            {
                Debug.Log("[SceneLoader] Sending map-loaded ACK to backend...");
                await lobbyService.ReportMapLoadedAsync(cancellationToken);
                Debug.Log("[SceneLoader] Map-loaded ACK sent successfully.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SceneLoader] Failed to send map-loaded ACK: {ex.Message}");
            }
        }
    }
}
