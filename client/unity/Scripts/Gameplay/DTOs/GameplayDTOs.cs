using System;
using Newtonsoft.Json;

namespace MinigamePlatform.Gameplay.DTOs
{
    // ── Outbound payloads (Client → Server via STOMP) ─────────────────────────

    /// <summary>Payload for /app/room.{id}.heartbeat</summary>
    [Serializable]
    public class HeartbeatPayload
    {
        [JsonProperty("x")] public double X { get; set; }
        [JsonProperty("y")] public double Y { get; set; }
        [JsonProperty("z")] public double Z { get; set; }
    }

    /// <summary>Payload for /app/room.{id}.tag</summary>
    [Serializable]
    public class TagPayload
    {
        [JsonProperty("targetUserId")] public long TargetUserId { get; set; }
        // Seeker's current position to allow server-side anti-cheat validation
        [JsonProperty("x")] public double X { get; set; }
        [JsonProperty("y")] public double Y { get; set; }
        [JsonProperty("z")] public double Z { get; set; }
    }

    /// <summary>Payload for /app/room.{id}.push</summary>
    [Serializable]
    public class PushPayload
    {
        [JsonProperty("targetUserId")] public long TargetUserId { get; set; }
        [JsonProperty("impulseX")] public double ImpulseX { get; set; }
        [JsonProperty("impulseY")] public double ImpulseY { get; set; }
        [JsonProperty("impulseZ")] public double ImpulseZ { get; set; }
    }

    /// <summary>Payload for /app/room.{id}.chat</summary>
    [Serializable]
    public class ChatPayload
    {
        [JsonProperty("message")] public string Message { get; set; }
    }

    /// <summary>Payload for /app/room.{id}.ready</summary>
    [Serializable]
    public class ReadyPayload
    {
        [JsonProperty("ready")] public bool Ready { get; set; }
    }

    // ── Inbound payloads (Server → Client, inside ContractEnvelope) ───────────

    /// <summary>Inbound: PlayerPosition event on /topic/room.{id}.gameplay</summary>
    [Serializable]
    public class PlayerPositionPayload
    {
        [JsonProperty("userId")] public long UserId { get; set; }
        [JsonProperty("x")] public double X { get; set; }
        [JsonProperty("y")] public double Y { get; set; }
        [JsonProperty("z")] public double Z { get; set; }
    }

    /// <summary>Inbound: PlayerTagged event on /topic/room.{id}.events</summary>
    [Serializable]
    public class PlayerTaggedPayload
    {
        [JsonProperty("targetUserId")] public long TargetUserId { get; set; }
        [JsonProperty("seekerUserId")] public long SeekerUserId { get; set; }
    }

    /// <summary>Inbound: PlayerPushed event on /topic/room.{id}.gameplay</summary>
    [Serializable]
    public class PlayerPushedPayload
    {
        [JsonProperty("targetUserId")] public long TargetUserId { get; set; }
        [JsonProperty("pusherUserId")] public long PusherUserId { get; set; }
        [JsonProperty("impulseX")] public double ImpulseX { get; set; }
        [JsonProperty("impulseY")] public double ImpulseY { get; set; }
        [JsonProperty("impulseZ")] public double ImpulseZ { get; set; }
    }

    /// <summary>Inbound: MatchFinished event on /topic/room.{id}.events</summary>
    [Serializable]
    public class MatchFinishedPayload
    {
        [JsonProperty("winnerUserId")] public long WinnerUserId { get; set; }
    }
}
