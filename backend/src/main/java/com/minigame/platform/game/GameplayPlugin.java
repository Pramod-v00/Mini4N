package com.minigame.platform.game;

import com.minigame.platform.common.Vec3;
import com.minigame.platform.room.RoomEntity;
import com.minigame.platform.room.RoomPlayerEntity;

/**
 * Games with active in-match actions (tag, push) implement this alongside {@link GamePlugin}.
 */
public interface GameplayPlugin extends GamePlugin {

    /** Validates a tag attempt after platform distance and rate checks. */
    void validateTag(RoomEntity room, RoomPlayerEntity seeker, RoomPlayerEntity target, Vec3 seekerPos);

    /** Validates a push attempt after platform distance and cooldown checks. */
    void validatePush(RoomEntity room, RoomPlayerEntity pusher, RoomPlayerEntity target);

    /** @return true when the round should end (e.g. all hiders tagged). */
    boolean isRoundComplete(RoomEntity room);

    /** Winner user id, or null for draw / no winner. */
    Long resolveWinnerUserId(RoomEntity room);
}
