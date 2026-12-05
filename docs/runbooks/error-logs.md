# Error logs

**Severity:** warning
**Alert:** backend code logged errors in the last 5 minutes.

## Impact

Background work failed: price alerts were not checked or alert emails were not sent.

## Check

Grafana → Explore → Loki:

```
{service_name="Backend"} | severity_text="Error"
```

Common causes:

- TODO

## Fix

- TODO
