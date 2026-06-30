package com.minigame.platform;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.scheduling.annotation.EnableScheduling;

/**
 * Entry point for the multiplayer mini-game platform backend.
 */
@SpringBootApplication
@EnableScheduling
public class MinigamePlatformApplication {

    public static void main(String[] args) {
        SpringApplication.run(MinigamePlatformApplication.class, args);
    }
}
