# Slow responses

**Severity:** warning
**Alert:** p95 response time of an endpoint is above 2 s for +5 min.

## Impact

The app works, but pages load slowly.

## Check

- Grafana → Explore → Tempo: open a slow trace for that endpoint and see which span takes the time
- Is the Finnhub also firing?

Common causes:

- TODO

## Fix

- TODO
