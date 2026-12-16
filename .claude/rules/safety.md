# Safety

Applies to every file and every task. These are product-defining, not style preferences.

## Read-only
- Never place, modify or cancel buy/sell orders. No code path may call a broker's trading endpoint.
- No broker integration in the MVP: data enters only through file import (`IBrokerImportParser`) and market-data providers.
- Do not add HTTP verbs, methods or names like `PlaceOrder`, `Buy`, `Sell`, `SubmitOrder` to any API, service or client.

## Credentials
- Never store broker passwords, session cookies or tokens — in code, DB, logs, config or sample files.
- API keys (Finnhub, later FMP and others) live in `dotnet user-secrets` only. Read them through `IOptions<T>`; never log them.
- Config files with real values must not be committable: the root `.gitignore` covers `.env*`, `appsettings.*.local.json`, `secrets.json`. Committed `appsettings.json` holds empty placeholders only (`"ApiKey": ""`).
- Add a placeholder to `appsettings.json` / `.env.example` when you introduce a new key, and document how to set it.

## Personal data
- Real broker exports never enter the repo. Sample files are anonymized (no names, account numbers, real balances).
- Do not log file contents, account identifiers or portfolio values at Information level or above.

## UI text
- No investment recommendations. Never write "buy", "sell", "hold", "undervalued", "opportunity" as advice.
- Show data, labeled estimates, and the user's own rules ("הכלל שלך: מקסימום 10% במניה"). A violation is a fact about the user's rule, not an instruction.
- Delayed prices carry their age ("מעודכן ל-14:32, עיכוב עד 15 דקות"). Stub/demo data is labeled as demo.

## Enforcement status
Hooks are written, tested and wired in `.claude/settings.json`, but **not in use yet**: `.claude/settings.local.json` has `"disableAllHooks": true`. Remove that line to turn them on.
- Keys written into files → `.claude/hooks/block-secret-in-content.js` (blocks).
- `git commit` / `git push` (incl. release tags) → `.claude/hooks/require-commit-approval.js` (asks the user).
- Reading `.env` files → `.claude/hooks/block-secret-file-access.js`.

Still to do, once `backend/` exists: an xUnit architecture test that fails if any type, method or route is named like `PlaceOrder`, `SubmitOrder`, `CancelOrder`, `Buy` or `Sell` (acceptance criterion AC10).
