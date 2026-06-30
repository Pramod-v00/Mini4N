package com.minigame.platform.security;

import org.springframework.security.core.Authentication;
import org.springframework.security.core.context.SecurityContextHolder;
import org.springframework.stereotype.Component;

/**
 * Helper to read the authenticated platform user from the security context.
 */
@Component
public class SecurityUtils {

    public Long currentUserId() {
        Authentication auth = SecurityContextHolder.getContext().getAuthentication();
        if (auth == null || !(auth.getPrincipal() instanceof PlatformUserDetails details)) {
            throw new IllegalStateException("No authenticated user");
        }
        return details.getUserId();
    }

    public PlatformUserDetails currentUser() {
        Authentication auth = SecurityContextHolder.getContext().getAuthentication();
        if (auth == null || !(auth.getPrincipal() instanceof PlatformUserDetails details)) {
            throw new IllegalStateException("No authenticated user");
        }
        return details;
    }
}
