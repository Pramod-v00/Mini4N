package com.minigame.platform.room.dto;

import jakarta.validation.constraints.Max;
import jakarta.validation.constraints.Min;

public record UpdateRoomSettingsRequest(
        @Min(2) @Max(8) Integer maxPlayers,
        String settingsJson
) {
}
