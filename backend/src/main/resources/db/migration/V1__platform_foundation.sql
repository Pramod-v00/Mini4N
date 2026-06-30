-- Platform users
CREATE TABLE users (
    id              BIGINT AUTO_INCREMENT PRIMARY KEY,
    username        VARCHAR(32)  NOT NULL,
    email           VARCHAR(255) NOT NULL,
    password_hash   VARCHAR(255) NOT NULL,
    display_name    VARCHAR(64)  NOT NULL,
    created_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_users_username UNIQUE (username),
    CONSTRAINT uq_users_email UNIQUE (email)
);

CREATE INDEX idx_users_username ON users (username);

-- Refresh tokens for JWT rotation
CREATE TABLE refresh_tokens (
    id          BIGINT AUTO_INCREMENT PRIMARY KEY,
    user_id     BIGINT       NOT NULL,
    token_hash  VARCHAR(64)  NOT NULL,
    expires_at  TIMESTAMP    NOT NULL,
    revoked     BOOLEAN      NOT NULL DEFAULT FALSE,
    created_at  TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_refresh_tokens_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT uq_refresh_tokens_hash UNIQUE (token_hash)
);

CREATE INDEX idx_refresh_tokens_user ON refresh_tokens (user_id);

-- Game metadata (data-driven, not enum)
CREATE TABLE games (
    id              BIGINT AUTO_INCREMENT PRIMARY KEY,
    game_type_id    VARCHAR(64)  NOT NULL,
    name            VARCHAR(128) NOT NULL,
    min_players     INT          NOT NULL DEFAULT 2,
    max_players     INT          NOT NULL DEFAULT 4,
    status          VARCHAR(32)  NOT NULL DEFAULT 'ACTIVE',
    description     VARCHAR(512),
    CONSTRAINT uq_games_type_id UNIQUE (game_type_id)
);

-- Map metadata (Unity resolves scene locally)
CREATE TABLE maps (
    id                  BIGINT AUTO_INCREMENT PRIMARY KEY,
    map_type_id         VARCHAR(64)  NOT NULL,
    name                VARCHAR(128) NOT NULL,
    version             VARCHAR(32)  NOT NULL DEFAULT '1.0.0',
    game_type_id        VARCHAR(64)  NOT NULL,
    max_players         INT          NOT NULL DEFAULT 4,
    spawn_point_count   INT          NOT NULL DEFAULT 0,
    status              VARCHAR(32)  NOT NULL DEFAULT 'ACTIVE',
    scene_name          VARCHAR(128) NOT NULL,
    asset_version       VARCHAR(32)  NOT NULL DEFAULT '1.0.0',
    description         VARCHAR(512),
    CONSTRAINT uq_maps_type_id UNIQUE (map_type_id),
    CONSTRAINT fk_maps_game FOREIGN KEY (game_type_id) REFERENCES games (game_type_id)
);

CREATE INDEX idx_maps_game_type ON maps (game_type_id);

-- Rooms (lobby container)
CREATE TABLE rooms (
    id              BIGINT AUTO_INCREMENT PRIMARY KEY,
    room_code       VARCHAR(8)   NOT NULL,
    host_user_id    BIGINT       NOT NULL,
    max_players     INT          NOT NULL DEFAULT 4,
    visibility      VARCHAR(16)  NOT NULL DEFAULT 'PRIVATE',
    selected_game_id BIGINT,
    selected_map_id  BIGINT,
    match_state     VARCHAR(32)  NOT NULL DEFAULT 'WAITING',
    settings_json   TEXT,
    created_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_rooms_code UNIQUE (room_code),
    CONSTRAINT fk_rooms_host FOREIGN KEY (host_user_id) REFERENCES users (id),
    CONSTRAINT fk_rooms_game FOREIGN KEY (selected_game_id) REFERENCES games (id),
    CONSTRAINT fk_rooms_map FOREIGN KEY (selected_map_id) REFERENCES maps (id)
);

CREATE INDEX idx_rooms_visibility ON rooms (visibility);
CREATE INDEX idx_rooms_code ON rooms (room_code);

-- Room membership
CREATE TABLE room_players (
    id              BIGINT AUTO_INCREMENT PRIMARY KEY,
    room_id         BIGINT       NOT NULL,
    user_id         BIGINT       NOT NULL,
    ready           BOOLEAN      NOT NULL DEFAULT FALSE,
    connection_state VARCHAR(32) NOT NULL DEFAULT 'CONNECTED',
    disconnected_at TIMESTAMP,
    joined_at       TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_room_players_room FOREIGN KEY (room_id) REFERENCES rooms (id) ON DELETE CASCADE,
    CONSTRAINT fk_room_players_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT uq_room_players_room_user UNIQUE (room_id, user_id)
);

CREATE INDEX idx_room_players_user ON room_players (user_id);

-- Chat history (lobby phase)
CREATE TABLE chat_messages (
    id          BIGINT AUTO_INCREMENT PRIMARY KEY,
    room_id     BIGINT       NOT NULL,
    user_id     BIGINT       NOT NULL,
    message     VARCHAR(500) NOT NULL,
    sent_at     TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_chat_room FOREIGN KEY (room_id) REFERENCES rooms (id) ON DELETE CASCADE,
    CONSTRAINT fk_chat_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE
);

CREATE INDEX idx_chat_room_sent ON chat_messages (room_id, sent_at);

-- Statistics foundation (populated after matches in later phases)
CREATE TABLE player_statistics (
    id              BIGINT AUTO_INCREMENT PRIMARY KEY,
    user_id         BIGINT       NOT NULL,
    game_type_id    VARCHAR(64)  NOT NULL,
    matches_played  INT          NOT NULL DEFAULT 0,
    matches_won     INT          NOT NULL DEFAULT 0,
    total_play_time_seconds BIGINT NOT NULL DEFAULT 0,
    extra_stats_json TEXT,
    updated_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_stats_user FOREIGN KEY (user_id) REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT uq_stats_user_game UNIQUE (user_id, game_type_id)
);

-- Match history foundation
CREATE TABLE match_history (
    id              BIGINT AUTO_INCREMENT PRIMARY KEY,
    room_id         BIGINT,
    game_type_id    VARCHAR(64)  NOT NULL,
    map_type_id     VARCHAR(64),
    started_at      TIMESTAMP,
    ended_at        TIMESTAMP,
    result_json     TEXT,
    created_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_match_history_game ON match_history (game_type_id);

-- Seed default game and map
INSERT INTO games (game_type_id, name, min_players, max_players, status, description)
VALUES ('hide-and-seek', 'Hide & Seek', 2, 4, 'ACTIVE', 'Classic hide and seek multiplayer');

INSERT INTO maps (map_type_id, name, version, game_type_id, max_players, spawn_point_count, status, scene_name, asset_version, description)
VALUES ('hs-village-v1', 'Village', '1.0.0', 'hide-and-seek', 4, 8, 'ACTIVE', 'HideSeek_Village', '1.0.0', 'Village map with forest, warehouse, and farm zones');
