using System;

namespace MinigamePlatform.Networking.Contracts
{
    /// <summary>
    /// Standard server-to-client WebSocket message envelope.
    /// </summary>
    [Serializable]
    public class ContractEnvelope<TPayload>
    {
        public string contractVersion;
        public string @event;
        public string timestamp;
        public TPayload payload;
    }
}
