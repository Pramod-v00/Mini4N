package com.minigame.platform.map.dto;

public record MapResponse(
        String mapTypeId,
        String name,
        String version,
        String gameTypeId,
        int maxPlayers,
        int spawnPointCount,
        String sceneName,
        String assetVersion,
        String description
) {
}
