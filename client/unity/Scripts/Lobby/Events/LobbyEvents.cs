using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.Lobby.Events
{
    public class RoomStateUpdatedEvent
    {
        public RoomResponse RoomState { get; }

        public RoomStateUpdatedEvent(RoomResponse roomState)
        {
            RoomState = roomState;
        }
    }

    public class PlayerJoinedEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public PlayerJoinedEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class PlayerLeftEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public PlayerLeftEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class PlayerReadyEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public PlayerReadyEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class PlayerUnreadyEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public PlayerUnreadyEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class HostChangedEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public HostChangedEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class GameChangedEvent
    {
        public long RoomId { get; }
        public string GameTypeId { get; }

        public GameChangedEvent(long roomId, string gameTypeId)
        {
            RoomId = roomId;
            GameTypeId = gameTypeId;
        }
    }

    public class MapChangedEvent
    {
        public long RoomId { get; }
        public string MapTypeId { get; }

        public MapChangedEvent(long roomId, string mapTypeId)
        {
            RoomId = roomId;
            MapTypeId = mapTypeId;
        }
    }

    public class MatchPreparingEvent
    {
        public long RoomId { get; }

        public MatchPreparingEvent(long roomId)
        {
            RoomId = roomId;
        }
    }

    public class SeekerSelectedEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public SeekerSelectedEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class MapLoadedEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public MapLoadedEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class MatchStateChangedEvent
    {
        public long RoomId { get; }
        public MatchState State { get; }
        public string Reason { get; }

        public MatchStateChangedEvent(long roomId, MatchState state, string reason)
        {
            RoomId = roomId;
            State = state;
            Reason = reason;
        }
    }

    public class PlayerDisconnectedEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public PlayerDisconnectedEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class PlayerReconnectedEvent
    {
        public long RoomId { get; }
        public long UserId { get; }

        public PlayerReconnectedEvent(long roomId, long userId)
        {
            RoomId = roomId;
            UserId = userId;
        }
    }

    public class RoomDeletedEvent
    {
        public long RoomId { get; }

        public RoomDeletedEvent(long roomId)
        {
            RoomId = roomId;
        }
    }

    public class LobbyErrorEvent
    {
        public string Code { get; }
        public string Message { get; }

        public LobbyErrorEvent(string code, string message)
        {
            Code = code;
            Message = message;
        }
    }
}
