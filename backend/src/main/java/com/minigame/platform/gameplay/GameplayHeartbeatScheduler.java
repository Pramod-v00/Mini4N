package com.minigame.platform.gameplay;

import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;

/**
 * Detects stale gameplay heartbeats during active seeking rounds.
 */
@Component
public class GameplayHeartbeatScheduler {

    private final GameplayService gameplayService;

    public GameplayHeartbeatScheduler(GameplayService gameplayService) {
        this.gameplayService = gameplayService;
    }

    @Scheduled(fixedDelayString = "5000")
    public void checkStaleHeartbeats() {
        gameplayService.processStaleHeartbeats();
    }
}
