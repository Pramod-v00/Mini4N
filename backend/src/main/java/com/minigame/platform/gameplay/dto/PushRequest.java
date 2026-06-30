package com.minigame.platform.gameplay.dto;

import jakarta.validation.constraints.NotNull;

public record PushRequest(
        @NotNull Long targetUserId,
        @NotNull Double impulseX,
        @NotNull Double impulseY,
        @NotNull Double impulseZ
) {
}
