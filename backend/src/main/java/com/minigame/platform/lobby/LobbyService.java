package com.minigame.platform.lobby;

import com.minigame.platform.common.exception.BusinessException;
import com.minigame.platform.common.exception.RateLimitExceededException;
import com.minigame.platform.common.exception.UnauthorizedActionException;
import com.minigame.platform.game.GamePluginRegistry;
import com.minigame.platform.match.MatchService;
import com.minigame.platform.match.MatchState;
import com.minigame.platform.room.PlayerConnectionState;
import com.minigame.platform.room.RoomEntity;
import com.minigame.platform.room.RoomPlayerEntity;
import com.minigame.platform.room.RoomService;
import com.minigame.platform.room.dto.RoomResponse;
import com.minigame.platform.security.RateLimitService;
import com.minigame.platform.websocket.RoomEventPublisher;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Duration;

/**
 * Lobby-phase operations: ready state and host-initiated match start gate.
 */
@Service
public class LobbyService {

    private final RoomService roomService;
    private final GamePluginRegistry gamePluginRegistry;
    private final MatchService matchService;
    private final RateLimitService rateLimitService;
    private final RoomEventPublisher eventPublisher;

    public LobbyService(RoomService roomService,
                        GamePluginRegistry gamePluginRegistry,
                        MatchService matchService,
                        RateLimitService rateLimitService,
                        RoomEventPublisher eventPublisher) {
        this.roomService = roomService;
        this.gamePluginRegistry = gamePluginRegistry;
        this.matchService = matchService;
        this.rateLimitService = rateLimitService;
        this.eventPublisher = eventPublisher;
    }

    @Transactional
    public RoomResponse setReady(Long userId, Long roomId, boolean ready) {
        enforceReadyRate(userId);
        RoomEntity room = roomService.loadRoom(roomId);
        assertLobby(room);
        RoomPlayerEntity player = findPlayer(room, userId);
        if (room.getHost().getId().equals(userId)) {
            throw new BusinessException("HOST_CANNOT_READY", "Host cannot toggle ready; use start when others are ready");
        }
        if (player.getConnectionState() != PlayerConnectionState.CONNECTED) {
            throw new BusinessException("NOT_CONNECTED", "Must be connected to toggle ready");
        }
        player.setReady(ready);
        if (ready) {
            eventPublisher.publishPlayerReady(roomId, userId);
        } else {
            eventPublisher.publishPlayerUnready(roomId, userId);
        }
        return broadcast(room);
    }

    @Transactional
    public RoomResponse startMatch(Long userId, Long roomId) {
        RoomEntity room = roomService.loadRoom(roomId);
        if (!room.isHost(userId)) {
            throw new UnauthorizedActionException("Only the host may start the match");
        }
        assertLobby(room);
        if (room.getSelectedGame() == null) {
            throw new BusinessException("NO_GAME", "Select a game before starting");
        }
        boolean allReady = room.getPlayers().stream()
                .filter(p -> !p.getUser().getId().equals(room.getHost().getId()))
                .allMatch(p -> p.isReady()
                        && p.getConnectionState() == PlayerConnectionState.CONNECTED);
        if (room.getPlayers().size() < room.getSelectedGame().getMinPlayers()) {
            throw new BusinessException("NOT_ENOUGH_PLAYERS", "Not enough players to start");
        }
        if (!allReady && room.getPlayers().size() > 1) {
            throw new BusinessException("NOT_ALL_READY", "All non-host players must be ready");
        }
        gamePluginRegistry.require(room.getSelectedGame().getGameTypeId()).validateRoomForStart(room);
        room.setMatchState(MatchState.PREPARING);
        eventPublisher.publishMatchPreparing(roomId);
        return matchService.beginSeekerSelection(roomId);
    }

    @Transactional
    public RoomResponse returnToLobby(Long userId, Long roomId) {
        RoomEntity room = roomService.loadRoom(roomId);
        if (!room.isHost(userId)) {
            throw new UnauthorizedActionException("Only the host may return room to lobby");
        }
        matchService.resetToLobby(room);
        return broadcast(room);
    }

    private RoomResponse broadcast(RoomEntity room) {
        RoomResponse response = com.minigame.platform.room.RoomMapper.toResponse(room);
        eventPublisher.publishRoomState(room.getId(), response);
        return response;
    }

    private RoomPlayerEntity findPlayer(RoomEntity room, Long userId) {
        return room.getPlayers().stream()
                .filter(p -> p.getUser().getId().equals(userId))
                .findFirst()
                .orElseThrow(() -> new BusinessException("NOT_IN_ROOM", "User is not in this room"));
    }

    private void assertLobby(RoomEntity room) {
        if (room.getMatchState() != MatchState.WAITING) {
            throw new BusinessException("NOT_IN_LOBBY", "Room is not in lobby state");
        }
    }

    private void enforceReadyRate(Long userId) {
        if (!rateLimitService.tryConsume("ready:" + userId, 20, Duration.ofMinutes(1))) {
            throw new RateLimitExceededException("Ready toggle rate limit exceeded");
        }
    }
}
