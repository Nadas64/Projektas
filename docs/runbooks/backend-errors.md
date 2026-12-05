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

- TODO

## Fix

- TODO
