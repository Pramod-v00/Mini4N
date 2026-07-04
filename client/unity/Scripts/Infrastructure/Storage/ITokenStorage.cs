namespace MinigamePlatform.Infrastructure.Storage
{
    public interface ITokenStorage
    {
        void SaveTokens(string accessToken, string refreshToken);
        string GetAccessToken();
        string GetRefreshToken();
        bool HasTokens();
        void ClearTokens();
    }
}
