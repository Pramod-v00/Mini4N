package com.minigame.platform.room;

import com.minigame.platform.lobby.LobbyService;
import com.minigame.platform.match.MatchService;
import com.minigame.platform.room.dto.*;
import com.minigame.platform.security.SecurityUtils;
import jakarta.validation.Valid;
import org.springframework.web.bind.annotation.*;

import java.util.List;

/**
 * REST endpoints for room creation, joining, and host controls.
 */
@RestController
@RequestMapping("/api/rooms")
public class RoomController {

    private final RoomService roomService;
    private final LobbyService lobbyService;
    private final MatchService matchService;
    private final SecurityUtils securityUtils;

    public RoomController(RoomService roomService,
                          LobbyService lobbyService,
                          MatchService matchService,
                          SecurityUtils securityUtils) {
        this.roomService = roomService;
        this.lobbyService = lobbyService;
        this.matchService = matchService;
        this.securityUtils = securityUtils;
    }

    @PostMapping
    public RoomResponse create(@Valid @RequestBody CreateRoomRequest request) {
        return roomService.createRoom(securityUtils.currentUserId(), request);
    }

    @PostMapping("/join")
    public RoomResponse join(@Valid @RequestBody JoinRoomRequest request) {
        return roomService.joinByCode(securityUtils.currentUserId(), request);
    }

    @GetMapping("/public")
    public List<RoomResponse> listPublic() {
        return roomService.listPublicRooms();
    }

    @GetMapping("/active")
    public RoomResponse activeRoom() {
        return roomService.findActiveRoomForUser(securityUtils.currentUserId());
    }

    @GetMapping("/{roomId}")
    public RoomResponse get(@PathVariable Long roomId) {
        return roomService.getRoom(roomId);
    }

    @PostMapping("/{roomId}/leave")
    public RoomResponse leave(@PathVariable Long roomId) {
        return roomService.leaveRoom(securityUtils.currentUserId(), roomId);
    }

    @PostMapping("/{roomId}/reconnect")
    public RoomResponse reconnect(@PathVariable Long roomId) {
        return roomService.reconnect(securityUtils.currentUserId(), roomId);
    }

    @PatchMapping("/{roomId}/settings")
    public RoomResponse updateSettings(@PathVariable Long roomId,
                                       @Valid @RequestBody UpdateRoomSettingsRequest request) {
        return roomService.updateSettings(securityUtils.currentUserId(), roomId, request);
    }

    @PutMapping("/{roomId}/game")
    public RoomResponse selectGame(@PathVariable Long roomId,
                                   @Valid @RequestBody SelectGameRequest request) {
        return roomService.selectGame(securityUtils.currentUserId(), roomId, request);
    }

    @PutMapping("/{roomId}/map")
    public RoomResponse selectMap(@PathVariable Long roomId,
                                  @Valid @RequestBody SelectMapRequest request) {
        return roomService.selectMap(securityUtils.currentUserId(), roomId, request);
    }

    @PostMapping("/{roomId}/kick/{targetUserId}")
    public RoomResponse kick(@PathVariable Long roomId, @PathVariable Long targetUserId) {
        return roomService.kickPlayer(securityUtils.currentUserId(), roomId, targetUserId);
    }

    @PostMapping("/{roomId}/transfer-host")
    public RoomResponse transferHost(@PathVariable Long roomId,
                                     @Valid @RequestBody TransferHostRequest request) {
        return roomService.transferHost(securityUtils.currentUserId(), roomId, request);
    }
    @PostMapping("/{roomId}/ready")
    public RoomResponse ready(@PathVariable Long roomId,
                            @Valid @RequestBody ReadyRequest request) {

        return lobbyService.setReady(
                securityUtils.currentUserId(),
                roomId,
                request.ready()
        );
    }
    @PostMapping("/{roomId}/start")
    public RoomResponse start(@PathVariable Long roomId) {
        return lobbyService.startMatch(securityUtils.currentUserId(), roomId);
    }

    @PostMapping("/{roomId}/seeker")
    public RoomResponse selectSeeker(@PathVariable Long roomId,
                                     @RequestBody(required = false) SelectSeekerRequest request) {
        Long seekerUserId = request != null ? request.userId() : null;
        return matchService.assignSeeker(securityUtils.currentUserId(), roomId, seekerUserId);
    }

    @PostMapping("/{roomId}/map-loaded")
    public RoomResponse mapLoaded(@PathVariable Long roomId) {
        return matchService.reportMapLoaded(securityUtils.currentUserId(), roomId);
    }

    @PostMapping("/{roomId}/return-lobby")
    public RoomResponse returnToLobby(@PathVariable Long roomId) {
        return lobbyService.returnToLobby(securityUtils.currentUserId(), roomId);
    }
}
