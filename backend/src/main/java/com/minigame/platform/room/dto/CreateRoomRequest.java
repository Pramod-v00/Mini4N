package com.minigame.platform.room.dto;

import com.minigame.platform.room.RoomVisibility;
import jakarta.validation.constraints.Max;
import jakarta.validation.constraints.Min;

public record CreateRoomRequest(
        RoomVisibility visibility,
        @Min(2) @Max(8) Integer maxPlayers,
        String gameTypeId,
        String mapTypeId,
        String settingsJson
) {
}
