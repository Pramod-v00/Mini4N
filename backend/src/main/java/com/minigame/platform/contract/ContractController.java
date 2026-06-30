package com.minigame.platform.contract;

import com.fasterxml.jackson.databind.JsonNode;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.List;

/**
 * Serves versioned networking contract metadata for REST and WebSocket clients.
 */
@RestController
@RequestMapping("/api/contracts")
public class ContractController {

    private final ContractService contractService;

    public ContractController(ContractService contractService) {
        this.contractService = contractService;
    }

    @GetMapping
    public ContractManifestResponse manifest() {
        return contractService.manifest();
    }

    @GetMapping("/websocket")
    public JsonNode websocketContract() {
        return contractService.websocketContract();
    }

    @GetMapping("/rooms/{roomId}/subscriptions")
    public List<String> roomSubscriptions(@PathVariable Long roomId) {
        return contractService.roomSubscriptionsFor(roomId);
    }
}
