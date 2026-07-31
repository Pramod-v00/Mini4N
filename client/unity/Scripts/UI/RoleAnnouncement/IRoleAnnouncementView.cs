using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.RoleAnnouncement
{
    public interface IRoleAnnouncementView
    {
        void Show(bool visible);
        void DisplayRole(MatchRole role, int hideCountdownSeconds);
        void UpdateCountdown(int remainingSeconds);
    }
}
