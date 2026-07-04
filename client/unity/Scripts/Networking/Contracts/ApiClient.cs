using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

namespace MinigamePlatform.Networking
{
    public class ApiClient
    {
        private readonly string baseUrl;
        private readonly int defaultTimeoutSeconds;
        private readonly int maxRetries = 3;
        private readonly int initialDelayMs = 500;

        // Callback injected by AuthService to execute Token Refresh.
        // Returns the new Access Token, or null if refresh fails.
        public Func<Task<string>> OnTokenRefreshRequired { get; set; }
        
        // Event raised when the session expires permanently.
        public event Action OnSessionExpired;

        public ApiClient(string baseUrl, int defaultTimeoutSeconds = 30)
        {
            this.baseUrl = baseUrl;
            this.defaultTimeoutSeconds = defaultTimeoutSeconds;
        }

        public async Task<T> GetAsync<T>(string endpoint, string token = null, CancellationToken cancellationToken = default)
        {
            return await SendWithRetryAsync<T>(endpoint, null, "GET", token, cancellationToken);
        }

        public async Task<T> PostAsync<T>(string endpoint, object payload, string token = null, CancellationToken cancellationToken = default)
        {
            return await SendWithRetryAsync<T>(endpoint, payload, "POST", token, cancellationToken);
        }

        public async Task<T> PutAsync<T>(string endpoint, object payload, string token = null, CancellationToken cancellationToken = default)
        {
            return await SendWithRetryAsync<T>(endpoint, payload, "PUT", token, cancellationToken);
        }

        public async Task<T> PatchAsync<T>(string endpoint, object payload, string token = null, CancellationToken cancellationToken = default)
        {
            return await SendWithRetryAsync<T>(endpoint, payload, "PATCH", token, cancellationToken);
        }

        public async Task<T> DeleteAsync<T>(string endpoint, string token = null, CancellationToken cancellationToken = default)
        {
            return await SendWithRetryAsync<T>(endpoint, null, "DELETE", token, cancellationToken);
        }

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
                    // Token expired (401). Try to refresh token.
                    Debug.Log("[ApiClient] Unauthorized 401 received. Attempting token refresh...");
                    string newToken = await OnTokenRefreshRequired.Invoke();
                    
                    if (!string.IsNullOrEmpty(newToken))
                    {
                        // Retry the request exactly once with the new token
                        Debug.Log("[ApiClient] Token refresh succeeded. Retrying request with new token...");
                        return await SendRequestInternalAsync<T>(endpoint, payload, method, newToken, cancellationToken);
                    }
                    else
                    {
                        Debug.LogWarning("[ApiClient] Token refresh failed. Session expired.");
                        OnSessionExpired?.Invoke();
                        throw;
                    }
                }
                catch (Exception ex) when (IsTransientError(ex) && attempts < maxRetries)
                {
                    Debug.LogWarning($"[ApiClient] Transient error detected (attempt {attempts}/{maxRetries}): {ex.Message}. Retrying in {delayMs}ms...");
                    await Task.Delay(delayMs, cancellationToken);
                    delayMs *= 2; // Exponential backoff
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
            using (UnityWebRequest request = new UnityWebRequest(url, method))
            {
                request.timeout = defaultTimeoutSeconds;
                request.downloadHandler = new DownloadHandlerBuffer();

                if (payload != null)
                {
                    string jsonPayload = JsonConvert.SerializeObject(payload);
                    byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonPayload);
                    request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                    request.SetRequestHeader("Content-Type", "application/json");
                }

                if (!string.IsNullOrEmpty(token))
                {
                    request.SetRequestHeader("Authorization", $"Bearer {token}");
                }

                var operation = request.SendWebRequest();

                while (!operation.isDone)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        request.Abort();
                        cancellationToken.ThrowIfCancellationRequested();
                    }
                    await Task.Yield();
                }

                if (request.result == UnityWebRequest.Result.ConnectionError || request.result == UnityWebRequest.Result.ProtocolError)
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

        private bool IsTransientError(Exception ex)
        {
            // Transient issues include socket timeouts, DNS failures, server 503/504 errors
            if (ex is InternalServerErrorException) return true;
            if (ex is ApiException apiEx && (apiEx.Message.Contains("503") || apiEx.Message.Contains("504"))) return true;
            if (ex is System.Net.Sockets.SocketException || ex is System.IO.IOException) return true;
            return false;
        }

        private void HandleHttpError(UnityWebRequest request)
        {
            int statusCode = (int)request.responseCode;
            string errorText = request.downloadHandler.text;

            switch (statusCode)
            {
                case 400:
                    throw new BadRequestException(errorText);
                case 401:
                    throw new UnauthorizedException(errorText);
                case 404:
                    throw new NotFoundException(errorText);
                case 429:
                    throw new RateLimitExceededException(errorText);
                case 500:
                    throw new InternalServerErrorException(errorText);
                default:
                    throw new ApiException($"HTTP Error {statusCode}: {errorText}");
            }
        }
    }

    // Custom exception classes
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

    public class NotFoundException : ApiException
    {
        public NotFoundException(string message) : base(message) { }
    }

    public class RateLimitExceededException : ApiException
    {
        public RateLimitExceededException(string message) : base(message) { }
    }

    public class InternalServerErrorException : ApiException
    {
        public InternalServerErrorException(string message) : base(message) { }
    }
}