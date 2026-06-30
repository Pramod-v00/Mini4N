package com.minigame.platform.game;

import com.minigame.platform.game.dto.GameResponse;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

/**
 * Public game metadata listing for data-driven game selection.
 */
@RestController
@RequestMapping("/api/games")
public class GameController {

    private final GameRepository gameRepository;

    public GameController(GameRepository gameRepository) {
        this.gameRepository = gameRepository;
    }

    @GetMapping
    public List<GameResponse> listGames() {
        return gameRepository.findByStatus("ACTIVE").stream()
                .map(g -> new GameResponse(
                        g.getGameTypeId(),
                        g.getName(),
                        g.getMinPlayers(),
                        g.getMaxPlayers(),
                        g.getDescription()))
                .toList();
    }
}
