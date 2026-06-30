package com.minigame.platform.map;

import org.springframework.data.jpa.repository.JpaRepository;

import java.util.List;
import java.util.Optional;

public interface MapRepository extends JpaRepository<MapEntity, Long> {

    Optional<MapEntity> findByMapTypeId(String mapTypeId);

    List<MapEntity> findByGameTypeIdAndStatus(String gameTypeId, String status);
}
