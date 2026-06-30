package com.minigame.platform;

import com.minigame.platform.auth.dto.RegisterRequest;
import com.minigame.platform.auth.dto.TokenResponse;
import com.minigame.platform.common.Vec3;
import com.minigame.platform.gameplay.GameplayService;
import com.minigame.platform.gameplay.dto.HeartbeatRequest;
import com.minigame.platform.gameplay.dto.PushRequest;
import com.minigame.platform.gameplay.dto.TagRequest;
import com.minigame.platform.lobby.LobbyService;
import com.minigame.platform.match.MatchRole;
import com.minigame.platform.match.MatchService;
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
class Phase3IntegrationTest {

    @Autowired
    MockMvc mockMvc;

    @Autowired
    LobbyService lobbyService;

    @Autowired
    MatchService matchService;

    @Autowired
    GameplayService gameplayService;

    @Autowired
    UserRepository userRepository;

    @Test
    void seekingPhaseHeartbeatTagPushAndWin() throws Exception {
        TokenResponse alice = register("alice3", "alice3@test.com", "Alice");
        TokenResponse bob = register("bob3", "bob3@test.com", "Bob");
        Long aliceId = userRepository.findByUsername("alice3").orElseThrow().getId();
        Long bobId = userRepository.findByUsername("bob3").orElseThrow().getId();

        RoomResponse room = createAndStartSeeking(alice, bob, aliceId, bobId);

        mockMvc.perform(post("/api/rooms/" + room.id() + "/gameplay/heartbeat")
                        .header("Authorization", "Bearer " + alice.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(new HeartbeatRequest(1.0, 0.0, 2.0))))
                .andExpect(status().isOk());
        mockMvc.perform(post("/api/rooms/" + room.id() + "/gameplay/heartbeat")
                        .header("Authorization", "Bearer " + bob.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(new HeartbeatRequest(1.0, 0.0, 2.0))))
                .andExpect(status().isOk());

        mockMvc.perform(post("/api/rooms/" + room.id() + "/gameplay/push")
                        .header("Authorization", "Bearer " + alice.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(new PushRequest(bobId, 0.0, 1.0, 0.0))))
                .andExpect(status().isOk());

        mockMvc.perform(post("/api/rooms/" + room.id() + "/gameplay/tag")
                        .header("Authorization", "Bearer " + bob.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(new TagRequest(aliceId, 1.0, 0.0, 2.0))))
                .andExpect(status().isOk());

        RoomResponse finished = read(mockMvc.perform(get("/api/rooms/" + room.id())
                        .header("Authorization", "Bearer " + alice.accessToken()))
                .andExpect(status().isOk())
                .andReturn(), RoomResponse.class);

        assertThat(finished.matchState()).isEqualTo(MatchState.FINISHED);
        assertThat(finished.players()).anyMatch(p -> p.userId().equals(aliceId) && p.eliminated());
    }

    private RoomResponse createAndStartSeeking(TokenResponse alice, TokenResponse bob,
                                               Long aliceId, Long bobId) throws Exception {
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
        mockMvc.perform(post("/api/rooms/" + room.id() + "/start")
                        .header("Authorization", "Bearer " + alice.accessToken()))
                .andExpect(status().isOk());
        mockMvc.perform(post("/api/rooms/" + room.id() + "/seeker")
                        .header("Authorization", "Bearer " + alice.accessToken())
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json(new SelectSeekerRequest(bobId))))
                .andExpect(status().isOk());
        mockMvc.perform(post("/api/rooms/" + room.id() + "/map-loaded")
                        .header("Authorization", "Bearer " + alice.accessToken()))
                .andExpect(status().isOk());
        mockMvc.perform(post("/api/rooms/" + room.id() + "/map-loaded")
                        .header("Authorization", "Bearer " + bob.accessToken()))
                .andExpect(status().isOk());

        Thread.sleep(1100);
        matchService.processScheduledTransitions();

        RoomResponse seeking = read(mockMvc.perform(get("/api/rooms/" + room.id())
                        .header("Authorization", "Bearer " + alice.accessToken()))
                .andExpect(status().isOk())
                .andReturn(), RoomResponse.class);
        assertThat(seeking.matchState()).isEqualTo(MatchState.SEEKING);
        assertThat(seeking.players()).anyMatch(p -> p.userId().equals(bobId) && p.matchRole() == MatchRole.SEEKER);
        return seeking;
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
