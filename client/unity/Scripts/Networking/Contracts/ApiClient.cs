using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

namespace MinigamePlatform.Networking
{
    /// <summary>
    /// HTTP REST client for all backend API calls.
    ///
    /// Features:
    ///   - Automatic JWT token refresh on 401 (via OnTokenRefreshRequired hook)
    ///   - Exponential backoff retry for transient errors (503/504/socket failures)
    ///   - Cancellation token propagation throughout
    ///   - Custom exception hierarchy for caller error handling
    ///
    /// Threading:
    ///   UnityWebRequest must be created and awaited on the Unity main thread.
    ///   All public methods are safe to call from coroutines or async methods
    ///   running on the main thread.
    /// </summary>
    public class ApiClient
    {
        private readonly string baseUrl;
        private readonly int defaultTimeoutSeconds;
        private readonly int maxRetries;
        private readonly int initialDelayMs;

        /// <summary>
        /// Injected by AuthService. Called when a 401 is received to obtain a fresh token.
        /// Returns the new access token, or null if refresh fails.
        /// </summary>
        public Func<Task<string>> OnTokenRefreshRequired { get; set; }

        /// <summary>Raised when refresh fails and the session is permanently expired.</summary>
        public event Action OnSessionExpired;

        public ApiClient(string baseUrl, int defaultTimeoutSeconds = 30, int maxRetries = 3, int initialDelayMs = 500)
        {
            this.baseUrl = baseUrl;
            this.defaultTimeoutSeconds = defaultTimeoutSeconds;
            this.maxRetries = maxRetries;
            this.initialDelayMs = initialDelayMs;
        }

        public Task<T> GetAsync<T>(string endpoint, string token = null, CancellationToken cancellationToken = default)
            => SendWithRetryAsync<T>(endpoint, null, "GET", token, cancellationToken);

        public Task<T> PostAsync<T>(string endpoint, object payload, string token = null, CancellationToken cancellationToken = default)
            => SendWithRetryAsync<T>(endpoint, payload, "POST", token, cancellationToken);

        public Task<T> PutAsync<T>(string endpoint, object payload, string token = null, CancellationToken cancellationToken = default)
            => SendWithRetryAsync<T>(endpoint, payload, "PUT", token, cancellationToken);

        public Task<T> PatchAsync<T>(string endpoint, object payload, string token = null, CancellationToken cancellationToken = default)
            => SendWithRetryAsync<T>(endpoint, payload, "PATCH", token, cancellationToken);

        public Task<T> DeleteAsync<T>(string endpoint, string token = null, CancellationToken cancellationToken = default)
            => SendWithRetryAsync<T>(endpoint, null, "DELETE", token, cancellationToken);

        private async Task<T> SendWithRetryAsync<T>(
            string endpoint,
            object payload,
            string method,
            string token,
            CancellationToken cancellationToken)
        {
            int attempts = 0;
            int delayMs = initialDelayMs;

            while (true)
            {
                attempts++;
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    return await SendRequestInternalAsync<T>(endpoint, payload, method, token, cancellationToken);
                }
                catch (UnauthorizedException) when (OnTokenRefreshRequired != null)
                {
                    // Attempt a single token refresh then retry once (not subject to retry count limit)
                    Debug.Log("[ApiClient] 401 Unauthorized — attempting token refresh...");
                    string newToken = await OnTokenRefreshRequired.Invoke();

                    if (!string.IsNullOrEmpty(newToken))
                    {
                        Debug.Log("[ApiClient] Token refreshed — retrying original request.");
                        // Update token for this call and retry directly (bypass retry loop)
                        return await SendRequestInternalAsync<T>(endpoint, payload, method, newToken, cancellationToken);
                    }
                    else
                    {
                        Debug.LogWarning("[ApiClient] Token refresh failed — session expired.");
                        OnSessionExpired?.Invoke();
                        throw;
                    }
                }
                catch (Exception ex) when (IsTransientError(ex) && attempts < maxRetries)
                {
                    Debug.LogWarning($"[ApiClient] Transient error (attempt {attempts}/{maxRetries}): {ex.Message}. Retrying in {delayMs}ms...");
                    await Task.Delay(delayMs, cancellationToken);
                    delayMs = Math.Min(delayMs * 2, 10000); // Cap at 10s
                }
            }
        }

        private async Task<T> SendRequestInternalAsync<T>(
            string endpoint,
            object payload,
            string method,
            string token,
            CancellationToken cancellationToken)
        {
            string url = baseUrl + endpoint;

            using (var request = new UnityWebRequest(url, method))
            {
                request.timeout = defaultTimeoutSeconds;
                request.downloadHandler = new DownloadHandlerBuffer();

                if (payload != null)
                {
                    string json = JsonConvert.SerializeObject(payload);
                    byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
                    request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                    request.SetRequestHeader("Content-Type", "application/json");
                }

                if (!string.IsNullOrEmpty(token))
                {
                    request.SetRequestHeader("Authorization", $"Bearer {token}");
                }

                // UnityWebRequest must be awaited on the Unity main thread.
                // Using AsyncOperation awaiter via SendWebRequest().
                var operation = request.SendWebRequest();

                // Poll using Task.Yield so we don't block a thread-pool thread.
                // Since UnityWebRequest completion is main-thread-driven this is the correct pattern.
                while (!operation.isDone)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        request.Abort();
                        cancellationToken.ThrowIfCancellationRequested();
                    }
                    await Task.Yield();
                }

                if (request.result == UnityWebRequest.Result.ConnectionError ||
                    request.result == UnityWebRequest.Result.ProtocolError)
                {
                    HandleHttpError(request);
                }

                string responseText = request.downloadHandler.text;

                if (typeof(T) == typeof(string))
                {
                    return (T)(object)responseText;
                }

                return JsonConvert.DeserializeObject<T>(responseText);
            }
        }

        private static bool IsTransientError(Exception ex)
        {
            if (ex is InternalServerErrorException) return true;
            if (ex is ServiceUnavailableException) return true;
            if (ex is ApiException apiEx &&
                (apiEx.Message.Contains("503") || apiEx.Message.Contains("504")))
            {
                return true;
            }
            if (ex is System.Net.Sockets.SocketException) return true;
            if (ex is System.IO.IOException) return true;
            return false;
        }

        private static void HandleHttpError(UnityWebRequest request)
        {
            int statusCode = (int)request.responseCode;
            string errorText = request.downloadHandler?.text ?? string.Empty;

            switch (statusCode)
            {
                case 400: throw new BadRequestException(errorText);
                case 401: throw new UnauthorizedException(errorText);
                case 403: throw new ForbiddenException(errorText);
                case 404: throw new NotFoundException(errorText);
                case 409: throw new ConflictException(errorText);
                case 429: throw new RateLimitExceededException(errorText);
                case 500: throw new InternalServerErrorException(errorText);
                case 503: throw new ServiceUnavailableException(errorText);
                default:  throw new ApiException($"HTTP {statusCode}: {errorText}");
            }
        }
    }

    // ── Exception Hierarchy ───────────────────────────────────────────────────

    public class ApiException : Exception
    {
        public ApiException(string message) : base(message) { }
    }

    public class BadRequestException : ApiException
    {
        public BadRequestException(string message) : base(message) { }
    }

    public class UnauthorizedException : ApiException
    {
        public UnauthorizedException(string message) : base(message) { }
    }

    public class ForbiddenException : ApiException
    {
        public ForbiddenException(string message) : base(message) { }
    }

    public class NotFoundException : ApiException
    {
        public NotFoundException(string message) : base(message) { }
    }

    public class ConflictException : ApiException
    {
        public ConflictException(string message) : base(message) { }
    }

    public class RateLimitExceededException : ApiException
    {
        public RateLimitExceededException(string message) : base(message) { }
    }

    public class InternalServerErrorException : ApiException
    {
        public InternalServerErrorException(string message) : base(message) { }
    }

    public class ServiceUnavailableException : ApiException
    {
        public ServiceUnavailableException(string message) : base(message) { }
    }
}