package com.minigame.platform.common.dto;

import java.time.Instant;

/**
 * Standard API error payload returned to clients.
 */
public record ApiErrorResponse(
        String code,
        String message,
        Instant timestamp
) {
    public static ApiErrorResponse of(String code, String message) {
        return new ApiErrorResponse(code, message, Instant.now());
    }
}
