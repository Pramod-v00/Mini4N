package com.minigame.platform.room;

import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;
import java.util.Optional;

public interface RoomPlayerRepository extends JpaRepository<RoomPlayerEntity, Long> {

    Optional<RoomPlayerEntity> findByRoomIdAndUserId(Long roomId, Long userId);

    List<RoomPlayerEntity> findByUserId(Long userId);

    Optional<RoomPlayerEntity> findFirstByUserIdAndRoomMatchState(Long userId, com.minigame.platform.match.MatchState matchState);
}
