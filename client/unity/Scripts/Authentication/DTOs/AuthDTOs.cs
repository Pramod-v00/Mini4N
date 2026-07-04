using System;
using Newtonsoft.Json;

namespace MinigamePlatform.Authentication.DTOs
{
    [Serializable]
    public class RegisterRequest
    {
        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("password")]
        public string Password { get; set; }

        [JsonProperty("displayName")]
        public string DisplayName { get; set; }
    }

    [Serializable]
    public class LoginRequest
    {
        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("password")]
        public string Password { get; set; }
    }

    [Serializable]
    public class RefreshTokenRequest
    {
        [JsonProperty("refreshToken")]
        public string RefreshToken { get; set; }
    }

    [Serializable]
    public class TokenResponse
    {
        [JsonProperty("accessToken")]
        public string AccessToken { get; set; }

        [JsonProperty("refreshToken")]
        public string RefreshToken { get; set; }

        [JsonProperty("accessTokenExpiresInSeconds")]
        public long AccessTokenExpiresInSeconds { get; set; }

        [JsonProperty("refreshTokenExpiresInSeconds")]
        public long RefreshTokenExpiresInSeconds { get; set; }
    }

    [Serializable]
    public class UserProfileResponse
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }

        [JsonProperty("displayName")]
        public string DisplayName { get; set; }

        [JsonProperty("createdAt")]
        public string CreatedAt { get; set; }
    }
}
