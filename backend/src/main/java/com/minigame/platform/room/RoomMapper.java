package com.minigame.platform.room;

import com.minigame.platform.room.dto.RoomPlayerResponse;
import com.minigame.platform.room.dto.RoomResponse;

/**
 * Maps room entities to API DTOs without exposing JPA graphs directly.
 */
public final class RoomMapper {

    private RoomMapper() {
    }

    public static RoomResponse toResponse(RoomEntity room) {
        return new RoomResponse(
                room.getId(),
                room.getRoomCode(),
                room.getHost().getId(),
                room.getHost().getDisplayName(),
                room.getMaxPlayers(),
                room.getVisibility(),
                room.getSelectedGame() != null ? room.getSelectedGame().getGameTypeId() : null,
                room.getSelectedGame() != null ? room.getSelectedGame().getName() : null,
                room.getSelectedMap() != null ? room.getSelectedMap().getMapTypeId() : null,
                room.getSelectedMap() != null ? room.getSelectedMap().getName() : null,
                room.getMatchState(),
                room.getSeeker() != null ? room.getSeeker().getId() : null,
                room.getSeekerSelectionDeadline(),
                room.getHideCountdownEndsAt(),
                room.getMatchStartedAt(),
                room.getSettingsJson(),
                room.getPlayers().stream().map(RoomMapper::toPlayer).toList()
        );
    }

    private static RoomPlayerResponse toPlayer(RoomPlayerEntity player) {
        return new RoomPlayerResponse(
                player.getUser().getId(),
                player.getUser().getUsername(),
                player.getUser().getDisplayName(),
                player.isReady(),
                player.getConnectionState(),
                player.getRoom().getHost().getId().equals(player.getUser().getId()),
                player.getMatchRole(),
                player.isMapLoaded(),
                player.isEliminated(),
                player.getPosX(),
                player.getPosY(),
                player.getPosZ()
        );
    }
}
