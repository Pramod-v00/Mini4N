namespace MinigamePlatform.Networking.Contracts
{
    public static class NetworkTopics
    {
        public const string WebSocketEndpoint = "/ws";
        public const string ErrorsQueue = "/user/queue/errors";

        public static string RoomState(long roomId) => $"/topic/room.{roomId}.state";
        public static string RoomChat(long roomId) => $"/topic/room.{roomId}.chat";
        public static string RoomEvents(long roomId) => $"/topic/room.{roomId}.events";
        public static string RoomGameplay(long roomId) => $"/topic/room.{roomId}.gameplay";

        public static string AppChat(long roomId) => $"/app/room.{roomId}.chat";
        public static string AppReady(long roomId) => $"/app/room.{roomId}.ready";
        public static string AppMapLoaded(long roomId) => $"/app/room.{roomId}.map-loaded";
        public static string AppHeartbeat(long roomId) => $"/app/room.{roomId}.heartbeat";
        public static string AppTag(long roomId) => $"/app/room.{roomId}.tag";
        public static string AppPush(long roomId) => $"/app/room.{roomId}.push";
    }
}
