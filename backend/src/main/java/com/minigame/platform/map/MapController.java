package com.minigame.platform.map;

import com.minigame.platform.map.dto.MapResponse;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

/**
 * Public map metadata listing. Unity resolves scene names locally.
 */
@RestController
@RequestMapping("/api/maps")
public class MapController {

    private final MapRepository mapRepository;

    public MapController(MapRepository mapRepository) {
        this.mapRepository = mapRepository;
    }

    @GetMapping
    public List<MapResponse> listMaps(@RequestParam(required = false) String gameTypeId) {
        List<MapEntity> maps = gameTypeId != null
                ? mapRepository.findByGameTypeIdAndStatus(gameTypeId, "ACTIVE")
                : mapRepository.findAll();
        return maps.stream()
                .filter(m -> "ACTIVE".equals(m.getStatus()))
                .map(m -> new MapResponse(
                        m.getMapTypeId(),
                        m.getName(),
                        m.getVersion(),
                        m.getGameTypeId(),
                        m.getMaxPlayers(),
                        m.getSpawnPointCount(),
                        m.getSceneName(),
                        m.getAssetVersion(),
                        m.getDescription()))
                .toList();
    }
}
