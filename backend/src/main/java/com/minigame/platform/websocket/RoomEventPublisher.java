package com.minigame.platform.websocket;

import com.minigame.platform.chat.ChatService;
import com.minigame.platform.match.MatchState;
import com.minigame.platform.room.dto.RoomResponse;
import org.springframework.messaging.simp.SimpMessagingTemplate;
import org.springframework.stereotype.Component;

/**
 * Broadcasts room and match events to STOMP subscribers.
 */
@Component
public class RoomEventPublisher {

    private final SimpMessagingTemplate messagingTemplate;

    public RoomEventPublisher(SimpMessagingTemplate messagingTemplate) {
        this.messagingTemplate = messagingTemplate;
    }

    public void publishRoomState(Long roomId, RoomResponse state) {
        messagingTemplate.convertAndSend(topic(roomId, "state"), state);
    }

    public void publishChatMessage(Long roomId, ChatService.ChatMessageDto message) {
        messagingTemplate.convertAndSend(topic(roomId, "chat"), message);
    }

    public void publishPlayerJoined(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("PlayerJoined", userId));
    }

    public void publishPlayerLeft(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("PlayerLeft", userId));
    }

    public void publishPlayerReady(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("PlayerReady", userId));
    }

    public void publishPlayerUnready(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("PlayerUnready", userId));
    }

    public void publishHostChanged(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("HostChanged", userId));
    }

    public void publishGameChanged(Long roomId, String gameTypeId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("GameChanged", gameTypeId));
    }

    public void publishMapChanged(Long roomId, String mapTypeId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("MapChanged", mapTypeId));
    }

    public void publishMatchPreparing(Long roomId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("MatchPreparing", roomId));
    }

    public void publishMatchStarting(Long roomId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("MatchStarting", roomId));
    }

    public void publishSeekerSelected(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("SeekerSelected", userId));
    }

    public void publishMapLoaded(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("MapLoaded", userId));
    }

    public void publishMatchStateChanged(Long roomId, MatchState state, String reason) {
        messagingTemplate.convertAndSend(topic(roomId, "events"),
                event("MatchStateChanged", new MatchStatePayload(state.name(), reason)));
    }

    public void publishPlayerPosition(Long roomId, Long userId, com.minigame.platform.common.Vec3 position) {
        messagingTemplate.convertAndSend(topic(roomId, "gameplay"),
                event("PlayerPosition", new PositionPayload(userId, position.x(), position.y(), position.z())));
    }

    public void publishPlayerTagged(Long roomId, Long targetUserId, Long seekerUserId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"),
                event("PlayerTagged", new TagPayload(targetUserId, seekerUserId)));
    }

    public void publishPlayerPushed(Long roomId, Long targetUserId, Long pusherUserId,
                                    com.minigame.platform.common.Vec3 impulse) {
        messagingTemplate.convertAndSend(topic(roomId, "gameplay"),
                event("PlayerPushed", new PushPayload(targetUserId, pusherUserId,
                        impulse.x(), impulse.y(), impulse.z())));
    }

    public void publishMatchFinished(Long roomId, Long winnerUserId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"),
                event("MatchFinished", new MatchFinishedPayload(winnerUserId)));
    }

    public void publishPlayerDisconnected(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("PlayerDisconnected", userId));
    }

    public void publishPlayerReconnected(Long roomId, Long userId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("PlayerReconnected", userId));
    }

    public void publishRoomDeleted(Long roomId) {
        messagingTemplate.convertAndSend(topic(roomId, "events"), event("RoomDeleted", roomId));
    }

    public void sendError(Long userId, String code, String message) {
        messagingTemplate.convertAndSendToUser(
                String.valueOf(userId),
                "/queue/errors",
                new ErrorPayload(code, message)
        );
    }

    private static String topic(Long roomId, String suffix) {
        return "/topic/room." + roomId + "." + suffix;
    }

    private static RoomEvent event(String name, Object payload) {
        return new RoomEvent(name, payload);
    }

    public record RoomEvent(String event, Object payload) {
    }

    public record ErrorPayload(String code, String message) {
    }

    public record MatchStatePayload(String state, String reason) {
    }

    public record PositionPayload(Long userId, double x, double y, double z) {
    }

    public record TagPayload(Long targetUserId, Long seekerUserId) {
    }

    public record PushPayload(Long targetUserId, Long pusherUserId, double impulseX, double impulseY, double impulseZ) {
    }

    public record MatchFinishedPayload(Long winnerUserId) {
    }
}
