package com.minigame.platform.room;

import com.minigame.platform.game.GameEntity;
import com.minigame.platform.map.MapEntity;
import com.minigame.platform.match.MatchState;
import com.minigame.platform.user.UserEntity;
import jakarta.persistence.*;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
@Entity
@Table(name = "rooms")
public class RoomEntity {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "room_code", nullable = false, unique = true, length = 8)
    private String roomCode;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "host_user_id", nullable = false)
    private UserEntity host;

    @Column(name = "max_players", nullable = false)
    private int maxPlayers;

    @Enumerated(EnumType.STRING)
    @Column(nullable = false, length = 16)
    private RoomVisibility visibility = RoomVisibility.PRIVATE;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "selected_game_id")
    private GameEntity selectedGame;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "selected_map_id")
    private MapEntity selectedMap;

    @Enumerated(EnumType.STRING)
    @Column(name = "match_state", nullable = false, length = 32)
    private MatchState matchState = MatchState.WAITING;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "seeker_user_id")
    private UserEntity seeker;

    @Column(name = "seeker_selection_deadline")
    private Instant seekerSelectionDeadline;

    @Column(name = "hide_countdown_ends_at")
    private Instant hideCountdownEndsAt;

    @Column(name = "match_started_at")
    private Instant matchStartedAt;

    @Column(name = "settings_json")
    private String settingsJson;

    @Column(name = "created_at", nullable = false, updatable = false)
    private Instant createdAt = Instant.now();

    @Column(name = "updated_at", nullable = false)
    private Instant updatedAt = Instant.now();

    @OneToMany(mappedBy = "room", cascade = CascadeType.ALL, orphanRemoval = true)
    private List<RoomPlayerEntity> players = new ArrayList<>();

    @PreUpdate
    void onUpdate() {
        updatedAt = Instant.now();
    }

    public Long getId() {
        return id;
    }

    public String getRoomCode() {
        return roomCode;
    }

    public void setRoomCode(String roomCode) {
        this.roomCode = roomCode;
    }

    public UserEntity getHost() {
        return host;
    }

    public void setHost(UserEntity host) {
        this.host = host;
    }

    public int getMaxPlayers() {
        return maxPlayers;
    }

    public void setMaxPlayers(int maxPlayers) {
        this.maxPlayers = maxPlayers;
    }

    public RoomVisibility getVisibility() {
        return visibility;
    }

    public void setVisibility(RoomVisibility visibility) {
        this.visibility = visibility;
    }

    public GameEntity getSelectedGame() {
        return selectedGame;
    }

    public void setSelectedGame(GameEntity selectedGame) {
        this.selectedGame = selectedGame;
    }

    public MapEntity getSelectedMap() {
        return selectedMap;
    }

    public void setSelectedMap(MapEntity selectedMap) {
        this.selectedMap = selectedMap;
    }

    public MatchState getMatchState() {
        return matchState;
    }

    public void setMatchState(MatchState matchState) {
        this.matchState = matchState;
    }

    public UserEntity getSeeker() {
        return seeker;
    }

    public void setSeeker(UserEntity seeker) {
        this.seeker = seeker;
    }

    public Instant getSeekerSelectionDeadline() {
        return seekerSelectionDeadline;
    }

    public void setSeekerSelectionDeadline(Instant seekerSelectionDeadline) {
        this.seekerSelectionDeadline = seekerSelectionDeadline;
    }

    public Instant getHideCountdownEndsAt() {
        return hideCountdownEndsAt;
    }

    public void setHideCountdownEndsAt(Instant hideCountdownEndsAt) {
        this.hideCountdownEndsAt = hideCountdownEndsAt;
    }

    public Instant getMatchStartedAt() {
        return matchStartedAt;
    }

    public void setMatchStartedAt(Instant matchStartedAt) {
        this.matchStartedAt = matchStartedAt;
    }

    public String getSettingsJson() {
        return settingsJson;
    }

    public void setSettingsJson(String settingsJson) {
        this.settingsJson = settingsJson;
    }

    public Instant getUpdatedAt() {
        return updatedAt;
    }

    public List<RoomPlayerEntity> getPlayers() {
        return players;
    }

    public boolean isHost(Long userId) {
        return host.getId().equals(userId);
    }

    public int activePlayerCount() {
        return (int) players.stream()
                .filter(p -> p.getConnectionState() != PlayerConnectionState.DISCONNECTED
                        || p.isWithinReconnectGrace())
                .count();
    }

    public void clearMatchSession() {
        seeker = null;
        seekerSelectionDeadline = null;
        hideCountdownEndsAt = null;
        matchStartedAt = null;
        players.forEach(RoomPlayerEntity::resetMatchFields);
    }

    public boolean allConnectedPlayersMapLoaded() {
        return players.stream()
                .filter(p -> p.getConnectionState() == PlayerConnectionState.CONNECTED)
                .allMatch(RoomPlayerEntity::isMapLoaded);
    }
}
