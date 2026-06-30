# Database Schema

Managed by Flyway (`backend/src/main/resources/db/migration/`). Hibernate validates against these tables at startup (`ddl-auto: validate`).

## Core tables

### `users`

| Column | Type | Notes |
|--------|------|-------|
| id | BIGINT PK | Auto-increment |
| username | VARCHAR(32) | Unique |
| email | VARCHAR(255) | Unique |
| password_hash | VARCHAR(255) | BCrypt |
| display_name | VARCHAR(64) | Shown in lobby |
| created_at | TIMESTAMP | |
| updated_at | TIMESTAMP | |

### `refresh_tokens`

| Column | Type | Notes |
|--------|------|-------|
| id | BIGINT PK | |
| user_id | BIGINT FK → users | CASCADE delete |
| token_hash | VARCHAR(64) | SHA-256 of raw token |
| expires_at | TIMESTAMP | |
| revoked | BOOLEAN | Rotation / logout |
| created_at | TIMESTAMP | |

### `games`

Data-driven game catalog (not hard-coded enums).

| Column | Type | Notes |
|--------|------|-------|
| game_type_id | VARCHAR(64) | Unique slug, e.g. `hide-and-seek` |
| name | VARCHAR(128) | Display name |
| min_players / max_players | INT | Lobby validation |
| status | VARCHAR(32) | `ACTIVE` / inactive |
| description | VARCHAR(512) | Optional |

### `maps`

Map metadata only — Unity loads scenes locally using `scene_name`.

| Column | Type | Notes |
|--------|------|-------|
| map_type_id | VARCHAR(64) | Unique slug, e.g. `hs-village-v1` |
| game_type_id | VARCHAR(64) FK → games | |
| scene_name | VARCHAR(128) | Unity scene lookup |
| asset_version | VARCHAR(32) | Client asset bundle version |
| spawn_point_count | INT | Used in Phase 2+ |

### `rooms`

| Column | Type | Notes |
|--------|------|-------|
| room_code | VARCHAR(8) | Unique join code |
| host_user_id | BIGINT FK → users | Transferred on leave |
| max_players | INT | Default 4 |
| visibility | VARCHAR(16) | `PRIVATE` / `PUBLIC` |
| selected_game_id | BIGINT FK → games | Nullable |
| selected_map_id | BIGINT FK → maps | Nullable |
| match_state | VARCHAR(32) | See [hide-and-seek.md](../hide-and-seek.md) |
| seeker_user_id | BIGINT FK → users | Current seeker (in-match) |
| seeker_selection_deadline | TIMESTAMP | Auto-pick seeker after timeout |
| hide_countdown_ends_at | TIMESTAMP | When seeking phase begins |
| match_started_at | TIMESTAMP | When seeking phase started |
| settings_json | TEXT | Game-specific JSON |

### `room_players`

| Column | Type | Notes |
|--------|------|-------|
| room_id + user_id | Unique pair | One room per user |
| ready | BOOLEAN | Lobby ready toggle |
| connection_state | VARCHAR(32) | `CONNECTED`, `DISCONNECTED`, `RECONNECTING` |
| disconnected_at | TIMESTAMP | Set on disconnect; grace window starts here |
| match_role | VARCHAR(16) | `SEEKER`, `HIDER` (null in lobby) |
| eliminated | BOOLEAN | Tagged hider during seeking |
| pos_x / pos_y / pos_z | DOUBLE | Server-authoritative position |
| last_heartbeat_at | TIMESTAMP | Stale detection during seeking |
| last_push_at | TIMESTAMP | Push cooldown tracking |
| map_loaded | BOOLEAN | Client ack during `LOADING_MAP` |
| joined_at | TIMESTAMP | |

### `chat_messages`

Lobby chat history. Messages are capped at 500 characters.

### `player_statistics` / `match_history`

Foundation tables for post-match stats (populated in later phases).

## Seed data (V1)

- Game: `hide-and-seek` — Hide & Seek
- Map: `hs-village-v1` — Village (`HideSeek_Village` scene)
- Map: `hs-warehouse-v1` — Warehouse (`HideSeek_Warehouse` scene)
