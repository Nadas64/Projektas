# Paper Trading

## Team "Quartet" members

- Dominykas Jakubynas (Leader, 2nd group)
- Tadas Bytautas (2nd group)
- Makariy Sinyavskiy (1st group)
- Gabrielius Bakas (4th group)

## THEME:

Paper trading is an online system where users receive virtual money and can buy and sell shares of real companies based on actual market data. The system tracks the value of the user's portfolio and their profit or loss, and allows them to compete with other users.

## 10 FEATURES:

1.  ~~Registration~~
2.  ~~Stock search~~
3.  ~~Buying and selling~~
4.  ~~User portfolio statistics~~
5.  ~~Watchlist~~
6.  ~~Leaderboard~~
7.  ~~Company news~~
8.  ~~Price alerts~~
9.  Compare stocks
10. ~~Trading history~~

## Running:

1. Create a local .env ([get yours here](https://finnhub.io/login))
   _Example: `FINNHUB_API_KEY=your_api_key_here`_
2. `docker compose up --build`

## Testing:

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

1. Enable testing script `chmod +x ./scripts/test.sh`
2. Run tests `./scripts/test.sh` (to show report `./scripts/test.sh report`)

## Continuous integration (CI):

Every pull request targeting `main` runs the GitHub Actions workflow in
`.github/workflows/ci.yml`:

| Check                            | What it gates                                               |
| -------------------------------- | ----------------------------------------------------------- |
| **Backend tests**                | Runs all xUnit tests (coverage is uploaded as an artifact). |
| **Backend format**               | Fails if hand-written C# does not match `.editorconfig`     |
| **Frontend typecheck and build** | Installs dependencies and runs production Vite build.       |

## Runbooks

| Alert           | Severity | Runbook                                                |
| --------------- | -------- | ------------------------------------------------------ |
| Backend down    | critical | [backend-down.md](docs/runbooks/backend-down.md)       |
| Backend errors  | critical | [backend-errors.md](docs/runbooks/backend-errors.md)   |
| Finnhub failing | warning  | [finnhub-failing.md](docs/runbooks/finnhub-failing.md) |
| Error logs      | warning  | [error-logs.md](docs/runbooks/error-logs.md)           |
| Slow responses  | warning  | [slow-responses.md](docs/runbooks/slow-responses.md)   |

## Cloud hosting

<https://frontend-z3gq.onrender.com> (backend instance will spin down with inactivity, which can delay first requests by 50 seconds or more)
