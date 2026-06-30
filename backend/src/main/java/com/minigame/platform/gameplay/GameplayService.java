package com.minigame.platform.gameplay;

import com.minigame.platform.common.Vec3;
import com.minigame.platform.common.exception.BusinessException;
import com.minigame.platform.common.exception.RateLimitExceededException;
import com.minigame.platform.config.GameplayProperties;
import com.minigame.platform.game.GamePluginRegistry;
import com.minigame.platform.game.GameplayPlugin;
import com.minigame.platform.match.MatchState;
import com.minigame.platform.room.PlayerConnectionState;
import com.minigame.platform.room.RoomEntity;
import com.minigame.platform.room.RoomPlayerEntity;
import com.minigame.platform.room.RoomRepository;
import com.minigame.platform.room.RoomService;
import com.minigame.platform.security.RateLimitService;
import com.minigame.platform.websocket.RoomEventPublisher;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Duration;
import java.time.Instant;
import java.util.List;

/**
 * Authoritative gameplay: heartbeat position sync, tag, and push during active matches.
 */
@Service
public class GameplayService {

    private static final double POSITION_TOLERANCE = 1.0;

    private final RoomService roomService;
    private final RoomRepository roomRepository;
    private final GamePluginRegistry gamePluginRegistry;
    private final GameplayProperties gameplayProperties;
    private final RateLimitService rateLimitService;
    private final RoomEventPublisher eventPublisher;

    public GameplayService(RoomService roomService,
                           RoomRepository roomRepository,
                           GamePluginRegistry gamePluginRegistry,
                           GameplayProperties gameplayProperties,
                           RateLimitService rateLimitService,
                           RoomEventPublisher eventPublisher) {
        this.roomService = roomService;
        this.roomRepository = roomRepository;
        this.gamePluginRegistry = gamePluginRegistry;
        this.gameplayProperties = gameplayProperties;
        this.rateLimitService = rateLimitService;
        this.eventPublisher = eventPublisher;
    }

    @Transactional
    public void heartbeat(Long userId, Long roomId, Vec3 position) {
        RoomEntity room = roomService.loadRoom(roomId);
        assertSeeking(room);
        RoomPlayerEntity player = requireActivePlayer(room, userId);
        player.updatePosition(position);
        player.setLastHeartbeatAt(Instant.now());
        eventPublisher.publishPlayerPosition(roomId, userId, position);
    }

    @Transactional
    public void tag(Long userId, Long roomId, Long targetUserId, Vec3 reportedSeekerPos) {
        enforceTagRate(userId);
        RoomEntity room = roomService.loadRoom(roomId);
        assertSeeking(room);
        GameplayPlugin plugin = gamePluginRegistry.requireGameplay(room.getSelectedGame().getGameTypeId());

        RoomPlayerEntity seeker = requireActivePlayer(room, userId);
        RoomPlayerEntity target = requireMembership(room, targetUserId);

        validateProximity(reportedSeekerPos, seeker.position(), "TAG_POSITION_MISMATCH");
        validateProximity(reportedSeekerPos, target.position(), "TAG_OUT_OF_RANGE", gameplayProperties.tagRangeMeters());

        plugin.validateTag(room, seeker, target, reportedSeekerPos);

        seeker.updatePosition(reportedSeekerPos);
        seeker.setLastHeartbeatAt(Instant.now());
        target.setEliminated(true);

        eventPublisher.publishPlayerTagged(roomId, targetUserId, userId);
        checkRoundComplete(room, plugin);
    }

    @Transactional
    public void push(Long userId, Long roomId, Long targetUserId, Vec3 impulse) {
        enforcePushRate(userId);
        RoomEntity room = roomService.loadRoom(roomId);
        assertSeeking(room);
        GameplayPlugin plugin = gamePluginRegistry.requireGameplay(room.getSelectedGame().getGameTypeId());

        RoomPlayerEntity pusher = requireActivePlayer(room, userId);
        RoomPlayerEntity target = requireMembership(room, targetUserId);

        enforcePushCooldown(pusher);
        plugin.validatePush(room, pusher, target);
        validateProximity(pusher.position(), target.position(), "PUSH_OUT_OF_RANGE", gameplayProperties.pushRangeMeters());

        pusher.setLastPushAt(Instant.now());
        pusher.setLastHeartbeatAt(Instant.now());
        eventPublisher.publishPlayerPushed(roomId, targetUserId, userId, impulse);
    }

    @Transactional
    public void processStaleHeartbeats() {
        Instant cutoff = Instant.now().minusSeconds(gameplayProperties.heartbeatTimeoutSeconds());
        List<RoomEntity> rooms = roomRepository.findByMatchStateIn(List.of(MatchState.SEEKING));
        for (RoomEntity room : rooms) {
            for (RoomPlayerEntity player : room.getPlayers()) {
                if (player.getConnectionState() != PlayerConnectionState.CONNECTED || player.isEliminated()) {
                    continue;
                }
                if (player.getLastHeartbeatAt() == null || player.getLastHeartbeatAt().isBefore(cutoff)) {
                    roomService.markDisconnected(player.getUser().getId(), room.getId());
                }
            }
            GameplayPlugin plugin = gamePluginRegistry.requireGameplay(room.getSelectedGame().getGameTypeId());
            checkRoundComplete(room, plugin);
        }
    }

    @Transactional
    public void initializeSeekingPhase(RoomEntity room) {
        Instant now = Instant.now();
        room.setMatchStartedAt(now);
        room.getPlayers().forEach(p -> {
            p.setEliminated(false);
            p.updatePosition(new Vec3(0, 0, 0));
            p.setLastHeartbeatAt(now);
            p.setLastPushAt(null);
        });
    }

    private void checkRoundComplete(RoomEntity room, GameplayPlugin plugin) {
        if (room.getMatchState() != MatchState.SEEKING) {
            return;
        }
        if (!plugin.isRoundComplete(room)) {
            return;
        }
        room.setMatchState(MatchState.FINISHED);
        Long winnerId = plugin.resolveWinnerUserId(room);
        eventPublisher.publishMatchFinished(room.getId(), winnerId);
        eventPublisher.publishMatchStateChanged(room.getId(), MatchState.FINISHED, "RoundComplete");
        eventPublisher.publishRoomState(room.getId(),
                com.minigame.platform.room.RoomMapper.toResponse(room));
    }

    private RoomPlayerEntity requireActivePlayer(RoomEntity room, Long userId) {
        RoomPlayerEntity player = requireMembership(room, userId);
        if (!player.isActiveInMatch()) {
            throw new BusinessException("NOT_ACTIVE", "Player is not active in the match");
        }
        return player;
    }

    private RoomPlayerEntity requireMembership(RoomEntity room, Long userId) {
        return room.getPlayers().stream()
                .filter(p -> p.getUser().getId().equals(userId))
                .findFirst()
                .orElseThrow(() -> new BusinessException("NOT_IN_ROOM", "User is not in this room"));
    }

    private void assertSeeking(RoomEntity room) {
        if (room.getMatchState() != MatchState.SEEKING) {
            throw new BusinessException("NOT_SEEKING", "Gameplay actions require SEEKING state");
        }
    }

    private void validateProximity(Vec3 a, Vec3 b, String code) {
        validateProximity(a, b, code, POSITION_TOLERANCE);
    }

    private void validateProximity(Vec3 a, Vec3 b, String code, double maxDistance) {
        if (a.distanceTo(b) > maxDistance) {
            throw new BusinessException(code, "Players are too far apart");
        }
    }

    private void enforcePushCooldown(RoomPlayerEntity pusher) {
        if (pusher.getLastPushAt() != null
                && pusher.getLastPushAt().isAfter(Instant.now().minusSeconds(gameplayProperties.pushCooldownSeconds()))) {
            throw new BusinessException("PUSH_COOLDOWN", "Push is on cooldown");
        }
    }

    private void enforceTagRate(Long userId) {
        if (!rateLimitService.tryConsume("tag:" + userId, gameplayProperties.tagRatePerSecond(), Duration.ofSeconds(1))) {
            throw new RateLimitExceededException("Tag rate limit exceeded");
        }
    }

    private void enforcePushRate(Long userId) {
        if (!rateLimitService.tryConsume("push:" + userId, gameplayProperties.pushRatePerMinute(), Duration.ofMinutes(1))) {
            throw new RateLimitExceededException("Push rate limit exceeded");
        }
    }
}
