package com.minigame.platform.contract;

import java.util.List;

public record ContractManifestResponse(
        String contractVersion,
        String restOpenApiPath,
        String websocketContractPath,
        String websocketEndpoint,
        List<String> roomSubscribeTopics,
        List<String> personalSubscribeTopics
) {
}
