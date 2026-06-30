package com.minigame.platform.user;

import com.minigame.platform.security.SecurityUtils;
import com.minigame.platform.user.dto.UpdateProfileRequest;
import com.minigame.platform.user.dto.UserProfileResponse;
import jakarta.validation.Valid;
import org.springframework.web.bind.annotation.*;

/**
 * REST endpoints for the authenticated user's profile.
 */
@RestController
@RequestMapping("/api/users")
public class UserController {

    private final UserService userService;
    private final SecurityUtils securityUtils;

    public UserController(UserService userService, SecurityUtils securityUtils) {
        this.userService = userService;
        this.securityUtils = securityUtils;
    }

    @GetMapping("/me")
    public UserProfileResponse me() {
        return userService.getProfile(securityUtils.currentUserId());
    }

    @PatchMapping("/me")
    public UserProfileResponse updateMe(@Valid @RequestBody UpdateProfileRequest request) {
        return userService.updateProfile(securityUtils.currentUserId(), request);
    }
}
