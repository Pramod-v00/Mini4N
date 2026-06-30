package com.minigame.platform.websocket;

import com.minigame.platform.security.JwtService;
import com.minigame.platform.security.PlatformUserDetails;
import org.springframework.messaging.Message;
import org.springframework.messaging.MessageChannel;
import org.springframework.messaging.simp.stomp.StompCommand;
import org.springframework.messaging.simp.stomp.StompHeaderAccessor;
import org.springframework.messaging.support.ChannelInterceptor;
import org.springframework.messaging.support.MessageHeaderAccessor;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.security.core.context.SecurityContextHolder;
import org.springframework.stereotype.Component;

/**
 * Validates JWT on STOMP CONNECT and attaches the platform user to the session.
 */
@Component
public class StompAuthChannelInterceptor implements ChannelInterceptor {

    private final JwtService jwtService;
    private final ConnectionRegistry connectionRegistry;

    public StompAuthChannelInterceptor(JwtService jwtService, ConnectionRegistry connectionRegistry) {
        this.jwtService = jwtService;
        this.connectionRegistry = connectionRegistry;
    }

    @Override
    public Message<?> preSend(Message<?> message, MessageChannel channel) {
        StompHeaderAccessor accessor = MessageHeaderAccessor.getAccessor(message, StompHeaderAccessor.class);
        if (accessor == null) {
            return message;
        }
        if (StompCommand.CONNECT.equals(accessor.getCommand())) {
            String token = resolveToken(accessor);
            if (token == null || !jwtService.isAccessToken(token)) {
                throw new IllegalArgumentException("Missing or invalid JWT on CONNECT");
            }
            Long userId = jwtService.extractUserId(token);
            String username = jwtService.parseToken(token).get("username", String.class);
            PlatformUserDetails details = new PlatformUserDetails(userId, username);
            UsernamePasswordAuthenticationToken auth =
                    new UsernamePasswordAuthenticationToken(details, null, details.getAuthorities());
            accessor.setUser(auth);
            SecurityContextHolder.getContext().setAuthentication(auth);
            connectionRegistry.registerSession(userId, accessor.getSessionId());
        } else if (accessor.getUser() instanceof UsernamePasswordAuthenticationToken auth) {
            SecurityContextHolder.getContext().setAuthentication(auth);
        } else if (StompCommand.DISCONNECT.equals(accessor.getCommand())) {
            if (accessor.getUser() instanceof UsernamePasswordAuthenticationToken auth
                    && auth.getPrincipal() instanceof PlatformUserDetails details) {
                connectionRegistry.unregisterSession(details.getUserId(), accessor.getSessionId());
            }
        }
        return message;
    }

    private static String resolveToken(StompHeaderAccessor accessor) {
        String auth = accessor.getFirstNativeHeader("Authorization");
        if (auth != null && auth.startsWith("Bearer ")) {
            return auth.substring(7);
        }
        return accessor.getFirstNativeHeader("token");
    }
}
