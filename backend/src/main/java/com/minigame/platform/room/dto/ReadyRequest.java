package com.minigame.platform.room.dto;

import jakarta.validation.constraints.NotNull;

public record ReadyRequest(
        @NotNull Boolean ready
) {
}