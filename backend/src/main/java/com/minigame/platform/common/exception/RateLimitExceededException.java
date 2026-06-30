package com.minigame.platform.common.exception;

/**
 * Thrown when rate limits are exceeded.
 */
public class RateLimitExceededException extends BusinessException {

    public RateLimitExceededException(String message) {
        super("RATE_LIMIT", message);
    }
}
