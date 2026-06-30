# Rate Limits

Concrete limits enforced via Bucket4j. Rejected requests return `429 Too Many Requests` with structured error body.

| Endpoint / Action | Limit | Window |
|-------------------|-------|--------|
| `POST /api/auth/register` | 5 | per IP / hour |
| `POST /api/auth/login` | 20 | per IP / hour |
| `POST /api/auth/refresh` | 60 | per user / hour |
| `POST /api/rooms` (create) | 10 | per user / hour |
| `POST /api/rooms/join` | 30 | per user / hour |
| Chat message (WS) | 10 | per user / 10 seconds |
| Ready toggle (WS) | 20 | per user / minute |
| Reconnect attempts | 10 | per user / 5 minutes |

Phase 3 adds gameplay rate limits below. Chat limit applies from Phase 1.

| Gameplay action (WS/REST) | Limit | Window |
|---------------------------|-------|--------|
| Tag | 5 | per user / second |
| Push | 10 | per user / minute |
