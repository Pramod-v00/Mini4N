package com.minigame.platform;

import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.autoconfigure.web.servlet.AutoConfigureMockMvc;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.test.context.ActiveProfiles;
import org.springframework.test.web.servlet.MockMvc;

import static org.hamcrest.Matchers.*;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@SpringBootTest
@AutoConfigureMockMvc
@ActiveProfiles("test")
class Phase4IntegrationTest {

    @Autowired
    MockMvc mockMvc;

    @Test
    void contractManifestAndOpenApiArePublished() throws Exception {
        mockMvc.perform(get("/api/contracts"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.contractVersion").value("1.0.0"))
                .andExpect(jsonPath("$.restOpenApiPath").value("/v3/api-docs"))
                .andExpect(jsonPath("$.websocketContractPath").value("/api/contracts/websocket"))
                .andExpect(jsonPath("$.roomSubscribeTopics", hasSize(4)))
                .andExpect(jsonPath("$.personalSubscribeTopics[0]").value("/user/queue/errors"));

        mockMvc.perform(get("/api/contracts/websocket"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.contractVersion").value("1.0.0"))
                .andExpect(jsonPath("$.envelope.fields.event").exists());

        mockMvc.perform(get("/api/contracts/rooms/42/subscriptions"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$", hasItem("/topic/room.42.state")))
                .andExpect(jsonPath("$", hasItem("/topic/room.42.gameplay")));

        mockMvc.perform(get("/v3/api-docs"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.openapi").exists())
                .andExpect(jsonPath("$.paths['/api/auth/login']").exists())
                .andExpect(jsonPath("$.paths['/api/rooms/{roomId}/gameplay/tag']").exists());
    }
}
