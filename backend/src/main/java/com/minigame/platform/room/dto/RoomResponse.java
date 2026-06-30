package com.minigame.platform.room.dto;

import com.minigame.platform.match.MatchState;
import com.minigame.platform.room.RoomVisibility;

import java.time.Instant;
import java.util.List;

public record RoomResponse(
        Long id,
        String roomCode,
        Long hostUserId,
        String hostDisplayName,
        int maxPlayers,
        RoomVisibility visibility,
        String selectedGameTypeId,
        String selectedGameName,
        String selectedMapTypeId,
        String selectedMapName,
        MatchState matchState,
        Long seekerUserId,
        Instant seekerSelectionDeadline,
        Instant hideCountdownEndsAt,
        Instant matchStartedAt,
        String settingsJson,
        List<RoomPlayerResponse> players
) {
}
