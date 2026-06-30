package com.minigame.platform.config;

import org.springframework.boot.context.properties.EnableConfigurationProperties;
import org.springframework.context.annotation.Configuration;

@Configuration
@EnableConfigurationProperties({JwtProperties.class, RoomProperties.class, CorsProperties.class, MatchProperties.class, GameplayProperties.class})
public class AppConfig {
}
