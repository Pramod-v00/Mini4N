package com.minigame.platform.gameplay.dto;

import jakarta.validation.constraints.NotNull;

public record TagRequest(
        @NotNull Long targetUserId,
        @NotNull Double x,
        @NotNull Double y,
        @NotNull Double z
) {
}
