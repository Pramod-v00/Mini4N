package com.minigame.platform.match;

import com.minigame.platform.common.exception.BusinessException;
import com.minigame.platform.common.exception.UnauthorizedActionException;
import com.minigame.platform.config.MatchProperties;
import com.minigame.platform.game.GamePlugin;
import com.minigame.platform.game.GamePluginRegistry;
import com.minigame.platform.gameplay.GameplayService;
import com.minigame.platform.room.PlayerConnectionState;
import com.minigame.platform.room.RoomEntity;
import com.minigame.platform.room.RoomPlayerEntity;
import com.minigame.platform.room.RoomRepository;
import com.minigame.platform.room.RoomService;
import com.minigame.platform.room.dto.RoomResponse;
import com.minigame.platform.websocket.RoomEventPublisher;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.util.List;

/**
 * Authoritative match lifecycle: seeker selection, map load gate, and hide countdown.
 */
@Service
public class MatchService {

    private final RoomService roomService;
    private final RoomRepository roomRepository;
    private final GamePluginRegistry gamePluginRegistry;
    private final MatchProperties matchProperties;
    private final GameplayService gameplayService;
    private final RoomEventPublisher eventPublisher;

    public MatchService(RoomService roomService,
                        RoomRepository roomRepository,
                        GamePluginRegistry gamePluginRegistry,
                        MatchProperties matchProperties,
                        GameplayService gameplayService,
                        RoomEventPublisher eventPublisher) {
        this.roomService = roomService;
        this.roomRepository = roomRepository;
        this.gamePluginRegistry = gamePluginRegistry;
        this.matchProperties = matchProperties;
        this.gameplayService = gameplayService;
        this.eventPublisher = eventPublisher;
    }

    @Transactional
    public RoomResponse beginSeekerSelection(Long roomId) {
        RoomEntity room = roomService.loadRoom(roomId);
        assertState(room, MatchState.PREPARING);
        room.setMatchState(MatchState.SELECTING_SEEKER);
        room.setSeekerSelectionDeadline(Instant.now().plusSeconds(matchProperties.seekerSelectionSeconds()));
        return publishTransition(room, "SeekerSelectionStarted");
    }

    @Transactional
    public RoomResponse assignSeeker(Long hostUserId, Long roomId, Long requestedSeekerUserId) {
        RoomEntity room = roomService.loadRoom(roomId);
        requireHost(room, hostUserId);
        assertState(room, MatchState.SELECTING_SEEKER);
        applySeeker(room, requestedSeekerUserId);
        return publishTransition(room, "SeekerSelected");
    }

    @Transactional
    public RoomResponse reportMapLoaded(Long userId, Long roomId) {
        RoomEntity room = roomService.loadRoom(roomId);
        assertState(room, MatchState.LOADING_MAP);
        RoomPlayerEntity player = requireMembership(room, userId);
        if (player.getConnectionState() != PlayerConnectionState.CONNECTED) {
            throw new BusinessException("NOT_CONNECTED", "Must be connected to report map loaded");
        }
        if (!player.isMapLoaded()) {
            player.setMapLoaded(true);
            eventPublisher.publishMapLoaded(roomId, userId);
        }
        if (room.allConnectedPlayersMapLoaded()) {
            startHideCountdown(room);
            return publishTransition(room, "HideCountdownStarted");
        }
        return broadcast(room);
    }

    @Transactional
    public void processScheduledTransitions() {
        List<RoomEntity> rooms = roomRepository.findByMatchStateIn(
                List.of(MatchState.SELECTING_SEEKER, MatchState.HIDE_COUNTDOWN));
        Instant now = Instant.now();
        for (RoomEntity room : rooms) {
            if (room.getMatchState() == MatchState.SELECTING_SEEKER
                    && room.getSeekerSelectionDeadline() != null
                    && !room.getSeekerSelectionDeadline().isAfter(now)) {
                applySeeker(room, null);
                publishTransition(room, "SeekerSelected");
            } else if (room.getMatchState() == MatchState.HIDE_COUNTDOWN
                    && room.getHideCountdownEndsAt() != null
                    && !room.getHideCountdownEndsAt().isAfter(now)) {
                room.setMatchState(MatchState.SEEKING);
                room.setHideCountdownEndsAt(null);
                gameplayService.initializeSeekingPhase(room);
                publishTransition(room, "SeekingStarted");
            }
        }
    }

    @Transactional
    public void resetToLobby(RoomEntity room) {
        room.clearMatchSession();
        room.setMatchState(MatchState.WAITING);
        room.getPlayers().forEach(p -> p.setReady(false));
    }

    private void applySeeker(RoomEntity room, Long requestedSeekerUserId) {
        GamePlugin plugin = gamePluginRegistry.require(room.getSelectedGame().getGameTypeId());
        RoomPlayerEntity seekerPlayer = plugin.resolveSeeker(room, requestedSeekerUserId);
        room.setSeeker(seekerPlayer.getUser());
        room.setSeekerSelectionDeadline(null);
        room.getPlayers().forEach(p -> {
            p.setMapLoaded(false);
            if (p.getUser().getId().equals(seekerPlayer.getUser().getId())) {
                p.setMatchRole(MatchRole.SEEKER);
            } else {
                p.setMatchRole(MatchRole.HIDER);
            }
        });
        room.setMatchState(MatchState.LOADING_MAP);
        eventPublisher.publishSeekerSelected(room.getId(), seekerPlayer.getUser().getId());
    }

    private void startHideCountdown(RoomEntity room) {
        room.setMatchState(MatchState.HIDE_COUNTDOWN);
        room.setHideCountdownEndsAt(Instant.now().plusSeconds(matchProperties.hideCountdownSeconds()));
    }

    private RoomResponse publishTransition(RoomEntity room, String eventName) {
        eventPublisher.publishMatchStateChanged(room.getId(), room.getMatchState(), eventName);
        return broadcast(room);
    }

    private RoomResponse broadcast(RoomEntity room) {
        RoomResponse response = com.minigame.platform.room.RoomMapper.toResponse(room);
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

    private void assertState(RoomEntity room, MatchState expected) {
        if (room.getMatchState() != expected) {
            throw new BusinessException("INVALID_MATCH_STATE",
                    "Room must be in " + expected + " but was " + room.getMatchState());
        }
    }
}
