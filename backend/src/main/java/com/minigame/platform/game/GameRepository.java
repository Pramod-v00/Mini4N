package com.minigame.platform.game;

import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;
import java.util.Optional;

public interface GameRepository extends JpaRepository<GameEntity, Long> {

    Optional<GameEntity> findByGameTypeId(String gameTypeId);

    List<GameEntity> findByStatus(String status);
}
