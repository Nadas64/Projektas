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

- TODO

## Fix

- TODO
