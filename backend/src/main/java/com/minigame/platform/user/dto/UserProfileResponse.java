package com.minigame.platform.user.dto;

import java.time.Instant;

public record UserProfileResponse(
        Long id,
        String username,
        String email,
        String displayName,
        Instant createdAt
) {
}
