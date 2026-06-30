# WebSocket Events (STOMP)

Endpoint: `http://localhost:8080/ws` (SockJS enabled)

## Connect

Send JWT in the STOMP `CONNECT` frame:

```
Authorization: Bearer <accessToken>
```

On connect, the server registers the session in `ConnectionRegistry`. On disconnect, the player is marked `DISCONNECTED` and a 60s reconnect grace window starts (configurable via `minigame.room.reconnect-grace-seconds`).

## Client → Server

| Destination | Payload | Purpose |
|-------------|---------|---------|
| `/app/room.{roomId}.chat` | `{ "message": "hello" }` | Send lobby chat (rate limited) |
| `/app/room.{roomId}.ready` | `{ "ready": true }` | Toggle ready state |
| `/app/room.{roomId}.map-loaded` | (empty) | Client finished loading map scene |
| `/app/room.{roomId}.heartbeat` | `{ x, y, z }` | Position sync during seeking |
| `/app/room.{roomId}.tag` | `{ targetUserId, x, y, z }` | Seeker tags hider |
| `/app/room.{roomId}.push` | `{ targetUserId, impulseX, impulseY, impulseZ }` | Push player |

## Server → Client (subscribe)

| Topic | Payload | Purpose |
|-------|---------|---------|
| `/topic/room.{roomId}.state` | `RoomResponse` | Full room snapshot after any change |
| `/topic/room.{roomId}.chat` | `ChatMessageDto` | Chat message broadcast |
| `/topic/room.{roomId}.events` | `RoomEvent` | Lightweight event notifications |
| `/topic/room.{roomId}.gameplay` | `RoomEvent` | Positions and push impulses |
| `/user/queue/errors` | `{ "code", "message" }` | Per-user errors |

## Room events (`/topic/room.{roomId}.events`)

Each event has shape `{ "event": "<Name>", "payload": <value> }`:

| Event | Payload | When |
|-------|---------|------|
| `PlayerJoined` | userId | Player joins room |
| `PlayerLeft` | userId | Player leaves |
| `PlayerReady` | userId | Player marks ready |
| `PlayerUnready` | userId | Player unmarks ready |
| `HostChanged` | userId | Host transferred |
| `GameChanged` | gameTypeId | Host selects game |
| `MapChanged` | mapTypeId | Host selects map |
| `MatchPreparing` | roomId | Start requested, validating |
| `SeekerSelected` | userId | Seeker role assigned |
| `MapLoaded` | userId | Player acked map load |
| `MatchStateChanged` | `{ state, reason }` | Phase transition |
| `HideCountdownStarted` | (via MatchStateChanged) | Hide phase begins |
| `SeekingStarted` | (via MatchStateChanged) | Seeking phase begins |
| `PlayerPosition` | `{ userId, x, y, z }` | On `/topic/.../gameplay` |
| `PlayerTagged` | `{ targetUserId, seekerUserId }` | Hider eliminated |
| `PlayerPushed` | `{ targetUserId, pusherUserId, impulse* }` | On `/topic/.../gameplay` |
| `MatchFinished` | `{ winnerUserId }` | All hiders tagged |
| `PlayerDisconnected` | userId | WebSocket disconnect |
| `PlayerReconnected` | userId | REST `/reconnect` within grace |
| `RoomDeleted` | roomId | Room emptied / destroyed |

## Reconnect flow

1. WebSocket drops → server marks player `DISCONNECTED`, sets `disconnected_at`
2. Client reconnects STOMP with JWT, then calls `POST /api/rooms/{roomId}/reconnect`
3. If within grace window → player restored to `CONNECTED`, state broadcast
4. If grace expires → scheduler removes player; host may transfer
