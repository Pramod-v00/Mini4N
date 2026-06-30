package com.minigame.platform.match;

import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;

/**
 * Advances match phases when deadlines expire (seeker auto-pick, hide countdown end).
 */
@Component
public class MatchTransitionScheduler {

    private final MatchService matchService;

    public MatchTransitionScheduler(MatchService matchService) {
        this.matchService = matchService;
    }

    @Scheduled(fixedDelayString = "1000")
    public void advanceMatchPhases() {
        matchService.processScheduledTransitions();
    }
}
