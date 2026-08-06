# PyMEBot

Agente IA en WhatsApp para micro-PyMEs en Latinoamérica: inventario, pedidos, cobros (Pix/SPEI/CoDi) y facturación electrónica sandbox (SAT/SEFAZ).

## Arranque local (commerce)

```bash
npm install
cp packages/db/.env.example packages/db/.env
# packages/db/.env → DATABASE_URL="file:./dev.db"

cp apps/web/.env.example apps/web/.env
# apps/web/.env → DATABASE_URL="file:$(pwd)/packages/db/prisma/dev.db"
# NEXT_PUBLIC_MEETING_API_URL=http://localhost:5088

npm run db:generate
npm run db:push
npm run db:seed
npm run build
npm run start
# o: npm run dev
```

Abre:

- Landing: http://localhost:3000
- Portal merchant: http://localhost:3000/portal
- Simulador WhatsApp: http://localhost:3000/sim
- Meeting Copilot: http://localhost:3000/meeting
- Meeting API health: http://localhost:5088/health

Tenant seed: `tenant_demo_mx` (Abarrotes Sol)

## Meeting Copilot Enterprise

Núcleo productivo (Next.js UI + .NET 9 API + Postgres). Sin botón Demo en la UI; el modo scripted solo existe si `ALLOW_DEMO_MODE=true` en entornos no-Production (tests/fixtures).

### Despliegue en cualquier servidor (Docker Compose)

```bash
cp .env.example .env
# Ajusta NEXT_PUBLIC_MEETING_API_URL / CORS_ORIGINS a la URL pública del API

docker compose -f infra/docker/docker-compose.yml up -d --build
# UI  → http://localhost:3000/meeting
# API → http://localhost:5088/health
```

Data plane opcional (Kafka/Redis/ES):

```bash
docker compose -f infra/docker/docker-compose.yml --profile data-plane up -d
```

Variables clave: ver [`.env.example`](.env.example) (`MEETING_DATABASE_URL`, `CORS_ORIGINS`, `REQUIRE_AUTH`/`OIDC_*`, `ZOOM_*`, `DEEPGRAM_*`, `OPENAI_*`).

### Desarrollo local (sin Docker)

```bash
export PATH="$HOME/.dotnet:$PATH"
export ASPNETCORE_ENVIRONMENT=Development
export ASPNETCORE_URLS=http://0.0.0.0:5088
# Sin MEETING_DATABASE_URL → store in-memory (solo Development)
dotnet run --project services/meeting-api/src/Meeting.Api --no-launch-profile

npm run dev
# open http://localhost:3000/meeting
```

Gotcha: `dotnet run` / `npm run meeting-api` sin `--no-launch-profile` usa el puerto **5145** de `launchSettings.json`. La UI espera **5088**.

Docs: [`docs/meeting-enterprise/ARCHITECTURE.md`](docs/meeting-enterprise/ARCHITECTURE.md)

## Monorepo

| Path | Package |
|------|---------|
| `apps/web` | Next.js landing + portal + simulador + Meeting Copilot UI |
| `apps/meeting-desktop` | Electron shell for Meeting Copilot |
| `services/meeting-api` | .NET 9 Clean Architecture API + SignalR + Kafka |
| `packages/core` | Dominio puro (stock, pedidos, intent) |
| `packages/agents` | Orquestador conversacional |
| `packages/meeting` | Helpers TS (legado; la UI usa el API .NET) |
| `packages/adapters` | Mocks SPEI/CoDi/Pix + CFDI/NFC-e |
| `packages/db` | Prisma + SQLite |
| `infra/docker` | Compose web + API + Postgres (+ profile data-plane) |
| `infra/k8s` | Manifiestos Kubernetes |

## Tests y auditoría

```bash
npm test
npm run test:meeting-api
npm run audit:supervisor
```

## Documentación

| Documento | Descripción |
|-----------|-------------|
| [Engineering Playbook](docs/PYMEBOT-ENGINEERING-PLAYBOOK.md) | Guía del ingeniero a cargo |
| [Sprint Plan](docs/SPRINT-PLAN.md) | 12 sprints |
| [Team & Parallel Agents](docs/TEAM-AND-PARALLEL-AGENTS.md) | Equipo + agentes |
| [AI Prompts Library](docs/AI-PROMPTS-LIBRARY.md) | Prompts por fase |
| [Architecture](docs/ARCHITECTURE.md) | Arquitectura |
| [Audit Baseline](docs/AUDIT-BASELINE.md) | Gaps pre-build |
| [Audit Report](docs/AUDIT-REPORT.md) | Supervisor post-build |

## Nota

Integraciones reales Meta/PAC/SEFAZ/PSP requieren credenciales. El commerce MVP usa adapters mock con las mismas interfaces. Meeting Copilot usa Zoom/Deepgram/OpenAI solo cuando hay keys; en Production el join Zoom sin credenciales falla cerrado.
