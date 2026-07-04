using UnityEngine;

namespace MinigamePlatform.Infrastructure.Storage
{
    public class PlayerPrefsTokenStorage : ITokenStorage
    {
        private const string AccessTokenKey = "Mini4N_AccessToken";
        private const string RefreshTokenKey = "Mini4N_RefreshToken";

        public void SaveTokens(string accessToken, string refreshToken)
        {
            PlayerPrefs.SetString(AccessTokenKey, accessToken);
            PlayerPrefs.SetString(RefreshTokenKey, refreshToken);
            PlayerPrefs.Save();
        }

        public string GetAccessToken()
        {
            return PlayerPrefs.GetString(AccessTokenKey, string.Empty);
        }

        public string GetRefreshToken()
        {
            return PlayerPrefs.GetString(RefreshTokenKey, string.Empty);
        }

        public bool HasTokens()
        {
            return !string.IsNullOrEmpty(GetAccessToken()) && !string.IsNullOrEmpty(GetRefreshToken());
        }

        public void ClearTokens()
        {
            PlayerPrefs.DeleteKey(AccessTokenKey);
            PlayerPrefs.DeleteKey(RefreshTokenKey);
            PlayerPrefs.Save();
        }
    }
}
