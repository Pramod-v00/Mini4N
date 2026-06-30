package com.minigame.platform.contract;

import org.junit.jupiter.api.Test;

import static org.assertj.core.api.Assertions.assertThat;

class ContractEnvelopeTest {

    @Test
    void envelopeUsesCurrentContractVersion() {
        ContractEnvelope<Long> envelope = ContractEnvelope.of("PlayerJoined", 42L);

        assertThat(envelope.contractVersion()).isEqualTo(NetworkContractVersion.CURRENT);
        assertThat(envelope.event()).isEqualTo("PlayerJoined");
        assertThat(envelope.timestamp()).isNotNull();
        assertThat(envelope.payload()).isEqualTo(42L);
    }
}
