package com.minigame.platform.websocket;

import com.minigame.platform.chat.ChatService;
import com.minigame.platform.common.Vec3;
import com.minigame.platform.gameplay.GameplayService;
import com.minigame.platform.lobby.LobbyService;
import com.minigame.platform.match.MatchService;
import com.minigame.platform.security.SecurityUtils;
import org.springframework.messaging.handler.annotation.DestinationVariable;
import org.springframework.messaging.handler.annotation.MessageMapping;
import org.springframework.messaging.handler.annotation.Payload;
import org.springframework.stereotype.Controller;

/**
 * Handles inbound STOMP messages from clients during lobby and gameplay.
 */
@Controller
public class RoomWebSocketController {

    private final ChatService chatService;
    private final LobbyService lobbyService;
    private final MatchService matchService;
    private final GameplayService gameplayService;
    private final SecurityUtils securityUtils;

    public RoomWebSocketController(ChatService chatService,
                                   LobbyService lobbyService,
                                   MatchService matchService,
                                   GameplayService gameplayService,
                                   SecurityUtils securityUtils) {
        this.chatService = chatService;
        this.lobbyService = lobbyService;
        this.matchService = matchService;
        this.gameplayService = gameplayService;
        this.securityUtils = securityUtils;
    }

    @MessageMapping("/room.{roomId}.chat")
    public void chat(@DestinationVariable Long roomId, @Payload ChatPayload payload) {
        chatService.sendMessage(securityUtils.currentUserId(), roomId, payload.message());
    }

    @MessageMapping("/room.{roomId}.ready")
    public void ready(@DestinationVariable Long roomId, @Payload ReadyPayload payload) {
        lobbyService.setReady(securityUtils.currentUserId(), roomId, payload.ready());
    }

    @MessageMapping("/room.{roomId}.map-loaded")
    public void mapLoaded(@DestinationVariable Long roomId) {
        matchService.reportMapLoaded(securityUtils.currentUserId(), roomId);
    }

    @MessageMapping("/room.{roomId}.heartbeat")
    public void heartbeat(@DestinationVariable Long roomId, @Payload PositionPayload payload) {
        gameplayService.heartbeat(
                securityUtils.currentUserId(),
                roomId,
                new Vec3(payload.x(), payload.y(), payload.z()));
    }

    @MessageMapping("/room.{roomId}.tag")
    public void tag(@DestinationVariable Long roomId, @Payload TagPayload payload) {
        gameplayService.tag(
                securityUtils.currentUserId(),
                roomId,
                payload.targetUserId(),
                new Vec3(payload.x(), payload.y(), payload.z()));
    }

    @MessageMapping("/room.{roomId}.push")
    public void push(@DestinationVariable Long roomId, @Payload PushPayload payload) {
        gameplayService.push(
                securityUtils.currentUserId(),
                roomId,
                payload.targetUserId(),
                new Vec3(payload.impulseX(), payload.impulseY(), payload.impulseZ()));
    }

    public record ChatPayload(String message) {
    }

    public record ReadyPayload(boolean ready) {
    }

    public record PositionPayload(double x, double y, double z) {
    }

    public record TagPayload(Long targetUserId, double x, double y, double z) {
    }

    public record PushPayload(Long targetUserId, double impulseX, double impulseY, double impulseZ) {
    }
}
