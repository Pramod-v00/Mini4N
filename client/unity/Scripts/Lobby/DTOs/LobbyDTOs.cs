using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace MinigamePlatform.Lobby.DTOs
{
    [JsonConverter(typeof(StringEnumConverter))]
    public enum RoomVisibility
    {
        PRIVATE,
        PUBLIC
    }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum PlayerConnectionState
    {
        CONNECTED,
        DISCONNECTED,
        RECONNECTING
    }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum MatchRole
    {
        SEEKER,
        HIDER
    }

    [JsonConverter(typeof(StringEnumConverter))]
    public enum MatchState
    {
        WAITING,
        PREPARING,
        SELECTING_SEEKER,
        LOADING_MAP,
        HIDE_COUNTDOWN,
        SEEKING,
        FINISHED,
        CLOSING,
        DESTROYED
    }

    [Serializable]
    public class CreateRoomRequest
    {
        [JsonProperty("visibility")]
        public RoomVisibility Visibility { get; set; }

        [JsonProperty("maxPlayers")]
        public int MaxPlayers { get; set; }

        [JsonProperty("gameTypeId")]
        public string GameTypeId { get; set; }

        [JsonProperty("mapTypeId")]
        public string MapTypeId { get; set; }

        [JsonProperty("settingsJson")]
        public string SettingsJson { get; set; }
    }

    [Serializable]
    public class JoinRoomRequest
    {
        [JsonProperty("roomCode")]
        public string RoomCode { get; set; }
    }

    [Serializable]
    public class UpdateRoomSettingsRequest
    {
        [JsonProperty("maxPlayers")]
        public int? MaxPlayers { get; set; }

        [JsonProperty("settingsJson")]
        public string SettingsJson { get; set; }
    }

    [Serializable]
    public class TransferHostRequest
    {
        [JsonProperty("newHostUserId")]
        public long NewHostUserId { get; set; }
    }

    [Serializable]
    public class SelectGameRequest
    {
        [JsonProperty("gameTypeId")]
        public string GameTypeId { get; set; }
    }

    [Serializable]
    public class SelectMapRequest
    {
        [JsonProperty("mapTypeId")]
        public string MapTypeId { get; set; }
    }

    [Serializable]
    public class SelectSeekerRequest
    {
        [JsonProperty("userId")]
        public long? UserId { get; set; }
    }

    [Serializable]
    public class RoomPlayerResponse
    {
        [JsonProperty("userId")]
        public long UserId { get; set; }

        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("displayName")]
        public string DisplayName { get; set; }

        [JsonProperty("ready")]
        public bool Ready { get; set; }

        [JsonProperty("connectionState")]
        public PlayerConnectionState ConnectionState { get; set; }

        [JsonProperty("host")]
        public bool Host { get; set; }

        [JsonProperty("matchRole")]
        public MatchRole? MatchRole { get; set; }

        [JsonProperty("mapLoaded")]
        public bool MapLoaded { get; set; }

        [JsonProperty("eliminated")]
        public bool Eliminated { get; set; }

        [JsonProperty("posX")]
        public double PosX { get; set; }

        [JsonProperty("posY")]
        public double PosY { get; set; }

        [JsonProperty("posZ")]
        public double PosZ { get; set; }
    }

    [Serializable]
    public class RoomResponse
    {
        [JsonProperty("id")]
        public long Id { get; set; }

        [JsonProperty("roomCode")]
        public string RoomCode { get; set; }

        [JsonProperty("hostUserId")]
        public long HostUserId { get; set; }

        [JsonProperty("hostDisplayName")]
        public string HostDisplayName { get; set; }

        [JsonProperty("maxPlayers")]
        public int MaxPlayers { get; set; }

        [JsonProperty("visibility")]
        public RoomVisibility Visibility { get; set; }

        [JsonProperty("selectedGameTypeId")]
        public string SelectedGameTypeId { get; set; }

        [JsonProperty("selectedGameName")]
        public string SelectedGameName { get; set; }

        [JsonProperty("selectedMapTypeId")]
        public string SelectedMapTypeId { get; set; }

        [JsonProperty("selectedMapName")]
        public string SelectedMapName { get; set; }

        [JsonProperty("matchState")]
        public MatchState MatchState { get; set; }

        [JsonProperty("seekerUserId")]
        public long? SeekerUserId { get; set; }

        [JsonProperty("seekerSelectionDeadline")]
        public DateTimeOffset? SeekerSelectionDeadline { get; set; }

        [JsonProperty("hideCountdownEndsAt")]
        public DateTimeOffset? HideCountdownEndsAt { get; set; }

        [JsonProperty("matchStartedAt")]
        public DateTimeOffset? MatchStartedAt { get; set; }

        [JsonProperty("settingsJson")]
        public string SettingsJson { get; set; }

        [JsonProperty("players")]
        public List<RoomPlayerResponse> Players { get; set; }
    }

    [Serializable]
    public class GameResponse
    {
        [JsonProperty("gameTypeId")]
        public string GameTypeId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("minPlayers")]
        public int MinPlayers { get; set; }

        [JsonProperty("maxPlayers")]
        public int MaxPlayers { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }
    }

    [Serializable]
    public class MapResponse
    {
        [JsonProperty("mapTypeId")]
        public string MapTypeId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("version")]
        public string Version { get; set; }

        [JsonProperty("gameTypeId")]
        public string GameTypeId { get; set; }

        [JsonProperty("maxPlayers")]
        public int MaxPlayers { get; set; }

        [JsonProperty("spawnPointCount")]
        public int SpawnPointCount { get; set; }

        [JsonProperty("sceneName")]
        public string SceneName { get; set; }

        [JsonProperty("assetVersion")]
        public string AssetVersion { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }
    }
}
