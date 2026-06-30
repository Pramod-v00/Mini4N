package com.minigame.platform.config;

import org.springframework.boot.context.properties.ConfigurationProperties;

@ConfigurationProperties(prefix = "minigame.cors")
public record CorsProperties(String allowedOrigins) {
}
