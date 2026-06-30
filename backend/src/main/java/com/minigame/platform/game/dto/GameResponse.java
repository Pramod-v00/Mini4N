package com.minigame.platform.game.dto;

public record GameResponse(
        String gameTypeId,
        String name,
        int minPlayers,
        int maxPlayers,
        String description
) {
}
