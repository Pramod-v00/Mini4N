# Tech Stack (pinned versions)

All versions are fixed for reproducibility. Update only with explicit migration notes.

| Component | Version | Notes |
|-----------|---------|-------|
| **Unity** | 2022.3.55f1 LTS | Client; record in ProjectSettings/ProjectVersion.txt |
| **Java** | 21.0.11 LTS | Backend runtime |
| **Spring Boot** | 3.3.6 | Backend framework |
| **Maven** | 3.9.16 | Build tool |
| **MySQL** | 8.4.x | Production persistence |
| **H2** | 2.3.x (via Spring Boot) | Dev/test profile only |
| **Flyway** | 10.x (via Spring Boot) | DB migrations |
| **JJWT** | 0.12.6 | JWT access/refresh tokens |
| **Bucket4j** | 8.10.1 | Rate limiting |

## Security

- **Auth:** JWT (stateless access token + persisted refresh token)
- **Access token lifetime:** 15 minutes
- **Refresh token lifetime:** 7 days
- **WebSocket:** STOMP over SockJS with JWT in CONNECT frame

## Realtime

- **Choice:** STOMP over SockJS (not raw WebSocket)
- **Rationale:** Spring has first-class STOMP support; destination namespacing (`/topic/room.{id}.state`); SockJS fallback for restrictive proxies; Unity can use a STOMP client library

## VCS & commits

- **Strategy:** Trunk-based development on `main`
- **Commits:** [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, etc.)
