# AGENTS.md

## Cursor Cloud specific instructions

This monorepo ships two independent products.

- **PyMEBot commerce** — Next.js app in `apps/web` (landing `/`, portal `/portal`, WhatsApp simulator `/sim`) backed by Prisma + SQLite and the `packages/*` TS libs.
- **Meeting Copilot Enterprise** — `services/meeting-api` (.NET 9 Clean Architecture API + SignalR) surfaced by the Next.js UI at `apps/web` `/meeting`. Optional Electron wrapper in `apps/meeting-desktop`.

### Toolchain
- Node 20+ and FFmpeg are preinstalled. The .NET 9 SDK is installed at `$HOME/.dotnet` (added to `PATH` via `~/.bashrc`). If `dotnet` is not found in a fresh shell, run `export PATH="$HOME/.dotnet:$PATH"`.
- The update script runs `npm install` and the Prisma `db:generate/push/seed` steps, so dependencies and the seeded SQLite DB (tenants `tenant_demo_mx`, `tenant_demo_br`) are ready on startup.

### Env files (not committed; recreate if missing)
- `packages/db/.env` → `DATABASE_URL="file:./dev.db"`
- `apps/web/.env` → `DATABASE_URL="file:<repo-abs-path>/packages/db/prisma/dev.db"` and `NEXT_PUBLIC_MEETING_API_URL=http://localhost:5088`
- Root [`.env.example`](.env.example) documents compose / production vars.
- The commerce `/api/chat` route returns "Tenant not found. Run db:seed." if the DB is not seeded.

### Running services (dev)
- Web: `npm run dev` → http://localhost:3000 (`/`, `/portal`, `/sim`, `/meeting`).
- Meeting API on **port 5088** (UI default). Gotcha: `dotnet run` / `npm run meeting-api` picks `launchSettings.json` (**5145**). Force 5088 with `--no-launch-profile` or `ASPNETCORE_URLS=http://0.0.0.0:5088`.
- Development without `MEETING_DATABASE_URL` uses in-memory store. **Production requires Postgres** (`MEETING_DATABASE_URL`) and fails closed if missing.
- Demo scripted meetings are **disabled** unless `ALLOW_DEMO_MODE=true` in a non-Production environment. The `/meeting` UI has no Demo button — use Nueva reunión + WebRTC mic / Zoom bot.
- Zoom join without credentials succeeds only in Development (simulated); Production returns an error. Meet/Teams adapters are not available (fail closed).
- Auth: set `REQUIRE_AUTH=true` + `OIDC_AUTHORITY` (+ optional `OIDC_AUDIENCE`) for real JWT Bearer. CORS origins from `CORS_ORIGINS` (comma-separated).
- Deploy: `docker compose -f infra/docker/docker-compose.yml up -d --build` (web + meeting-api + postgres). Optional `--profile data-plane` for Kafka/Redis/ES.
- Legacy Next routes under `/api/meeting/*` return **410 Gone**; the UI talks only to the .NET API.

### Lint / test / build (see `package.json` scripts)
- Lint: `npm run lint`.
- Tests: `npm test` and `dotnet test services/meeting-api/Meeting.sln`.
- Build: `npm run build`; `dotnet build services/meeting-api/Meeting.sln`.
