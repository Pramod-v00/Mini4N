namespace MinigamePlatform.Networking.Contracts
{
    public static class ApiEndpoints
    {
        public const string ContractManifest = "/api/contracts";
        public const string WebSocketContract = "/api/contracts/websocket";

        public static string RoomSubscriptions(long roomId) =>
            $"/api/contracts/rooms/{roomId}/subscriptions";

        public const string AuthRegister = "/api/auth/register";
        public const string AuthLogin = "/api/auth/login";
        public const string AuthRefresh = "/api/auth/refresh";

        public const string UserMe = "/api/users/me";

        public const string Rooms = "/api/rooms";
        public const string RoomsJoin = "/api/rooms/join";
        public const string RoomsPublic = "/api/rooms/public";
        public const string Games = "/api/games";
        public const string Maps = "/api/maps";

        public static string Room(long roomId) => $"/api/rooms/{roomId}";
        public static string RoomReconnect(long roomId) => $"/api/rooms/{roomId}/reconnect";
        public static string RoomStart(long roomId) => $"/api/rooms/{roomId}/start";
        public static string RoomSeeker(long roomId) => $"/api/rooms/{roomId}/seeker";
        public static string RoomMapLoaded(long roomId) => $"/api/rooms/{roomId}/map-loaded";
        public static string GameplayHeartbeat(long roomId) => $"/api/rooms/{roomId}/gameplay/heartbeat";
        public static string GameplayTag(long roomId) => $"/api/rooms/{roomId}/gameplay/tag";
        public static string GameplayPush(long roomId) => $"/api/rooms/{roomId}/gameplay/push";

        public static string RoomHeartbeatStomp(long roomId) => $"/app/room.{roomId}.heartbeat";
        public static string RoomTagStomp(long roomId) => $"/app/room.{roomId}.tag";
        public static string RoomPushStomp(long roomId) => $"/app/room.{roomId}.push";
    }
}
