# REST API

Base URL: `http://localhost:8080` (dev)

All authenticated endpoints require:

```
Authorization: Bearer <accessToken>
```

Errors return `ApiErrorResponse`:

```json
{ "code": "ROOM_FULL", "message": "Room is full", "timestamp": "2026-06-29T12:00:00Z" }
```

## Auth — `/api/auth`

| Method | Path | Auth | Body | Response |
|--------|------|------|------|----------|
| POST | `/register` | No | `RegisterRequest` | `TokenResponse` |
| POST | `/login` | No | `LoginRequest` | `TokenResponse` |
| POST | `/refresh` | No | `{ "refreshToken": "..." }` | `TokenResponse` |

**RegisterRequest:** `username` (3–32), `email`, `password` (8–72), `displayName` (2–64)

**LoginRequest:** `username`, `password`

**TokenResponse:** `accessToken`, `refreshToken`, `accessTokenExpiresInSeconds`, `refreshTokenExpiresInSeconds`

## Users — `/api/users`

| Method | Path | Auth | Body | Response |
|--------|------|------|------|----------|
| GET | `/me` | Yes | — | `UserProfileResponse` |
| PATCH | `/me` | Yes | `{ "displayName": "..." }` | `UserProfileResponse` |

## Games — `/api/games`

| Method | Path | Auth | Response |
|--------|------|------|----------|
| GET | `/` | No | `GameResponse[]` |

## Maps — `/api/maps`

| Method | Path | Auth | Query | Response |
|--------|------|------|-------|----------|
| GET | `/` | No | `gameTypeId` (optional) | `MapResponse[]` |

## Rooms — `/api/rooms`

| Method | Path | Auth | Body | Response |
|--------|------|------|------|----------|
| POST | `/` | Yes | `CreateRoomRequest` | `RoomResponse` |
| POST | `/join` | Yes | `{ "roomCode": "ABC123" }` | `RoomResponse` |
| GET | `/public` | No | — | `RoomResponse[]` |
| GET | `/active` | Yes | — | `RoomResponse` or 404 |
| GET | `/{roomId}` | Yes | — | `RoomResponse` |
| POST | `/{roomId}/leave` | Yes | — | `RoomResponse` |
| POST | `/{roomId}/reconnect` | Yes | — | `RoomResponse` |
| PATCH | `/{roomId}/settings` | Host | `UpdateRoomSettingsRequest` | `RoomResponse` |
| PUT | `/{roomId}/game` | Host | `{ "gameTypeId": "..." }` | `RoomResponse` |
| PUT | `/{roomId}/map` | Host | `{ "mapTypeId": "..." }` | `RoomResponse` |
| POST | `/{roomId}/kick/{targetUserId}` | Host | — | `RoomResponse` |
| POST | `/{roomId}/transfer-host` | Host | `{ "targetUserId": 123 }` | `RoomResponse` |
| POST | `/{roomId}/start` | Host | — | `RoomResponse` |
| POST | `/{roomId}/seeker` | Host | `{ "userId": 123 }` (optional) | `RoomResponse` |
| POST | `/{roomId}/map-loaded` | Member | — | `RoomResponse` |
| POST | `/{roomId}/return-lobby` | Host | — | `RoomResponse` |

## Gameplay — `/api/rooms/{roomId}/gameplay`

Requires `matchState` = `SEEKING`.

| Method | Path | Auth | Body | Response |
|--------|------|------|------|----------|
| POST | `/heartbeat` | Member | `{ x, y, z }` | 204 |
| POST | `/tag` | Seeker | `{ targetUserId, x, y, z }` | 204 |
| POST | `/push` | Member | `{ targetUserId, impulseX, impulseY, impulseZ }` | 204 |

**CreateRoomRequest:** `visibility`, `maxPlayers`, `gameTypeId`, `mapTypeId`, `settingsJson` (all optional except none required)

**RoomResponse** includes: `id`, `roomCode`, `hostUserId`, `hostDisplayName`, `maxPlayers`, `visibility`, selected game/map IDs and names, `matchState`, `seekerUserId`, `seekerSelectionDeadline`, `hideCountdownEndsAt`, `matchStartedAt`, `settingsJson`, and `players[]` with ready/connection state, `matchRole`, `mapLoaded`, `eliminated`, and position (`posX`, `posY`, `posZ`).
