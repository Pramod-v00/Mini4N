# MiniGame Platform

Scalable multiplayer mini-game platform. **Hide & Seek** is the first game; the core is game-agnostic.

## Repository layout

```
miniii/
├── backend/          # Spring Boot server (authoritative)
├── client/unity/    # Unity client scripts & setup guide
└── docs/             # Architecture, API, DB schema
```

## Quick start (backend)

### Prerequisites

- Java 21 LTS
- Maven 3.9+
- MySQL 8.4+ (or use `dev` profile with H2)

### Run locally

```bash
cd backend
mvn spring-boot:run -Dspring-boot.run.profiles=dev
```

API base: `http://localhost:8080`  
WebSocket (STOMP): `http://localhost:8080/ws`

### Run with MySQL

```bash
export SPRING_PROFILES_ACTIVE=prod
export DB_URL=jdbc:mysql://localhost:3306/minigame
export DB_USERNAME=minigame
export DB_PASSWORD=yourpassword
export JWT_SECRET=your-256-bit-secret-key-here-min-32-chars
mvn spring-boot:run
```

## Unity client

See [client/unity/README.md](client/unity/README.md). Open Unity Hub, create/open project from `client/unity`, pin version per [docs/tech-stack.md](docs/tech-stack.md).

## Development phases

| Phase | Scope | Status |
|-------|-------|--------|
| 1 | Auth, rooms, lobby, chat, reconnect | Complete |
| 2 | Hide & Seek design, maps, seeker selection | Complete |
| 3 | Gameplay (tag, push, heartbeat) | Complete |
| 4 | Full networking contracts | Complete |
| 5 | Security, performance, production | Planned |

## Documentation

- [Tech stack](docs/tech-stack.md)
- [Architecture](docs/architecture.md)
- [Database schema](docs/db-schema.md)
- [Hide & Seek design](docs/hide-and-seek.md)
- [Rate limits](docs/rate-limits.md)
- [Networking contract](docs/api/networking-contract.md)
- [REST API](docs/api/rest-api.md)
- [WebSocket events](docs/api/websocket-events.md)
