package com.minigame.platform.match;

/**
 * Platform-level match lifecycle state stored on the room.
 * Game-specific sub-states live in game plugins (Phase 2+).
 */
public enum MatchState {
    WAITING,
    PREPARING,
    SELECTING_SEEKER,
    LOADING_MAP,
    HIDE_COUNTDOWN,
    SEEKING,
    FINISHED,
    CLOSING,
    DESTROYED
}
