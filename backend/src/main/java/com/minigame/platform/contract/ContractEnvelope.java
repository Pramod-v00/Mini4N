package com.minigame.platform.contract;

import java.time.Instant;

/**
 * Standard server-to-client WebSocket message envelope.
 */
public record ContractEnvelope<T>(
        String contractVersion,
        String event,
        Instant timestamp,
        T payload
) {
    public static <T> ContractEnvelope<T> of(String event, T payload) {
        return new ContractEnvelope<>(NetworkContractVersion.CURRENT, event, Instant.now(), payload);
    }
}
