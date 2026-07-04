using MinigamePlatform.Authentication.DTOs;

namespace MinigamePlatform.Authentication.Events
{
    public class UserLoggedInEvent
    {
        public UserProfileResponse Profile { get; }
        public string AccessToken { get; }

        public UserLoggedInEvent(UserProfileResponse profile, string accessToken)
        {
            Profile = profile;
            AccessToken = accessToken;
        }
    }

    public class UserLoggedOutEvent
    {
    }

    public class SessionExpiredEvent
    {
        public string Message { get; }

        public SessionExpiredEvent(string message)
        {
            Message = message;
        }
    }

    public class AuthErrorEvent
    {
        public string ErrorCode { get; }
        public string ErrorMessage { get; }

        public AuthErrorEvent(string errorCode, string errorMessage)
        {
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
        }
    }
}
