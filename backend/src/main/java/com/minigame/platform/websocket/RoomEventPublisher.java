package com.minigame.platform.websocket;

import com.minigame.platform.chat.ChatService;
import com.minigame.platform.contract.ContractEnvelope;
import com.minigame.platform.contract.NetworkTopics;
import com.minigame.platform.match.MatchState;
import com.minigame.platform.room.dto.RoomResponse;
import org.springframework.messaging.simp.SimpMessagingTemplate;
import org.springframework.stereotype.Component;

/**
 * Broadcasts room and match events to STOMP subscribers using the versioned contract envelope.
 */
@Component
public class RoomEventPublisher {

    private final SimpMessagingTemplate messagingTemplate;

    public RoomEventPublisher(SimpMessagingTemplate messagingTemplate) {
        this.messagingTemplate = messagingTemplate;
    }

    public void publishRoomState(Long roomId, RoomResponse state) {
        messagingTemplate.convertAndSend(
                NetworkTopics.roomState(roomId),
                ContractEnvelope.of("RoomStateSync", state));
    }

    public void publishChatMessage(Long roomId, ChatService.ChatMessageDto message) {
        messagingTemplate.convertAndSend(
                NetworkTopics.roomChat(roomId),
                ContractEnvelope.of("ChatMessage", message));
    }

    public void publishPlayerJoined(Long roomId, Long userId) {
        publishEvent(roomId, "PlayerJoined", userId);
    }

    public void publishPlayerLeft(Long roomId, Long userId) {
        publishEvent(roomId, "PlayerLeft", userId);
    }

    public void publishPlayerReady(Long roomId, Long userId) {
        publishEvent(roomId, "PlayerReady", userId);
    }

    public void publishPlayerUnready(Long roomId, Long userId) {
        publishEvent(roomId, "PlayerUnready", userId);
    }

    public void publishHostChanged(Long roomId, Long userId) {
        publishEvent(roomId, "HostChanged", userId);
    }

    public void publishGameChanged(Long roomId, String gameTypeId) {
        publishEvent(roomId, "GameChanged", gameTypeId);
    }

    public void publishMapChanged(Long roomId, String mapTypeId) {
        publishEvent(roomId, "MapChanged", mapTypeId);
    }

    public void publishMatchPreparing(Long roomId) {
        publishEvent(roomId, "MatchPreparing", roomId);
    }

    public void publishMatchStarting(Long roomId) {
        publishEvent(roomId, "MatchStarting", roomId);
    }

    public void publishSeekerSelected(Long roomId, Long userId) {
        publishEvent(roomId, "SeekerSelected", userId);
    }

    public void publishMapLoaded(Long roomId, Long userId) {
        publishEvent(roomId, "MapLoaded", userId);
    }

    public void publishMatchStateChanged(Long roomId, MatchState state, String reason) {
        publishEvent(roomId, "MatchStateChanged", new MatchStatePayload(state.name(), reason));
    }

    public void publishPlayerPosition(Long roomId, Long userId, com.minigame.platform.common.Vec3 position) {
        messagingTemplate.convertAndSend(
                NetworkTopics.roomGameplay(roomId),
                ContractEnvelope.of("PlayerPosition", new PositionPayload(userId, position.x(), position.y(), position.z())));
    }

    public void publishPlayerTagged(Long roomId, Long targetUserId, Long seekerUserId) {
        publishEvent(roomId, "PlayerTagged", new TagPayload(targetUserId, seekerUserId));
    }

    public void publishPlayerPushed(Long roomId, Long targetUserId, Long pusherUserId,
                                    com.minigame.platform.common.Vec3 impulse) {
        messagingTemplate.convertAndSend(
                NetworkTopics.roomGameplay(roomId),
                ContractEnvelope.of("PlayerPushed", new PushPayload(targetUserId, pusherUserId,
                        impulse.x(), impulse.y(), impulse.z())));
    }

    public void publishMatchFinished(Long roomId, Long winnerUserId) {
        publishEvent(roomId, "MatchFinished", new MatchFinishedPayload(winnerUserId));
    }

    public void publishPlayerDisconnected(Long roomId, Long userId) {
        publishEvent(roomId, "PlayerDisconnected", userId);
    }

    public void publishPlayerReconnected(Long roomId, Long userId) {
        publishEvent(roomId, "PlayerReconnected", userId);
    }

    public void publishRoomDeleted(Long roomId) {
        publishEvent(roomId, "RoomDeleted", roomId);
    }

    public void sendError(Long userId, String code, String message) {
        messagingTemplate.convertAndSendToUser(
                String.valueOf(userId),
                NetworkTopics.ERRORS_QUEUE,
                ContractEnvelope.of("Error", new ErrorPayload(code, message)));
    }

    private void publishEvent(Long roomId, String eventName, Object payload) {
        messagingTemplate.convertAndSend(
                NetworkTopics.roomEvents(roomId),
                ContractEnvelope.of(eventName, payload));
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
