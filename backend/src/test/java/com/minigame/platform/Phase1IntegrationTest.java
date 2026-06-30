package com.minigame.platform;

import com.minigame.platform.auth.dto.LoginRequest;
import com.minigame.platform.auth.dto.RegisterRequest;
import com.minigame.platform.auth.dto.TokenResponse;
import com.minigame.platform.room.dto.CreateRoomRequest;
import com.minigame.platform.room.dto.JoinRoomRequest;
import com.minigame.platform.room.dto.RoomResponse;
import com.minigame.platform.room.RoomVisibility;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.autoconfigure.web.servlet.AutoConfigureMockMvc;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.http.MediaType;
import org.springframework.test.context.ActiveProfiles;
import org.springframework.test.web.servlet.MockMvc;
import org.springframework.test.web.servlet.MvcResult;

import static org.assertj.core.api.Assertions.assertThat;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.*;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@SpringBootTest
@AutoConfigureMockMvc
@ActiveProfiles("test")
class Phase1IntegrationTest {

    @Autowired
    MockMvc mockMvc;

    @Test
    void authRegisterLoginAndCreateJoinRoom() throws Exception {
        RegisterRequest register = new RegisterRequest("alice", "alice@test.com", "password123", "Alice");
        MvcResult reg = mockMvc.perform(post("/api/auth/register")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(register)))
                .andExpect(status().isOk())
                .andReturn();
        TokenResponse aliceTokens = read(reg, TokenResponse.class);

        RegisterRequest registerBob = new RegisterRequest("bob", "bob@test.com", "password123", "Bob");
        mockMvc.perform(post("/api/auth/register")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(registerBob)))
                .andExpect(status().isOk());

        LoginRequest login = new LoginRequest("bob", "password123");
        MvcResult loginResult = mockMvc.perform(post("/api/auth/login")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(login)))
                .andExpect(status().isOk())
                .andReturn();
        TokenResponse bobTokens = read(loginResult, TokenResponse.class);

        CreateRoomRequest create = new CreateRoomRequest(
                RoomVisibility.PRIVATE, 4, "hide-and-seek", "hs-village-v1", null);
        MvcResult roomResult = mockMvc.perform(post("/api/rooms")
                        .header("Authorization", "Bearer " + aliceTokens.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(create)))
                .andExpect(status().isOk())
                .andReturn();
        RoomResponse room = read(roomResult, RoomResponse.class);
        assertThat(room.roomCode()).hasSize(6);
        assertThat(room.hostUserId()).isNotNull();

        JoinRoomRequest join = new JoinRoomRequest(room.roomCode());
        mockMvc.perform(post("/api/rooms/join")
                        .header("Authorization", "Bearer " + bobTokens.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(join)))
                .andExpect(status().isOk());

        mockMvc.perform(get("/api/games"))
                .andExpect(status().isOk());
        mockMvc.perform(get("/api/maps?gameTypeId=hide-and-seek"))
                .andExpect(status().isOk());
    }

    private static final com.fasterxml.jackson.databind.ObjectMapper MAPPER =
            new com.fasterxml.jackson.databind.ObjectMapper().findAndRegisterModules();

    private static String json(Object value) throws Exception {
        return MAPPER.writeValueAsString(value);
    }

    private static <T> T read(MvcResult result, Class<T> type) throws Exception {
        return MAPPER.readValue(result.getResponse().getContentAsString(), type);
    }
}
