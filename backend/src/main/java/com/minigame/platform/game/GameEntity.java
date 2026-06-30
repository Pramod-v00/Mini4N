package com.minigame.platform.game;

import jakarta.persistence.*;

/**
 * Game metadata row. Gameplay logic lives in {@link GamePlugin} implementations.
 */
@Entity
@Table(name = "games")
public class GameEntity {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "game_type_id", nullable = false, unique = true, length = 64)
    private String gameTypeId;

    @Column(nullable = false, length = 128)
    private String name;

    @Column(name = "min_players", nullable = false)
    private int minPlayers;

    @Column(name = "max_players", nullable = false)
    private int maxPlayers;

    @Column(nullable = false, length = 32)
    private String status;

    @Column(length = 512)
    private String description;

    public Long getId() {
        return id;
    }

    public String getGameTypeId() {
        return gameTypeId;
    }

    public void setGameTypeId(String gameTypeId) {
        this.gameTypeId = gameTypeId;
    }

    public String getName() {
        return name;
    }

    public int getMinPlayers() {
        return minPlayers;
    }

    public int getMaxPlayers() {
        return maxPlayers;
    }

    public String getStatus() {
        return status;
    }

    public String getDescription() {
        return description;
    }
}
