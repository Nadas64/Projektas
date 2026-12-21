# Backend down

**Severity:** critical
**Alert:** backend has not sent metrics for +2 min.

## Impact

The app is unavailable.

## Check

```
docker compose ps
docker compose logs backend --tail 100
```

Common causes:

- Container stopped or crashed
- Postgres not reachable on startup
- Database migration failed
- Backend is running, but metrics don't reach `otel-lgtm`

## Fix

- Stopped: `docker compose up -d`
- Crashed: fix the error from the logs, then `docker compose up -d --build backend`
- No metrics: `docker compose restart otel-lgtm backend`
