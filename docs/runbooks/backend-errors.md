# Backend errors

**Severity:** critical
**Alert:** an endpoint returned 5xx in the last 5 minutes.

## Impact

Endpoint errors (like trading or login fails).

## Check

- Grafana → Explore → Tempo: traces for that endpoint with status error
- Grafana → Explore → Loki: backend error logs around that time
- Is Postgres running?

```
docker compose ps
```

Common causes:

- Postgres is down
- Finnhub is failing (trades return 502)
- Bug in recent changes

## Fix

- Postgres: `docker compose up -d postgres`
- 502 on trades: see [Finnhub failing](finnhub-failing.md)
- Bug: fix or revert the change, then `docker compose up -d --build backend`
