package com.minigame.platform.config;

import org.springframework.boot.context.properties.ConfigurationProperties;

@ConfigurationProperties(prefix = "minigame.gameplay")
public record GameplayProperties(
        int heartbeatTimeoutSeconds,
        double tagRangeMeters,
        double pushRangeMeters,
        int pushCooldownSeconds,
        int tagRatePerSecond,
        int pushRatePerMinute
) {
}
