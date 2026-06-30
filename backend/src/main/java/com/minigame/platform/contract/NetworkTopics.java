package com.minigame.platform.contract;

import java.util.List;

/**
 * Topic patterns clients subscribe to after joining a room.
 */public final class NetworkTopics {

    public static final String WS_ENDPOINT = "/ws";
    public static final String ERRORS_QUEUE = "/user/queue/errors";

    private NetworkTopics() {
    }

    public static String roomState(Long roomId) {
        return "/topic/room." + roomId + ".state";
    }

    public static String roomChat(Long roomId) {
        return "/topic/room." + roomId + ".chat";
    }

    public static String roomEvents(Long roomId) {
        return "/topic/room." + roomId + ".events";
    }

    public static String roomGameplay(Long roomId) {
        return "/topic/room." + roomId + ".gameplay";
    }

    public static List<String> roomSubscriptions(Long roomId) {
        return List.of(roomState(roomId), roomChat(roomId), roomEvents(roomId), roomGameplay(roomId));
    }

    public static List<String> personalSubscriptions() {
        return List.of(ERRORS_QUEUE);
    }
}
