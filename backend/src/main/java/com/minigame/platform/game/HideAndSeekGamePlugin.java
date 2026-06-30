package com.minigame.platform.game;

import com.minigame.platform.common.Vec3;
import com.minigame.platform.common.exception.BusinessException;
import com.minigame.platform.match.MatchRole;
import com.minigame.platform.room.RoomEntity;
import com.minigame.platform.room.RoomPlayerEntity;
import org.springframework.stereotype.Component;

/**
 * Hide & Seek game plugin: lobby validation, seeker selection, and gameplay rules.
 */
@Component
public class HideAndSeekGamePlugin implements GameplayPlugin {

    public static final String GAME_TYPE_ID = "hide-and-seek";

    @Override
    public String getGameTypeId() {
        return GAME_TYPE_ID;
    }

    @Override
    public int hideCountdownSeconds() {
        return 30;
    }

    @Override
    public void validateRoomForStart(RoomEntity room) {
        if (room.getSelectedGame() == null
                || !GAME_TYPE_ID.equals(room.getSelectedGame().getGameTypeId())) {
            throw new BusinessException("INVALID_GAME", "Hide & Seek requires hide-and-seek game selection");
        }
        if (room.getSelectedMap() == null) {
            throw new BusinessException("INVALID_MAP", "A map must be selected before starting");
        }
        if (!GAME_TYPE_ID.equals(room.getSelectedMap().getGameTypeId())) {
            throw new BusinessException("INVALID_MAP", "Selected map does not belong to Hide & Seek");
        }
        int count = room.getPlayers().size();
        int min = room.getSelectedGame().getMinPlayers();
        int max = Math.min(room.getMaxPlayers(), room.getSelectedGame().getMaxPlayers());
        if (count < min || count > max) {
            throw new BusinessException("INVALID_PLAYER_COUNT",
                    "Player count must be between " + min + " and " + max);
        }
    }

    @Override
    public void validateTag(RoomEntity room, RoomPlayerEntity seeker, RoomPlayerEntity target, Vec3 seekerPos) {
        if (seeker.getMatchRole() != MatchRole.SEEKER) {
            throw new BusinessException("NOT_SEEKER", "Only the seeker can tag");
        }
        if (seeker.isEliminated()) {
            throw new BusinessException("ELIMINATED", "Eliminated players cannot tag");
        }
        if (target.getMatchRole() != MatchRole.HIDER) {
            throw new BusinessException("INVALID_TARGET", "Can only tag hiders");
        }
        if (target.isEliminated()) {
            throw new BusinessException("ALREADY_TAGGED", "Target is already tagged");
        }
        if (!target.isActiveInMatch()) {
            throw new BusinessException("INVALID_TARGET", "Target is not active");
        }
    }

    @Override
    public void validatePush(RoomEntity room, RoomPlayerEntity pusher, RoomPlayerEntity target) {
        if (pusher.isEliminated()) {
            throw new BusinessException("ELIMINATED", "Eliminated players cannot push");
        }
        if (target.isEliminated()) {
            throw new BusinessException("INVALID_TARGET", "Cannot push eliminated players");
        }
        if (pusher.getUser().getId().equals(target.getUser().getId())) {
            throw new BusinessException("INVALID_PUSH", "Cannot push yourself");
        }
    }

    @Override
    public boolean isRoundComplete(RoomEntity room) {
        return room.getPlayers().stream()
                .filter(p -> p.getMatchRole() == MatchRole.HIDER)
                .filter(RoomPlayerEntity::isActiveInMatch)
                .noneMatch(p -> !p.isEliminated());
    }

    @Override
    public Long resolveWinnerUserId(RoomEntity room) {
        if (isRoundComplete(room)) {
            return room.getSeeker() != null ? room.getSeeker().getId() : null;
        }
        return null;
    }
}
