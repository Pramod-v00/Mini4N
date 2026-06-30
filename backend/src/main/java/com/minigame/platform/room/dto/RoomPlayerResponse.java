package com.minigame.platform.room.dto;

import com.minigame.platform.match.MatchRole;
import com.minigame.platform.room.PlayerConnectionState;

public record RoomPlayerResponse(
        Long userId,
        String username,
        String displayName,
        boolean ready,
        PlayerConnectionState connectionState,
        boolean host,
        MatchRole matchRole,
        boolean mapLoaded,
        boolean eliminated,
        double posX,
        double posY,
        double posZ
) {
}
