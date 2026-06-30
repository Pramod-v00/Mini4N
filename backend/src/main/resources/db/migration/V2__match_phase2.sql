-- Phase 2: match session fields on room and player roles

ALTER TABLE rooms ADD COLUMN seeker_user_id BIGINT NULL;
ALTER TABLE rooms ADD COLUMN seeker_selection_deadline TIMESTAMP NULL;
ALTER TABLE rooms ADD COLUMN hide_countdown_ends_at TIMESTAMP NULL;
ALTER TABLE rooms ADD CONSTRAINT fk_rooms_seeker FOREIGN KEY (seeker_user_id) REFERENCES users (id);

ALTER TABLE room_players ADD COLUMN match_role VARCHAR(16) NULL;
ALTER TABLE room_players ADD COLUMN map_loaded BOOLEAN NOT NULL DEFAULT FALSE;

-- Additional Hide & Seek map
INSERT INTO maps (map_type_id, name, version, game_type_id, max_players, spawn_point_count, status, scene_name, asset_version, description)
VALUES ('hs-warehouse-v1', 'Warehouse', '1.0.0', 'hide-and-seek', 4, 6, 'ACTIVE', 'HideSeek_Warehouse', '1.0.0', 'Indoor warehouse with crates and catwalks');
