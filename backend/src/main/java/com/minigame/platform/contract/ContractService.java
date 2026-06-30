package com.minigame.platform.contract;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import org.springframework.core.io.ClassPathResource;
import org.springframework.stereotype.Service;

import java.io.IOException;
import java.util.List;

@Service
public class ContractService {

    private final ObjectMapper objectMapper;
    private final JsonNode websocketContract;

    public ContractService(ObjectMapper objectMapper) throws IOException {
        this.objectMapper = objectMapper;
        this.websocketContract = objectMapper.readTree(
                new ClassPathResource("contracts/v1/websocket-contract.json").getInputStream());
    }

    public ContractManifestResponse manifest() {
        return new ContractManifestResponse(
                NetworkContractVersion.CURRENT,
                "/v3/api-docs",
                "/api/contracts/websocket",
                NetworkTopics.WS_ENDPOINT,
                List.of(
                        "/topic/room.{roomId}.state",
                        "/topic/room.{roomId}.chat",
                        "/topic/room.{roomId}.events",
                        "/topic/room.{roomId}.gameplay"
                ),
                NetworkTopics.personalSubscriptions()
        );
    }

    public JsonNode websocketContract() {
        return websocketContract;
    }

    public List<String> roomSubscriptionsFor(Long roomId) {
        return NetworkTopics.roomSubscriptions(roomId);
    }
}
