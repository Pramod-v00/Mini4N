using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Utilities;
using MinigamePlatform.Networking;
using MinigamePlatform.Authentication.DTOs;
using MinigamePlatform.Authentication.Events;
using MinigamePlatform.Infrastructure.Storage;
using MinigamePlatform.Networking.Contracts;

namespace MinigamePlatform.Authentication
{
    public class AuthService
    {
        private readonly ApiClient apiClient;
        private readonly ITokenStorage tokenStorage;
        private readonly EventBus eventBus;

        private UserProfileResponse currentProfile;
        private string currentAccessToken;
        private string currentRefreshToken;

        private CancellationTokenSource proactiveRefreshCts;
        private readonly object refreshLock = new object();
        private Task<string> activeRefreshTask = null;

        public UserProfileResponse CurrentProfile => currentProfile;
        public string AccessToken => currentAccessToken;
        public bool IsLoggedIn => !string.IsNullOrEmpty(currentAccessToken);

        public AuthService(ApiClient apiClient, ITokenStorage tokenStorage, EventBus eventBus)
        {
            this.apiClient = apiClient;
            this.tokenStorage = tokenStorage;
            this.eventBus = eventBus;

            // Wire up ApiClient hooks
            this.apiClient.OnTokenRefreshRequired = RefreshTokenOnDemandAsync;
            this.apiClient.OnSessionExpired += HandleSessionExpired;
        }

        public async Task RegisterAsync(string username, string email, string password, string displayName, CancellationToken cancellationToken = default)
        {
            try
            {
                var request = new RegisterRequest
                {
                    Username = username,
                    Email = email,
                    Password = password,
                    DisplayName = displayName
                };

                TokenResponse tokens = await apiClient.PostAsync<TokenResponse>(ApiEndpoints.AuthRegister, request, null, cancellationToken);
                await SaveSessionAndFetchProfileAsync(tokens, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new AuthErrorEvent("REGISTER_FAILED", ex.Message));
                throw;
            }
        }

        public async Task LoginAsync(string username, string password, CancellationToken cancellationToken = default)
        {
            try
            {
                var request = new LoginRequest
                {
                    Username = username,
                    Password = password
                };

                TokenResponse tokens = await apiClient.PostAsync<TokenResponse>(ApiEndpoints.AuthLogin, request, null, cancellationToken);
                await SaveSessionAndFetchProfileAsync(tokens, cancellationToken);
            }
            catch (ApiException ex)
            {
                eventBus.Publish(new AuthErrorEvent("LOGIN_FAILED", ex.Message));
                throw;
            }
        }

        public async Task<bool> TryAutoLoginAsync(CancellationToken cancellationToken = default)
        {
            if (!tokenStorage.HasTokens()) return false;

            currentAccessToken = tokenStorage.GetAccessToken();
            currentRefreshToken = tokenStorage.GetRefreshToken();

            try
            {
                // Verify credentials by fetching current user profile
                currentProfile = await apiClient.GetAsync<UserProfileResponse>(ApiEndpoints.UserMe, currentAccessToken, cancellationToken);
                
                StartProactiveRefresh(14 * 60); // Refresh accessor in 14 minutes
                eventBus.Publish(new UserLoggedInEvent(currentProfile, currentAccessToken));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AuthService] Auto-login failed, attempting immediate token refresh: {ex.Message}");
                
                // Try immediate refresh
                string token = await RefreshTokenOnDemandAsync();
                if (!string.IsNullOrEmpty(token))
                {
                    try
                    {
                        currentProfile = await apiClient.GetAsync<UserProfileResponse>(ApiEndpoints.UserMe, token, cancellationToken);
                        eventBus.Publish(new UserLoggedInEvent(currentProfile, token));
                        return true;
                    }
                    catch
                    {
                        // fallthrough to logout
                    }
                }

                HandleSessionExpired();
                return false;
            }
        }

        public void Logout()
        {
            StopProactiveRefresh();
            tokenStorage.ClearTokens();
            
            currentProfile = null;
            currentAccessToken = null;
            currentRefreshToken = null;

            eventBus.Publish(new UserLoggedOutEvent());
        }

        private async Task SaveSessionAndFetchProfileAsync(TokenResponse tokens, CancellationToken cancellationToken)
        {
            currentAccessToken = tokens.AccessToken;
            currentRefreshToken = tokens.RefreshToken;
            tokenStorage.SaveTokens(currentAccessToken, currentRefreshToken);

            // Load user profile
            currentProfile = await apiClient.GetAsync<UserProfileResponse>(ApiEndpoints.UserMe, currentAccessToken, cancellationToken);

            StartProactiveRefresh(tokens.AccessTokenExpiresInSeconds - 60);
            eventBus.Publish(new UserLoggedInEvent(currentProfile, currentAccessToken));
        }

        private Task<string> RefreshTokenOnDemandAsync()
        {
            if (!MainThreadDispatcher.IsMainThread())
            {
                var tcs = new TaskCompletionSource<string>();
                MainThreadDispatcher.RunOnMainThread(() =>
                {
                    RefreshTokenOnDemandInternalAsync().ContinueWith(t =>
                    {
                        if (t.IsFaulted) tcs.SetException(t.Exception?.InnerException ?? t.Exception);
                        else tcs.SetResult(t.Result);
                    });
                });
                return tcs.Task;
            }
            return RefreshTokenOnDemandInternalAsync();
        }

        private Task<string> RefreshTokenOnDemandInternalAsync()
        {
            lock (refreshLock)
            {
                if (activeRefreshTask != null)
                {
                    return activeRefreshTask;
                }

                activeRefreshTask = ExecuteTokenRefreshAsync();
                return activeRefreshTask;
            }
        }

        private async Task<string> ExecuteTokenRefreshAsync()
        {
            string tokenToUse = currentRefreshToken;
            if (string.IsNullOrEmpty(tokenToUse))
            {
                tokenToUse = tokenStorage.GetRefreshToken();
            }

            if (string.IsNullOrEmpty(tokenToUse))
            {
                lock (refreshLock) { activeRefreshTask = null; }
                return null;
            }

            try
            {
                var request = new RefreshTokenRequest { RefreshToken = tokenToUse };
                // Call public refresh endpoint
                TokenResponse response = await apiClient.PostAsync<TokenResponse>(ApiEndpoints.AuthRefresh, request, null, CancellationToken.None);
                
                currentAccessToken = response.AccessToken;
                currentRefreshToken = response.RefreshToken;
                tokenStorage.SaveTokens(currentAccessToken, currentRefreshToken);

                StartProactiveRefresh(response.AccessTokenExpiresInSeconds - 60);
                
                return currentAccessToken;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AuthService] Token refresh execution failed: {ex.Message}");
                return null;
            }
            finally
            {
                lock (refreshLock)
                {
                    activeRefreshTask = null;
                }
            }
        }

        private void StartProactiveRefresh(long delaySeconds)
        {
            StopProactiveRefresh();
            proactiveRefreshCts = new CancellationTokenSource();
            ProactiveRefreshLoop(delaySeconds, proactiveRefreshCts.Token).Forget();
        }

        private void StopProactiveRefresh()
        {
            if (proactiveRefreshCts != null)
            {
                proactiveRefreshCts.Cancel();
                proactiveRefreshCts.Dispose();
                proactiveRefreshCts = null;
            }
        }

        private async Task ProactiveRefreshLoop(long delaySeconds, CancellationToken cancellationToken)
        {
            try
            {
                long delayMs = Math.Max(1000, delaySeconds * 1000);
                await Task.Delay((int)delayMs, cancellationToken);

                if (!cancellationToken.IsCancellationRequested)
                {
                    Debug.Log("[AuthService] Running scheduled proactive token refresh...");
                    await RefreshTokenOnDemandAsync();
                }
            }
            catch (OperationCanceledException)
            {
                // clean exit
            }
        }

        private void HandleSessionExpired()
        {
            Logout();
            eventBus.Publish(new SessionExpiredEvent("Your session has expired. Please log in again."));
        }
    }
}
