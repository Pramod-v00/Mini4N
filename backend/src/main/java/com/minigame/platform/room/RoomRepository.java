package com.minigame.platform.room;

import com.minigame.platform.match.MatchState;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.List;
import java.util.Optional;

public interface RoomRepository extends JpaRepository<RoomEntity, Long> {

    Optional<RoomEntity> findByRoomCode(String roomCode);

    boolean existsByRoomCode(String roomCode);

    @Query("SELECT r FROM RoomEntity r WHERE r.visibility = 'PUBLIC' AND r.matchState = 'WAITING' ORDER BY r.updatedAt DESC")
    List<RoomEntity> findPublicWaitingRooms();

    @Query("SELECT DISTINCT r FROM RoomEntity r JOIN FETCH r.host LEFT JOIN FETCH r.selectedGame LEFT JOIN FETCH r.selectedMap WHERE r.id = :id")
    Optional<RoomEntity> findByIdWithDetails(Long id);

    @Query("""
            SELECT DISTINCT r FROM RoomEntity r
            JOIN FETCH r.host
            LEFT JOIN FETCH r.seeker
            LEFT JOIN FETCH r.players p
            LEFT JOIN FETCH p.user
            LEFT JOIN FETCH r.selectedGame
            LEFT JOIN FETCH r.selectedMap
            WHERE r.id = :id
            """)
    Optional<RoomEntity> findByIdWithPlayers(Long id);

    @Query("""
            SELECT DISTINCT r FROM RoomEntity r
            LEFT JOIN FETCH r.players p
            LEFT JOIN FETCH p.user
            LEFT JOIN FETCH r.selectedGame
            LEFT JOIN FETCH r.host
            WHERE r.matchState IN :states
            """)
    List<RoomEntity> findByMatchStateIn(@Param("states") List<MatchState> states);
}
