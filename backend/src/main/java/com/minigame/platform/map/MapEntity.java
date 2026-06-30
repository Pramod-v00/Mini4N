package com.minigame.platform.map;

import jakarta.persistence.*;

/**
 * Map metadata. Unity resolves {@link #sceneName} locally; server never stores assets.
 */
@Entity
@Table(name = "maps")
public class MapEntity {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "map_type_id", nullable = false, unique = true, length = 64)
    private String mapTypeId;

    @Column(nullable = false, length = 128)
    private String name;

    @Column(nullable = false, length = 32)
    private String version;

    @Column(name = "game_type_id", nullable = false, length = 64)
    private String gameTypeId;

    @Column(name = "max_players", nullable = false)
    private int maxPlayers;

    @Column(name = "spawn_point_count", nullable = false)
    private int spawnPointCount;

    @Column(nullable = false, length = 32)
    private String status;

    @Column(name = "scene_name", nullable = false, length = 128)
    private String sceneName;

    @Column(name = "asset_version", nullable = false, length = 32)
    private String assetVersion;

    @Column(length = 512)
    private String description;

    public Long getId() {
        return id;
    }

    public String getMapTypeId() {
        return mapTypeId;
    }

    public String getName() {
        return name;
    }

    public String getVersion() {
        return version;
    }

    public String getGameTypeId() {
        return gameTypeId;
    }

    public int getMaxPlayers() {
        return maxPlayers;
    }

    public int getSpawnPointCount() {
        return spawnPointCount;
    }

    public String getStatus() {
        return status;
    }

    public String getSceneName() {
        return sceneName;
    }

    public String getAssetVersion() {
        return assetVersion;
    }

    public String getDescription() {
        return description;
    }
}
