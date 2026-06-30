package com.minigame.platform.room;

import com.minigame.platform.common.Vec3;
import com.minigame.platform.match.MatchRole;
import com.minigame.platform.user.UserEntity;
import jakarta.persistence.*;
import java.time.Instant;

/**
 * Membership of a user in a room, including ready and connection state.
 */
@Entity
@Table(name = "room_players", uniqueConstraints = @UniqueConstraint(columnNames = {"room_id", "user_id"}))
public class RoomPlayerEntity {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "room_id", nullable = false)
    private RoomEntity room;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "user_id", nullable = false)
    private UserEntity user;

    @Column(nullable = false)
    private boolean ready = false;

    @Enumerated(EnumType.STRING)
    @Column(name = "connection_state", nullable = false, length = 32)
    private PlayerConnectionState connectionState = PlayerConnectionState.CONNECTED;

    @Column(name = "disconnected_at")
    private Instant disconnectedAt;

    @Enumerated(EnumType.STRING)
    @Column(name = "match_role", length = 16)
    private MatchRole matchRole;

    @Column(name = "map_loaded", nullable = false)
    private boolean mapLoaded = false;

    @Column(name = "pos_x", nullable = false)
    private double posX;

    @Column(name = "pos_y", nullable = false)
    private double posY;

    @Column(name = "pos_z", nullable = false)
    private double posZ;

    @Column(name = "last_heartbeat_at")
    private Instant lastHeartbeatAt;

    @Column(name = "last_push_at")
    private Instant lastPushAt;

    @Column(name = "eliminated", nullable = false)
    private boolean eliminated = false;

    @Column(name = "joined_at", nullable = false, updatable = false)
    private Instant joinedAt = Instant.now();

    public Long getId() {
        return id;
    }

    public RoomEntity getRoom() {
        return room;
    }

    public void setRoom(RoomEntity room) {
        this.room = room;
    }

    public UserEntity getUser() {
        return user;
    }

    public void setUser(UserEntity user) {
        this.user = user;
    }

    public boolean isReady() {
        return ready;
    }

    public void setReady(boolean ready) {
        this.ready = ready;
    }

    public PlayerConnectionState getConnectionState() {
        return connectionState;
    }

    public void setConnectionState(PlayerConnectionState connectionState) {
        this.connectionState = connectionState;
    }

    public Instant getDisconnectedAt() {
        return disconnectedAt;
    }

    public MatchRole getMatchRole() {
        return matchRole;
    }

    public void setMatchRole(MatchRole matchRole) {
        this.matchRole = matchRole;
    }

    public boolean isMapLoaded() {
        return mapLoaded;
    }

    public void setMapLoaded(boolean mapLoaded) {
        this.mapLoaded = mapLoaded;
    }

    public void resetMatchFields() {
        this.matchRole = null;
        this.mapLoaded = false;
        this.posX = 0;
        this.posY = 0;
        this.posZ = 0;
        this.lastHeartbeatAt = null;
        this.lastPushAt = null;
        this.eliminated = false;
    }

    public Vec3 position() {
        return new Vec3(posX, posY, posZ);
    }

    public void updatePosition(Vec3 pos) {
        this.posX = pos.x();
        this.posY = pos.y();
        this.posZ = pos.z();
    }

    public double getPosX() {
        return posX;
    }

    public double getPosY() {
        return posY;
    }

    public double getPosZ() {
        return posZ;
    }

    public Instant getLastHeartbeatAt() {
        return lastHeartbeatAt;
    }

    public void setLastHeartbeatAt(Instant lastHeartbeatAt) {
        this.lastHeartbeatAt = lastHeartbeatAt;
    }

    public Instant getLastPushAt() {
        return lastPushAt;
    }

    public void setLastPushAt(Instant lastPushAt) {
        this.lastPushAt = lastPushAt;
    }

    public boolean isEliminated() {
        return eliminated;
    }

    public void setEliminated(boolean eliminated) {
        this.eliminated = eliminated;
    }

    public boolean isActiveInMatch() {
        return !eliminated && connectionState == PlayerConnectionState.CONNECTED;
    }

    public void markDisconnected(Instant at) {
        this.connectionState = PlayerConnectionState.DISCONNECTED;
        this.disconnectedAt = at;
        this.ready = false;
    }

    public void markConnected() {
        this.connectionState = PlayerConnectionState.CONNECTED;
        this.disconnectedAt = null;
    }

    public void markReconnecting() {
        this.connectionState = PlayerConnectionState.RECONNECTING;
    }

    /**
     * @param graceSeconds reconnect window after disconnect
     */
    public boolean isWithinReconnectGrace() {
        if (disconnectedAt == null) {
            return false;
        }
        return Instant.now().isBefore(disconnectedAt.plusSeconds(60));
    }

    public boolean isWithinReconnectGrace(int graceSeconds) {
        if (disconnectedAt == null) {
            return false;
        }
        return Instant.now().isBefore(disconnectedAt.plusSeconds(graceSeconds));
    }
}
