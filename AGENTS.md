# AGENTS.md

## Cursor Cloud specific instructions

This monorepo ships two independent products; both run locally with no external services (everything degrades to in-memory / SQLite / mocks).

- **PyMEBot commerce** — Next.js app in `apps/web` (landing `/`, portal `/portal`, WhatsApp simulator `/sim`) backed by Prisma + SQLite and the `packages/*` TS libs.
- **Meeting Copilot Enterprise** — `services/meeting-api` (.NET 9 Clean Architecture API + SignalR) surfaced by the Next.js UI at `apps/web` `/meeting`. Optional Electron wrapper in `apps/meeting-desktop`.

### Toolchain
- Node 20+ and FFmpeg are preinstalled. The .NET 9 SDK is installed at `$HOME/.dotnet` (added to `PATH` via `~/.bashrc`). If `dotnet` is not found in a fresh shell, run `export PATH="$HOME/.dotnet:$PATH"`.
- The update script runs `npm install` and the Prisma `db:generate/push/seed` steps, so dependencies and the seeded SQLite DB (tenants `tenant_demo_mx`, `tenant_demo_br`) are ready on startup.

### Env files (not committed; recreate if missing)
- `packages/db/.env` → `DATABASE_URL="file:./dev.db"`
- `apps/web/.env` → `DATABASE_URL="file:<repo-abs-path>/packages/db/prisma/dev.db"` and `NEXT_PUBLIC_MEETING_API_URL=http://localhost:5088`
- The commerce `/api/chat` route returns "Tenant not found. Run db:seed." if the DB is not seeded.

### Running services (dev)
- Web (both products' UI): `npm run dev` → http://localhost:3000 (routes `/`, `/portal`, `/sim`, `/meeting`).
- Meeting API: run on **port 5088** to match the web UI default. Gotcha: `dotnet run` (and `npm run meeting-api`) picks the `launchSettings.json` profile which binds **5145**, not 5088. Force 5088 with either `dotnet run --project services/meeting-api/src/Meeting.Api --no-launch-profile` (uses `appsettings.json` `Urls`) or `ASPNETCORE_URLS=http://0.0.0.0:5088 dotnet run ...`. Root `/` redirects to Swagger; useful URLs: http://localhost:5088/swagger, http://localhost:5088/health. The Meeting Copilot UI is on the Next.js app: http://localhost:3000/meeting (not on :5088).
- The Meeting API runs fully in-memory by default (in-memory store/event bus, hash-based embeddings, simulated Zoom join). Postgres/Kafka/Redis/Elasticsearch (`infra/docker/docker-compose.yml`) and Zoom/Deepgram/OpenAI keys are all optional; the code falls back gracefully. Docker is not installed in this environment and is not needed for local dev.

### Lint / test / build (see `package.json` scripts)
- Lint: `npm run lint`.
- Tests: `npm test` (node:test across core/agents/meeting/web) and `dotnet test services/meeting-api/Meeting.sln` (xUnit).
- Build: `npm run build` (web + TS packages); `dotnet build services/meeting-api/Meeting.sln`.
