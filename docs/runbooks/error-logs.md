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

- "Failed to send the email": wrong or missing `SMTP_*` values in `.env`
- "Price alert check failed": Postgres is down

## Fix

- Email: fix `SMTP_*` in `.env` (Gmail needs an app password), then `docker compose up -d backend`
- Postgres: `docker compose up -d postgres`, the check retries every 60 s
- Failed emails are not resent, the user has to create the price alert again
