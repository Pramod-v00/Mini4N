package com.minigame.platform.websocket;

import org.springframework.stereotype.Component;

import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Tracks active WebSocket sessions per user for duplicate-connection detection.
 */
@Component
public class ConnectionRegistry {

    private final Map<Long, Set<String>> sessionsByUser = new ConcurrentHashMap<>();

    public void registerSession(Long userId, String sessionId) {
        sessionsByUser.computeIfAbsent(userId, id -> ConcurrentHashMap.newKeySet()).add(sessionId);
    }

    public void unregisterSession(Long userId, String sessionId) {
        Set<String> sessions = sessionsByUser.get(userId);
        if (sessions != null) {
            sessions.remove(sessionId);
            if (sessions.isEmpty()) {
                sessionsByUser.remove(userId);
            }
        }
    }

    public boolean hasActiveSession(Long userId) {
        Set<String> sessions = sessionsByUser.get(userId);
        return sessions != null && !sessions.isEmpty();
    }

    public int sessionCount(Long userId) {
        Set<String> sessions = sessionsByUser.get(userId);
        return sessions == null ? 0 : sessions.size();
    }
}
