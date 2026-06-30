package com.minigame.platform.room.dto;

import jakarta.validation.constraints.NotNull;

public record TransferHostRequest(
        @NotNull Long newHostUserId
) {
}
