package com.minigame.platform.config;

import org.springframework.boot.context.properties.ConfigurationProperties;

@ConfigurationProperties(prefix = "minigame.jwt")
public record JwtProperties(
        String secret,
        int accessTokenMinutes,
        int refreshTokenDays
) {
}
