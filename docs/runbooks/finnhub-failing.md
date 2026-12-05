# Finnhub failing

**Severity:** warning
**Alert:** more than 50 % of calls to Finnhub failed in the last 5 minutes.

## Impact

- Portfolio shows average buy price instead of current price
- Trades fail with 502
- News list is empty
- Price alerts are not checked

## Check

| Code               | Meaning                                  |
| ------------------ | ---------------------------------------- |
| 401 / 403          | API key is invalid or missing            |
| 429                | Rate limit hit (free plan: 60 calls/min) |
| 5xx or no response | Finnhub is down or unreachable           |

Common causes:

- TODO

## Fix

- TODO
