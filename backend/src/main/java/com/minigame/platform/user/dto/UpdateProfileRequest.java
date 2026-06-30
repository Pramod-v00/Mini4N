package com.minigame.platform.user.dto;

import jakarta.validation.constraints.Size;

public record UpdateProfileRequest(
        @Size(min = 2, max = 64) String displayName
) {
}
