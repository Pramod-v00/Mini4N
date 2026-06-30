package com.minigame.platform.config;

import org.springframework.boot.context.properties.ConfigurationProperties;

@ConfigurationProperties(prefix = "minigame.match")
public record MatchProperties(
        int hideCountdownSeconds,
        int seekerSelectionSeconds
) {
}
