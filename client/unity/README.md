# Unity Client (Phase 1 scaffold)

The Unity project is not checked into this repo yet. Use this guide to create it and wire it to the backend.

## Setup

1. Install **Unity 2022.3.55f1 LTS** (see [docs/tech-stack.md](../../docs/tech-stack.md)).
2. Create a new 3D project in Unity Hub, or open this folder as the project root once assets exist.
3. Add a STOMP client package (e.g. [stomp-websocket-csharp](https://github.com/nickgravelyn/stomp-websocket-csharp) or equivalent) for WebSocket lobby sync.

## Backend integration

| Concern | Protocol | Notes |
|---------|----------|-------|
| Register / login | REST `/api/auth/*` | Store access + refresh tokens |
| Create / join room | REST `/api/rooms` | Subscribe to room topics after join |
| Lobby chat / ready | STOMP `/app/room.{id}.*` | See [websocket-events.md](../../docs/api/websocket-events.md) |
| Game / map list | REST `/api/games`, `/api/maps` | Use `mapTypeId` → local scene via `scene_name` |
| Reconnect | STOMP reconnect + REST `/api/rooms/{id}/reconnect` | Within 60s grace window |

WebSocket URL: `http://localhost:8080/ws`  
JWT header on STOMP CONNECT: `Authorization: Bearer <accessToken>`

## Unity contract stubs (Phase 4)

C# types in `Scripts/Networking/Contracts/` mirror the server contract:

- `ContractEnvelope<T>` — parse all inbound WebSocket messages
- `NetworkTopics` — STOMP destinations
- `ApiEndpoints` — REST paths
- `NetworkContractVersion.Current` — must match server manifest

Fetch manifest at startup: `GET /api/contracts`

## Map loading

Never hardcode scene names in gameplay code. Build a lookup table from `GET /api/maps?gameTypeId=hide-and-seek` → load `sceneName` (e.g. `HideSeek_Village` for `hs-village-v1`).

## Phase 1 client scope

- Login / register UI
- Room create, join by code, lobby player list
- Ready toggle and chat
- Handle disconnect / reconnect prompts

Gameplay (movement, tag, push) is Phase 3+.
