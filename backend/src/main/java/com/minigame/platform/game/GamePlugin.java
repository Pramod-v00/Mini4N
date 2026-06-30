package com.minigame.platform.game;

import com.minigame.platform.room.RoomEntity;
import com.minigame.platform.room.RoomPlayerEntity;

import java.util.List;

/**
 * Extension point for game-specific validation and match lifecycle.
 * Core modules depend on this interface, never on concrete game types.
 */
public interface GamePlugin {

    /** Stable identifier matching {@code games.game_type_id}. */
    String getGameTypeId();

    /** Validates room settings before match start (player counts, mode options). */
    void validateRoomForStart(RoomEntity room);

    /** Seconds hiders have to hide before seeking begins. */
    default int hideCountdownSeconds() {
        return 30;
    }

    /**
     * Resolves the seeker from an optional host pick. When {@code requestedSeekerUserId} is null,
     * the plugin chooses randomly among eligible players.
     */
    default RoomPlayerEntity resolveSeeker(RoomEntity room, Long requestedSeekerUserId) {
        List<RoomPlayerEntity> eligible = room.getPlayers().stream()
                .filter(p -> p.getConnectionState() == com.minigame.platform.room.PlayerConnectionState.CONNECTED)
                .toList();
        if (eligible.isEmpty()) {
            throw new com.minigame.platform.common.exception.BusinessException(
                    "NO_ELIGIBLE_SEEKER", "No connected players available for seeker role");
        }
        if (requestedSeekerUserId != null) {
            return eligible.stream()
                    .filter(p -> p.getUser().getId().equals(requestedSeekerUserId))
                    .findFirst()
                    .orElseThrow(() -> new com.minigame.platform.common.exception.BusinessException(
                            "INVALID_SEEKER", "Selected player is not eligible to be seeker"));
        }
        int index = java.util.concurrent.ThreadLocalRandom.current().nextInt(eligible.size());
        return eligible.get(index);
    }

    /** Human-readable name for logging. */
    default String getDisplayName() {
        return getGameTypeId();
    }
}
