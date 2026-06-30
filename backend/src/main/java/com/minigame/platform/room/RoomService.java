package com.minigame.platform.room;

import com.minigame.platform.common.exception.BusinessException;
import com.minigame.platform.common.exception.ResourceNotFoundException;
import com.minigame.platform.common.exception.RateLimitExceededException;
import com.minigame.platform.common.exception.UnauthorizedActionException;
import com.minigame.platform.config.RoomProperties;
import com.minigame.platform.game.GameEntity;
import com.minigame.platform.game.GamePluginRegistry;
import com.minigame.platform.game.GameRepository;
import com.minigame.platform.map.MapEntity;
import com.minigame.platform.map.MapRepository;
import com.minigame.platform.match.MatchState;
import com.minigame.platform.room.dto.*;
import com.minigame.platform.security.RateLimitService;
import com.minigame.platform.user.UserEntity;
import com.minigame.platform.user.UserService;
import com.minigame.platform.websocket.RoomEventPublisher;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.security.SecureRandom;
import java.time.Duration;
import java.time.Instant;
import java.util.List;

/**
 * Authoritative room lifecycle: create, join, leave, host controls, and settings.
 */
@Service
public class RoomService {

    private static final String CODE_CHARS = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private final RoomRepository roomRepository;
    private final RoomPlayerRepository roomPlayerRepository;
    private final GameRepository gameRepository;
    private final MapRepository mapRepository;
    private final UserService userService;
    private final GamePluginRegistry gamePluginRegistry;
    private final RoomProperties roomProperties;
    private final RateLimitService rateLimitService;
    private final RoomEventPublisher eventPublisher;
    private final SecureRandom random = new SecureRandom();

    public RoomService(RoomRepository roomRepository,
                       RoomPlayerRepository roomPlayerRepository,
                       GameRepository gameRepository,
                       MapRepository mapRepository,
                       UserService userService,
                       GamePluginRegistry gamePluginRegistry,
                       RoomProperties roomProperties,
                       RateLimitService rateLimitService,
                       RoomEventPublisher eventPublisher) {
        this.roomRepository = roomRepository;
        this.roomPlayerRepository = roomPlayerRepository;
        this.gameRepository = gameRepository;
        this.mapRepository = mapRepository;
        this.userService = userService;
        this.gamePluginRegistry = gamePluginRegistry;
        this.roomProperties = roomProperties;
        this.rateLimitService = rateLimitService;
        this.eventPublisher = eventPublisher;
    }

    @Transactional
    public RoomResponse createRoom(Long userId, CreateRoomRequest request) {
        enforceRate("room-create:" + userId, 10, Duration.ofHours(1));
        leaveExistingRoom(userId);
        UserEntity host = userService.requireUser(userId);
        RoomEntity room = new RoomEntity();
        room.setRoomCode(generateUniqueCode());
        room.setHost(host);
        room.setMaxPlayers(request.maxPlayers() != null ? request.maxPlayers() : roomProperties.maxPlayersDefault());
        room.setVisibility(request.visibility() != null ? request.visibility() : RoomVisibility.PRIVATE);
        room.setSettingsJson(request.settingsJson());
        if (request.gameTypeId() != null) {
            room.setSelectedGame(requireGame(request.gameTypeId()));
        }
        if (request.mapTypeId() != null) {
            MapEntity map = requireMap(request.mapTypeId());
            validateMapForGame(room.getSelectedGame(), map);
            room.setSelectedMap(map);
        }
        roomRepository.save(room);
        addPlayer(room, host);
        return publishState(loadRoom(room.getId()));
    }

    @Transactional
    public RoomResponse joinByCode(Long userId, JoinRoomRequest request) {
        enforceRate("room-join:" + userId, 30, Duration.ofHours(1));
        RoomEntity room = roomRepository.findByRoomCode(request.roomCode().toUpperCase())
                .orElseThrow(() -> new ResourceNotFoundException("Room", request.roomCode()));
        return joinRoom(userId, room);
    }

    @Transactional
    public RoomResponse joinById(Long userId, Long roomId) {
        enforceRate("room-join:" + userId, 30, Duration.ofHours(1));
        RoomEntity room = loadRoom(roomId);
        if (room.getVisibility() != RoomVisibility.PUBLIC) {
            throw new UnauthorizedActionException("Cannot join private room without room code");
        }
        return joinRoom(userId, room);
    }

    @Transactional(readOnly = true)
    public RoomResponse getRoom(Long roomId) {
        return RoomMapper.toResponse(loadRoom(roomId));
    }

    @Transactional(readOnly = true)
    public List<RoomResponse> listPublicRooms() {
        return roomRepository.findPublicWaitingRooms().stream()
                .map(RoomMapper::toResponse)
                .toList();
    }

    @Transactional
    public RoomResponse leaveRoom(Long userId, Long roomId) {
        RoomEntity room = loadRoom(roomId);
        RoomPlayerEntity membership = requireMembership(room, userId);
        room.getPlayers().remove(membership);
        roomPlayerRepository.delete(membership);
        if (room.getPlayers().isEmpty()) {
            room.setMatchState(MatchState.DESTROYED);
            roomRepository.delete(room);
            eventPublisher.publishRoomDeleted(roomId);
            return null;
        }
        if (room.isHost(userId)) {
            transferHostToNextPlayer(room);
        }
        return publishState(room);
    }

    @Transactional
    public RoomResponse updateSettings(Long userId, Long roomId, UpdateRoomSettingsRequest request) {
        RoomEntity room = loadRoom(roomId);
        requireHost(room, userId);
        assertLobby(room);
        if (request.maxPlayers() != null) {
            if (request.maxPlayers() < room.getPlayers().size()) {
                throw new BusinessException("INVALID_MAX", "Max players cannot be less than current count");
            }
            room.setMaxPlayers(request.maxPlayers());
        }
        if (request.settingsJson() != null) {
            room.setSettingsJson(request.settingsJson());
        }
        return publishState(room);
    }

    @Transactional
    public RoomResponse selectGame(Long userId, Long roomId, SelectGameRequest request) {
        RoomEntity room = loadRoom(roomId);
        requireHost(room, userId);
        assertLobby(room);
        GameEntity game = requireGame(request.gameTypeId());
        room.setSelectedGame(game);
        if (room.getSelectedMap() != null
                && !room.getSelectedMap().getGameTypeId().equals(game.getGameTypeId())) {
            room.setSelectedMap(null);
        }
        eventPublisher.publishGameChanged(roomId, game.getGameTypeId());
        return publishState(room);
    }

    @Transactional
    public RoomResponse selectMap(Long userId, Long roomId, SelectMapRequest request) {
        RoomEntity room = loadRoom(roomId);
        requireHost(room, userId);
        assertLobby(room);
        MapEntity map = requireMap(request.mapTypeId());
        validateMapForGame(room.getSelectedGame(), map);
        room.setSelectedMap(map);
        eventPublisher.publishMapChanged(roomId, map.getMapTypeId());
        return publishState(room);
    }

    @Transactional
    public RoomResponse kickPlayer(Long userId, Long roomId, Long targetUserId) {
        RoomEntity room = loadRoom(roomId);
        requireHost(room, userId);
        assertLobby(room);
        if (userId.equals(targetUserId)) {
            throw new BusinessException("INVALID_KICK", "Host cannot kick themselves");
        }
        RoomPlayerEntity target = requireMembership(room, targetUserId);
        room.getPlayers().remove(target);
        roomPlayerRepository.delete(target);
        eventPublisher.publishPlayerLeft(roomId, targetUserId);
        return publishState(room);
    }

    @Transactional
    public RoomResponse transferHost(Long userId, Long roomId, TransferHostRequest request) {
        RoomEntity room = loadRoom(roomId);
        requireHost(room, userId);
        assertLobby(room);
        RoomPlayerEntity newHostMembership = requireMembership(room, request.newHostUserId());
        room.setHost(newHostMembership.getUser());
        eventPublisher.publishHostChanged(roomId, request.newHostUserId());
        return publishState(room);
    }

    @Transactional
    public RoomResponse reconnect(Long userId, Long roomId) {
        enforceRate("reconnect:" + userId, 10, Duration.ofMinutes(5));
        RoomEntity room = loadRoom(roomId);
        RoomPlayerEntity membership = requireMembership(room, userId);
        if (membership.getConnectionState() == PlayerConnectionState.DISCONNECTED
                && membership.isWithinReconnectGrace(roomProperties.reconnectGraceSeconds())) {
            membership.markConnected();
            eventPublisher.publishPlayerReconnected(roomId, userId);
        } else if (membership.getConnectionState() == PlayerConnectionState.CONNECTED) {
            // idempotent reconnect
        } else {
            throw new BusinessException("RECONNECT_EXPIRED", "Reconnect grace period expired");
        }
        return publishState(room);
    }

    @Transactional
    public void markDisconnected(Long userId, Long roomId) {
        RoomEntity room = loadRoom(roomId);
        RoomPlayerEntity membership = roomPlayerRepository.findByRoomIdAndUserId(roomId, userId).orElse(null);
        if (membership == null) {
            return;
        }
        membership.markDisconnected(Instant.now());
        eventPublisher.publishPlayerDisconnected(roomId, userId);
        publishState(room);
    }

    @Transactional(readOnly = true)
    public RoomResponse findActiveRoomForUser(Long userId) {
        return roomPlayerRepository.findByUserId(userId).stream()
                .map(RoomPlayerEntity::getRoom)
                .filter(r -> r.getMatchState() != MatchState.DESTROYED)
                .findFirst()
                .map(room -> getRoom(room.getId()))
                .orElse(null);
    }

    public RoomEntity loadRoom(Long roomId) {
        return roomRepository.findByIdWithPlayers(roomId)
                .orElseThrow(() -> new ResourceNotFoundException("Room", roomId));
    }

    private RoomResponse joinRoom(Long userId, RoomEntity room) {
        if (room.getMatchState() != MatchState.WAITING) {
            throw new BusinessException("ROOM_IN_MATCH", "Room is not accepting joins");
        }
        if (room.getPlayers().size() >= room.getMaxPlayers()) {
            throw new BusinessException("ROOM_FULL", "Room is full");
        }
        if (roomPlayerRepository.findByRoomIdAndUserId(room.getId(), userId).isPresent()) {
            throw new BusinessException("ALREADY_IN_ROOM", "Already in this room");
        }
        leaveExistingRoom(userId);
        UserEntity user = userService.requireUser(userId);
        addPlayer(room, user);
        eventPublisher.publishPlayerJoined(room.getId(), userId);
        return publishState(room);
    }

    private void leaveExistingRoom(Long userId) {
        List<RoomPlayerEntity> memberships = List.copyOf(roomPlayerRepository.findByUserId(userId));
        for (RoomPlayerEntity membership : memberships) {
            if (membership.getRoom().getMatchState() != MatchState.DESTROYED) {
                leaveRoom(userId, membership.getRoom().getId());
            }
        }
    }

    private void addPlayer(RoomEntity room, UserEntity user) {
        RoomPlayerEntity player = new RoomPlayerEntity();
        player.setRoom(room);
        player.setUser(user);
        player.markConnected();
        room.getPlayers().add(player);
    }

    private void transferHostToNextPlayer(RoomEntity room) {
        room.getPlayers().stream()
                .filter(p -> p.getConnectionState() != PlayerConnectionState.DISCONNECTED
                        || p.isWithinReconnectGrace(roomProperties.reconnectGraceSeconds()))
                .findFirst()
                .ifPresentOrElse(
                        p -> room.setHost(p.getUser()),
                        () -> room.setMatchState(MatchState.DESTROYED)
                );
    }

    private RoomResponse publishState(RoomEntity room) {
        RoomResponse response = RoomMapper.toResponse(room);
        eventPublisher.publishRoomState(room.getId(), response);
        return response;
    }

    private void requireHost(RoomEntity room, Long userId) {
        if (!room.isHost(userId)) {
            throw new UnauthorizedActionException("Only the host may perform this action");
        }
    }

    private RoomPlayerEntity requireMembership(RoomEntity room, Long userId) {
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

    private GameEntity requireGame(String gameTypeId) {
        return gameRepository.findByGameTypeId(gameTypeId)
                .orElseThrow(() -> new ResourceNotFoundException("Game", gameTypeId));
    }

    private MapEntity requireMap(String mapTypeId) {
        return mapRepository.findByMapTypeId(mapTypeId)
                .orElseThrow(() -> new ResourceNotFoundException("Map", mapTypeId));
    }

    private void validateMapForGame(GameEntity game, MapEntity map) {
        if (game != null && !map.getGameTypeId().equals(game.getGameTypeId())) {
            throw new BusinessException("MAP_GAME_MISMATCH", "Map does not belong to selected game");
        }
    }

    private String generateUniqueCode() {
        for (int attempt = 0; attempt < 20; attempt++) {
            String code = randomCode();
            if (!roomRepository.existsByRoomCode(code)) {
                return code;
            }
        }
        throw new BusinessException("CODE_GENERATION", "Could not generate unique room code");
    }

    private String randomCode() {
        StringBuilder sb = new StringBuilder(roomProperties.codeLength());
        for (int i = 0; i < roomProperties.codeLength(); i++) {
            sb.append(CODE_CHARS.charAt(random.nextInt(CODE_CHARS.length())));
        }
        return sb.toString();
    }

    private void enforceRate(String key, int capacity, Duration window) {
        if (!rateLimitService.tryConsume(key, capacity, window)) {
            throw new RateLimitExceededException("Rate limit exceeded");
        }
    }
}
