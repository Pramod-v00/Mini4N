package com.minigame.platform.config;

import org.springframework.boot.context.properties.ConfigurationProperties;

@ConfigurationProperties(prefix = "minigame.room")
public record RoomProperties(
        int codeLength,
        int reconnectGraceSeconds,
        int maxPlayersDefault
) {
}
