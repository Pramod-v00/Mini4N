package com.minigame.platform.room;

import com.minigame.platform.config.RoomProperties;
import com.minigame.platform.match.MatchState;
import com.minigame.platform.websocket.RoomEventPublisher;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Component;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.util.List;

/**
 * Removes players who exceeded the reconnect grace window and cleans up empty rooms.
 */
@Component
public class ReconnectCleanupScheduler {

    private final RoomRepository roomRepository;
    private final RoomPlayerRepository roomPlayerRepository;
    private final RoomProperties roomProperties;
    private final RoomEventPublisher eventPublisher;

    public ReconnectCleanupScheduler(RoomRepository roomRepository,
                                     RoomPlayerRepository roomPlayerRepository,
                                     RoomProperties roomProperties,
                                     RoomEventPublisher eventPublisher) {
        this.roomRepository = roomRepository;
        this.roomPlayerRepository = roomPlayerRepository;
        this.roomProperties = roomProperties;
        this.eventPublisher = eventPublisher;
    }

    @Scheduled(fixedDelayString = "30000")
    @Transactional
    public void purgeExpiredDisconnects() {
        List<RoomEntity> rooms = roomRepository.findAll();
        for (RoomEntity room : rooms) {
            if (room.getMatchState() == MatchState.DESTROYED) {
                continue;
            }
            room.getPlayers().removeIf(player -> {
                if (player.getConnectionState() != PlayerConnectionState.DISCONNECTED) {
                    return false;
                }
                if (player.isWithinReconnectGrace(roomProperties.reconnectGraceSeconds())) {
                    return false;
                }
                roomPlayerRepository.delete(player);
                eventPublisher.publishPlayerLeft(room.getId(), player.getUser().getId());
                return true;
            });
            if (room.getPlayers().isEmpty()) {
                roomRepository.delete(room);
                eventPublisher.publishRoomDeleted(room.getId());
            } else if (room.getHost() != null && room.getPlayers().stream()
                    .noneMatch(p -> p.getUser().getId().equals(room.getHost().getId()))) {
                room.getPlayers().stream().findFirst().ifPresent(p -> room.setHost(p.getUser()));
                eventPublisher.publishHostChanged(room.getId(), room.getHost().getId());
            }
            if (!room.getPlayers().isEmpty()) {
                eventPublisher.publishRoomState(room.getId(), RoomMapper.toResponse(room));
            }
        }
    }
}
