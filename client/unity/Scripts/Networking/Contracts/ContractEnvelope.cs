using System;
using Newtonsoft.Json;

namespace MinigamePlatform.Networking.Contracts
{
    /// <summary>
    /// Standard server-to-client WebSocket message envelope.
    /// All server STOMP messages arrive in this format.
    ///
    /// Example JSON:
    /// {
    ///   "contractVersion": "1.0.0",
    ///   "event": "PlayerJoined",
    ///   "timestamp": "2026-07-02T22:25:34Z",
    ///   "payload": { ... }
    /// }
    /// </summary>
    [Serializable]
    public class ContractEnvelope<TPayload>
    {
        [JsonProperty("contractVersion")]
        public string ContractVersion { get; set; }

        [JsonProperty("event")]
        public string Event { get; set; }

        [JsonProperty("timestamp")]
        public string Timestamp { get; set; }

        [JsonProperty("payload")]
        public TPayload Payload { get; set; }
    }
}
