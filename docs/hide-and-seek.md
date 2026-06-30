# Hide & Seek — Phase 2 Design

## Overview

Hide & Seek is the first game plugin. Phase 2 adds the **pre-gameplay match pipeline**: seeker selection, map load synchronization, and hide countdown. Gameplay (tag, push, heartbeat) is Phase 3.

## Match states

| State | Description |
|-------|-------------|
| `WAITING` | Lobby — join, chat, ready |
| `PREPARING` | Host pressed start; server validates |
| `SELECTING_SEEKER` | Host picks seeker or auto-random after timeout |
| `LOADING_MAP` | Clients load Unity scene; each player acks |
| `HIDE_COUNTDOWN` | Hiders hide; seeker waits |
| `SEEKING` | Active round (Phase 3+) |
| `FINISHED` / `CLOSING` | Post-match (later phases) |

## Seeker selection

1. Host starts match when all non-host players are ready.
2. Room enters `SELECTING_SEEKER` with a deadline (`seeker-selection-seconds`, default 15s).
3. Host calls `POST /api/rooms/{id}/seeker` with optional `{ "userId": 123 }`.
   - With `userId`: that connected player becomes seeker.
   - Without body / null `userId`: random among connected players.
4. If deadline passes with no host pick, server auto-selects randomly.
5. Seeker gets role `SEEKER`; all others get `HIDER`.

## Map loading

1. After seeker assignment, state becomes `LOADING_MAP`.
2. Each client loads the scene from `selectedMapTypeId` → `scene_name` metadata.
3. Client sends map-loaded via REST `POST /map-loaded` or STOMP `/app/room.{id}.map-loaded`.
4. When **all connected** players have acked, server starts hide countdown.

## Hide countdown

- Duration: `minigame.match.hide-countdown-seconds` (default 30s; 1s in tests).
- Server sets `hideCountdownEndsAt` and broadcasts `HIDE_COUNTDOWN`.
- Scheduler transitions to `SEEKING` when time expires.

## Maps (seed data)

| map_type_id | Scene | Description |
|-------------|-------|-------------|
| `hs-village-v1` | `HideSeek_Village` | Outdoor village |
| `hs-warehouse-v1` | `HideSeek_Warehouse` | Indoor warehouse |

Unity resolves `scene_name` locally — the server never ships assets.

## Configuration

```yaml
minigame:
  match:
    hide-countdown-seconds: 30
    seeker-selection-seconds: 15
```

## Plugin boundary

`HideAndSeekGamePlugin` implements `GamePlugin.validateRoomForStart()` and inherits default `resolveSeeker()`. Platform `MatchService` owns state transitions; the plugin owns game rules only.

## Phase 3 — Gameplay

During `SEEKING`, clients send gameplay actions via STOMP or REST. The server validates distance, roles, and rate limits before broadcasting.

### Heartbeat

- Send position every ~5s: `{ "x", "y", "z" }`
- Server stores authoritative position on `room_players`
- Missing heartbeat for `heartbeat-timeout-seconds` (15s) → player marked disconnected
- Broadcast: `/topic/room.{id}.gameplay` → `PlayerPosition`

### Tag (seeker only)

- Payload: `{ "targetUserId", "x", "y", "z" }` (seeker position for range check)
- Max range: `tag-range-meters` (2.5m default)
- Target hider marked `eliminated`
- When all active hiders are tagged → `FINISHED`, seeker wins

### Push

- Payload: `{ "targetUserId", "impulseX", "impulseY", "impulseZ" }`
- Max range: `push-range-meters` (1.5m)
- Cooldown: `push-cooldown-seconds` (2s) per pusher
- Broadcast impulse on `/topic/room.{id}.gameplay` → `PlayerPushed`

### Configuration

```yaml
minigame:
  gameplay:
    heartbeat-timeout-seconds: 15
    tag-range-meters: 2.5
    push-range-meters: 1.5
    push-cooldown-seconds: 2
    tag-rate-per-second: 5
    push-rate-per-minute: 10
```

### REST endpoints

| Method | Path | Body |
|--------|------|------|
| POST | `/api/rooms/{id}/gameplay/heartbeat` | `{ x, y, z }` |
| POST | `/api/rooms/{id}/gameplay/tag` | `{ targetUserId, x, y, z }` |
| POST | `/api/rooms/{id}/gameplay/push` | `{ targetUserId, impulseX, impulseY, impulseZ }` |

### STOMP destinations

| Destination | Purpose |
|-------------|---------|
| `/app/room.{id}.heartbeat` | Position sync |
| `/app/room.{id}.tag` | Seeker tags hider |
| `/app/room.{id}.push` | Push impulse |
| `/topic/room.{id}.gameplay` | Positions and push events |
| `/topic/room.{id}.events` | `PlayerTagged`, `MatchFinished` |
