package com.minigame.platform.room.dto;

import jakarta.validation.constraints.NotBlank;

public record SelectGameRequest(
        @NotBlank String gameTypeId
) {
}
