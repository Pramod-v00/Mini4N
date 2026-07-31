using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.RoleAnnouncement
{
    /// <summary>
    /// MonoBehaviour implementation of IRoleAnnouncementView.
    /// Displays a full-screen banner showing "YOU ARE THE SEEKER!" or "YOU ARE A HIDER!",
    /// along with the hide countdown timer before active seeking begins.
    /// </summary>
    public class RoleAnnouncementView : MonoBehaviour, IRoleAnnouncementView
    {
        [Header("Root Panel")]
        [SerializeField] private GameObject rootPanel;

        [Header("Role Banner")]
        [SerializeField] private TMP_Text roleTitleLabel;
        [SerializeField] private TMP_Text roleInstructionLabel;
        [SerializeField] private Image bannerBackground;

        [Header("Countdown")]
        [SerializeField] private TMP_Text countdownLabel;

        [Header("Colors")]
        [SerializeField] private Color seekerColor = new Color(0.9f, 0.2f, 0.2f, 0.9f);
        [SerializeField] private Color hiderColor = new Color(0.2f, 0.6f, 0.9f, 0.9f);

        public void Show(bool visible)
        {
            if (rootPanel != null) rootPanel.SetActive(visible);
        }

        public void DisplayRole(MatchRole role, int hideCountdownSeconds)
        {
            if (role == MatchRole.SEEKER)
            {
                if (roleTitleLabel != null) roleTitleLabel.text = "YOU ARE THE SEEKER!";
                if (roleInstructionLabel != null) roleInstructionLabel.text = "Wait for hiders to hide, then tag them all!";
                if (bannerBackground != null) bannerBackground.color = seekerColor;
            }
            else
            {
                if (roleTitleLabel != null) roleTitleLabel.text = "YOU ARE A HIDER!";
                if (roleInstructionLabel != null) roleInstructionLabel.text = "Run and hide before the seeker is released!";
                if (bannerBackground != null) bannerBackground.color = hiderColor;
            }

            UpdateCountdown(hideCountdownSeconds);
        }

        public void UpdateCountdown(int remainingSeconds)
        {
            if (countdownLabel != null)
            {
                countdownLabel.text = remainingSeconds > 0
                    ? $"Seeker released in {remainingSeconds}s"
                    : "SEEKING STARTED!";
            }
        }
    }
}
