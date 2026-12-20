# Slow responses

**Severity:** warning
**Alert:** p95 response time of an endpoint is above 2 s for +5 min.

## Impact

The app works, but pages load slowly.

## Check

- Grafana → Explore → Tempo: open a slow trace for that endpoint and see which span takes the time
- Is the Finnhub also firing?

Common causes:

- Finnhub is slow (portfolio waits for a quote of every holding)
- Slow database query
- Containers are low on CPU or memory

## Fix

- Finnhub: see [Finnhub failing](finnhub-failing.md), otherwise wait
- Query: find it in the trace, add an index or load less data
- Resources: check `docker stats`, then `docker compose restart backend`
