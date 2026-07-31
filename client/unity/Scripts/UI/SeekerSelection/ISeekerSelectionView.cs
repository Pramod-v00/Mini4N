using System;
using System.Collections.Generic;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.UI.SeekerSelection
{
    public interface ISeekerSelectionView
    {
        event Action<long?> OnSelectSeekerRequested;

        void Show(bool visible);
        void UpdateCountdown(int remainingSeconds);
        void UpdatePlayerList(List<RoomPlayerResponse> players, long? currentSeekerId, bool isHost);
        void ShowError(string message);
    }
}
