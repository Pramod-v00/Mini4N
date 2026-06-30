package com.minigame.platform.websocket;

import com.minigame.platform.room.RoomPlayerRepository;
import com.minigame.platform.room.RoomService;
import com.minigame.platform.security.PlatformUserDetails;
import org.springframework.context.event.EventListener;
import org.springframework.messaging.simp.stomp.StompHeaderAccessor;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.stereotype.Component;
import org.springframework.web.socket.messaging.SessionDisconnectEvent;

/**
 * Marks room players disconnected when their WebSocket session ends.
 */
@Component
public class StompDisconnectListener {

    private final RoomPlayerRepository roomPlayerRepository;
    private final RoomService roomService;

    public StompDisconnectListener(RoomPlayerRepository roomPlayerRepository, RoomService roomService) {
        this.roomPlayerRepository = roomPlayerRepository;
        this.roomService = roomService;
    }

    @EventListener
    public void onDisconnect(SessionDisconnectEvent event) {
        StompHeaderAccessor accessor = StompHeaderAccessor.wrap(event.getMessage());
        if (accessor.getUser() instanceof UsernamePasswordAuthenticationToken auth
                && auth.getPrincipal() instanceof PlatformUserDetails details) {
            Long userId = details.getUserId();
            roomPlayerRepository.findByUserId(userId).forEach(m ->
                    roomService.markDisconnected(userId, m.getRoom().getId()));
        }
    }
}
