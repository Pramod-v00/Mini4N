-- Phase 3: gameplay position, heartbeat, and elimination state

ALTER TABLE rooms ADD COLUMN match_started_at TIMESTAMP NULL;

ALTER TABLE room_players ADD COLUMN pos_x DOUBLE NOT NULL DEFAULT 0;
ALTER TABLE room_players ADD COLUMN pos_y DOUBLE NOT NULL DEFAULT 0;
ALTER TABLE room_players ADD COLUMN pos_z DOUBLE NOT NULL DEFAULT 0;
ALTER TABLE room_players ADD COLUMN last_heartbeat_at TIMESTAMP NULL;
ALTER TABLE room_players ADD COLUMN last_push_at TIMESTAMP NULL;
ALTER TABLE room_players ADD COLUMN eliminated BOOLEAN NOT NULL DEFAULT FALSE;
