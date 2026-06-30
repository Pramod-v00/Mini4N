package com.minigame.platform;

import com.minigame.platform.auth.dto.RegisterRequest;
import com.minigame.platform.auth.dto.TokenResponse;
import com.minigame.platform.lobby.LobbyService;
import com.minigame.platform.match.MatchService;
import com.minigame.platform.match.MatchRole;
import com.minigame.platform.match.MatchState;
import com.minigame.platform.room.dto.CreateRoomRequest;
import com.minigame.platform.room.dto.JoinRoomRequest;
import com.minigame.platform.room.dto.RoomResponse;
import com.minigame.platform.room.dto.SelectSeekerRequest;
import com.minigame.platform.room.RoomVisibility;
import com.minigame.platform.user.UserRepository;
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
class Phase2IntegrationTest {

    @Autowired
    MockMvc mockMvc;

    @Autowired
    LobbyService lobbyService;

    @Autowired
    MatchService matchService;

    @Autowired
    UserRepository userRepository;

    @Test
    void matchFlowSeekerSelectionMapLoadAndHideCountdown() throws Exception {
        TokenResponse alice = register("alice2", "alice2@test.com", "Alice");
        TokenResponse bob = register("bob2", "bob2@test.com", "Bob");
        Long aliceId = userRepository.findByUsername("alice2").orElseThrow().getId();
        Long bobId = userRepository.findByUsername("bob2").orElseThrow().getId();

        CreateRoomRequest create = new CreateRoomRequest(
                RoomVisibility.PRIVATE, 4, "hide-and-seek", "hs-village-v1", null);
        RoomResponse room = read(mockMvc.perform(post("/api/rooms")
                        .header("Authorization", "Bearer " + alice.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(create)))
                .andExpect(status().isOk())
                .andReturn(), RoomResponse.class);

        mockMvc.perform(post("/api/rooms/join")
                        .header("Authorization", "Bearer " + bob.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(new JoinRoomRequest(room.roomCode()))))
                .andExpect(status().isOk());

        lobbyService.setReady(bobId, room.id(), true);

        RoomResponse selecting = read(mockMvc.perform(post("/api/rooms/" + room.id() + "/start")
                        .header("Authorization", "Bearer " + alice.accessToken()))
                .andExpect(status().isOk())
                .andReturn(), RoomResponse.class);
        assertThat(selecting.matchState()).isEqualTo(MatchState.SELECTING_SEEKER);

        RoomResponse loading = read(mockMvc.perform(post("/api/rooms/" + room.id() + "/seeker")
                        .header("Authorization", "Bearer " + alice.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(new SelectSeekerRequest(bobId))))
                .andExpect(status().isOk())
                .andReturn(), RoomResponse.class);
        assertThat(loading.matchState()).isEqualTo(MatchState.LOADING_MAP);
        assertThat(loading.seekerUserId()).isEqualTo(bobId);
        assertThat(loading.players()).anyMatch(p -> p.userId().equals(bobId) && p.matchRole() == MatchRole.SEEKER);
        assertThat(loading.players()).anyMatch(p -> p.userId().equals(aliceId) && p.matchRole() == MatchRole.HIDER);

        mockMvc.perform(post("/api/rooms/" + room.id() + "/map-loaded")
                        .header("Authorization", "Bearer " + alice.accessToken()))
                .andExpect(status().isOk());
        RoomResponse countdown = read(mockMvc.perform(post("/api/rooms/" + room.id() + "/map-loaded")
                        .header("Authorization", "Bearer " + bob.accessToken()))
                .andExpect(status().isOk())
                .andReturn(), RoomResponse.class);
        assertThat(countdown.matchState()).isEqualTo(MatchState.HIDE_COUNTDOWN);
        assertThat(countdown.hideCountdownEndsAt()).isNotNull();

        Thread.sleep(1100);
        matchService.processScheduledTransitions();

        RoomResponse seeking = read(mockMvc.perform(get("/api/rooms/" + room.id())
                        .header("Authorization", "Bearer " + alice.accessToken()))
                .andExpect(status().isOk())
                .andReturn(), RoomResponse.class);
        assertThat(seeking.matchState()).isEqualTo(MatchState.SEEKING);
    }

    private TokenResponse register(String username, String email, String displayName) throws Exception {
        RegisterRequest register = new RegisterRequest(username, email, "password123", displayName);
        MvcResult reg = mockMvc.perform(post("/api/auth/register")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(register)))
                .andExpect(status().isOk())
                .andReturn();
        return read(reg, TokenResponse.class);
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
