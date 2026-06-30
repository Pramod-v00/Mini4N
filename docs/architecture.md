# Architecture

## Principles

1. **Platform-first** — Room, Auth, User, Lobby, Chat, Match never depend on Hide & Seek types.
2. **Server authority** — Client requests; server validates, decides, broadcasts.
3. **Clean/hexagonal layering** — Controller → Service → Repository; DTOs at every boundary.

## Backend modules

```
com.minigame.platform
├── auth          Authentication (register, login, refresh)
├── user          User profiles
├── room          Room CRUD, codes, visibility
├── lobby         Ready state, host controls, start gate
├── chat          Chat messages + rate limiting
├── game          GamePlugin interface + HideAndSeek stub (Phase 2+)
├── map           Map metadata (no Unity assets on server)
├── match         Match state machine shell (Phase 2+)
├── websocket     STOMP config, session registry, broadcast
├── security      JWT filter, authorization
├── config        App properties, CORS, Flyway
└── common        DTOs, exceptions, utilities
```

## Game plugin boundary

```java
public interface GamePlugin {
    String getGameTypeId();
    void validateRoomSettings(RoomSettings settings);
    // Phase 2+: match lifecycle hooks
}
```

New games implement `GamePlugin` only — no edits to `room`, `lobby`, or `auth`.

## WebSocket (STOMP)

| Destination pattern | Direction | Purpose |
|---------------------|-----------|---------|
| `/app/room.{roomId}.chat` | Client → Server | Send chat |
| `/app/room.{roomId}.ready` | Client → Server | Toggle ready |
| `/topic/room.{roomId}.state` | Server → Clients | `ContractEnvelope` with `RoomStateSync` |
| `/topic/room.{roomId}.chat` | Server → Clients | `ContractEnvelope` with `ChatMessage` |
| `/topic/room.{roomId}.events` | Server → Clients | `ContractEnvelope` with event notifications |
| `/topic/room.{roomId}.gameplay` | Server → Clients | Positions and push impulses |
| `/user/queue/errors` | Server → Client | `ContractEnvelope` with `Error` |

JWT is sent in STOMP `CONNECT` headers: `Authorization: Bearer <token>`.

## Connection lifecycle

1. REST login → access + refresh tokens
2. STOMP connect with JWT → register session in `ConnectionRegistry`
3. Join room via REST → subscribe to room topics
4. Disconnect → mark player `DISCONNECTED`, start grace timer (60s)
5. Reconnect within grace → restore subscriptions, broadcast updated state
6. Grace expired → remove player from room; host transfer if needed

## Unity ↔ Backend contract

- REST for auth, room create/join, profile
- STOMP for realtime lobby (ready, chat, state sync)
- Map ID from server → Unity loads scene by metadata lookup table (never hardcoded in gameplay)
