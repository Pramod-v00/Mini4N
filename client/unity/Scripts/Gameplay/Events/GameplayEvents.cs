using MinigamePlatform.Gameplay.DTOs;
using MinigamePlatform.Lobby.DTOs;

namespace MinigamePlatform.Gameplay.Events
{
    /// <summary>Published when the server broadcasts a player's position update.</summary>
    public class PlayerPositionEvent
    {
        public long RoomId { get; }
        public PlayerPositionPayload Position { get; }

        public PlayerPositionEvent(long roomId, PlayerPositionPayload position)
        {
            RoomId = roomId;
            Position = position;
        }
    }

    /// <summary>Published when the seeker successfully tags a hider.</summary>
    public class PlayerTaggedEvent
    {
        public long RoomId { get; }
        public long TargetUserId { get; }
        public long SeekerUserId { get; }

        public PlayerTaggedEvent(long roomId, long targetUserId, long seekerUserId)
        {
            RoomId = roomId;
            TargetUserId = targetUserId;
            SeekerUserId = seekerUserId;
        }
    }

    /// <summary>Published when a player is pushed by another player.</summary>
    public class PlayerPushedEvent
    {
        public long RoomId { get; }
        public PlayerPushedPayload Push { get; }

        public PlayerPushedEvent(long roomId, PlayerPushedPayload push)
        {
            RoomId = roomId;
            Push = push;
        }
    }

    /// <summary>Published when the match transitions from WAITING to PREPARING (host clicks start).</summary>
    public class MatchStartingEvent
    {
        public long RoomId { get; }

        public MatchStartingEvent(long roomId)
        {
            RoomId = roomId;
        }
    }

    /// <summary>Published when the match ends with a winner.</summary>
    public class MatchFinishedEvent
    {
        public long RoomId { get; }
        public long WinnerUserId { get; }

        public MatchFinishedEvent(long roomId, long winnerUserId)
        {
            RoomId = roomId;
            WinnerUserId = winnerUserId;
        }
    }
}
