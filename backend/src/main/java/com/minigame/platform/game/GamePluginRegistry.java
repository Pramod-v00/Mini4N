package com.minigame.platform.game;

import com.minigame.platform.common.exception.BusinessException;
import org.springframework.stereotype.Service;

import java.util.List;
import java.util.Map;
import java.util.function.Function;
import java.util.stream.Collectors;

/**
 * Resolves game plugins by type id for platform-agnostic room operations.
 */
@Service
public class GamePluginRegistry {

    private final Map<String, GamePlugin> pluginsByTypeId;

    public GamePluginRegistry(List<GamePlugin> plugins) {
        this.pluginsByTypeId = plugins.stream()
                .collect(Collectors.toMap(GamePlugin::getGameTypeId, Function.identity()));
    }

    public GamePlugin require(String gameTypeId) {
        GamePlugin plugin = pluginsByTypeId.get(gameTypeId);
        if (plugin == null) {
            throw new BusinessException("UNKNOWN_GAME", "No plugin registered for game: " + gameTypeId);
        }
        return plugin;
    }

    public GamePlugin find(String gameTypeId) {
        return pluginsByTypeId.get(gameTypeId);
    }

    public GameplayPlugin requireGameplay(String gameTypeId) {
        GamePlugin plugin = require(gameTypeId);
        if (!(plugin instanceof GameplayPlugin gameplay)) {
            throw new BusinessException("NO_GAMEPLAY", "Game does not support gameplay actions: " + gameTypeId);
        }
        return gameplay;
    }
}
