# Networking Contract (v1.0.0)

Phase 4 formalizes the Unity ↔ backend protocol as a **versioned contract** with machine-readable discovery endpoints and a standard WebSocket envelope.

## Discovery

| Endpoint | Purpose |
|----------|---------|
| `GET /api/contracts` | Manifest: version, OpenAPI path, WebSocket schema path, subscribe topics |
| `GET /api/contracts/websocket` | Full WebSocket/STOMP contract JSON |
| `GET /api/contracts/rooms/{roomId}/subscriptions` | Resolved topic list for a room |
| `GET /v3/api-docs` | OpenAPI 3 REST specification (SpringDoc) |
| `GET /swagger-ui.html` | Interactive REST explorer (dev) |

## Contract version

All parties use **`1.0.0`** (`NetworkContractVersion.CURRENT`). Clients should reject envelopes with an unknown `contractVersion`.

## WebSocket envelope

Every **server → client** STOMP message is wrapped:

```json
{
  "contractVersion": "1.0.0",
  "event": "PlayerJoined",
  "timestamp": "2026-06-29T12:00:00Z",
  "payload": 42
}
```

| Topic | Typical `event` values |
|-------|------------------------|
| `/topic/room.{id}.state` | `RoomStateSync` |
| `/topic/room.{id}.chat` | `ChatMessage` |
| `/topic/room.{id}.events` | `PlayerJoined`, `MatchStateChanged`, `PlayerTagged`, … |
| `/topic/room.{id}.gameplay` | `PlayerPosition`, `PlayerPushed` |
| `/user/queue/errors` | `Error` |

**Client → server** messages remain raw JSON on `/app/room.{id}.*` destinations (documented in [websocket-events.md](websocket-events.md)).

## Client integration checklist

1. `GET /api/contracts` — read version and topic templates
2. REST login → store JWT
3. STOMP connect to `/ws` with `Authorization: Bearer <token>`
4. Join room via REST → `GET /api/contracts/rooms/{id}/subscriptions` → subscribe to all topics
5. Parse every inbound message as `ContractEnvelope<T>` using `event` to select payload type
6. On version mismatch, log and disconnect gracefully

## Unity stubs

C# contract types live in `client/unity/Scripts/Networking/Contracts/`:

- `NetworkContractVersion.cs`
- `ContractEnvelope.cs`
- `NetworkTopics.cs`
- `ApiEndpoints.cs`

## Source of truth

| Artifact | Location |
|----------|----------|
| WebSocket JSON schema | `backend/src/main/resources/contracts/v1/websocket-contract.json` |
| REST OpenAPI | Generated at runtime (`/v3/api-docs`) |
| Human REST reference | [rest-api.md](rest-api.md) |
| Human WS reference | [websocket-events.md](websocket-events.md) |
