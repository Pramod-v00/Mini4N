package com.minigame.platform.gameplay.dto;

import jakarta.validation.constraints.NotNull;

public record HeartbeatRequest(
        @NotNull Double x,
        @NotNull Double y,
        @NotNull Double z
) {
}
