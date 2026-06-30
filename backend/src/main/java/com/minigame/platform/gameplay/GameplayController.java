package com.minigame.platform.gameplay;

import com.minigame.platform.common.Vec3;
import com.minigame.platform.gameplay.dto.HeartbeatRequest;
import com.minigame.platform.gameplay.dto.PushRequest;
import com.minigame.platform.gameplay.dto.TagRequest;
import com.minigame.platform.security.SecurityUtils;
import jakarta.validation.Valid;
import org.springframework.web.bind.annotation.*;

/**
 * REST endpoints for in-match gameplay actions (heartbeat, tag, push).
 */
@RestController
@RequestMapping("/api/rooms/{roomId}/gameplay")
public class GameplayController {

    private final GameplayService gameplayService;
    private final SecurityUtils securityUtils;

    public GameplayController(GameplayService gameplayService, SecurityUtils securityUtils) {
        this.gameplayService = gameplayService;
        this.securityUtils = securityUtils;
    }

    @PostMapping("/heartbeat")
    public void heartbeat(@PathVariable Long roomId, @Valid @RequestBody HeartbeatRequest request) {
        gameplayService.heartbeat(
                securityUtils.currentUserId(),
                roomId,
                new Vec3(request.x(), request.y(), request.z()));
    }

    @PostMapping("/tag")
    public void tag(@PathVariable Long roomId, @Valid @RequestBody TagRequest request) {
        gameplayService.tag(
                securityUtils.currentUserId(),
                roomId,
                request.targetUserId(),
                new Vec3(request.x(), request.y(), request.z()));
    }

    @PostMapping("/push")
    public void push(@PathVariable Long roomId, @Valid @RequestBody PushRequest request) {
        gameplayService.push(
                securityUtils.currentUserId(),
                roomId,
                request.targetUserId(),
                new Vec3(request.impulseX(), request.impulseY(), request.impulseZ()));
    }
}
