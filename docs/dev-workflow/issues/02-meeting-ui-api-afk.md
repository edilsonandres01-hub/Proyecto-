# 02 — Vertical slice UI + API

- **Type:** AFK
- **Status:** done
- **Blocked by:** [01]
- **Blocks:** []

## Goal
Ruta `/meeting` + APIs: sesión, ingest de segmentos, notas, ask. Demo mode sin mic. Live via Web Speech en el cliente.

## Acceptance criteria
- [ ] `POST /api/meeting/session`, `POST /api/meeting/segment`, `GET /api/meeting/session/:id`, `POST /api/meeting/ask`
- [ ] UI: transcript live, notas, panel de pregunta → respuestas
- [ ] Botón Demo carga transcript de ejemplo
- [ ] Link desde landing/nav
- [ ] Wire transpilePackages + root `npm test`

## Modules / files
- `apps/web/src/app/meeting/**`
- `apps/web/src/app/api/meeting/**`
- `apps/web/src/lib/meeting-store.ts`

## Test plan
- Unit package (01)
- Smoke: import meeting helpers from web test if cheap
- Manual: `/meeting` demo

## Out of scope
- OAuth Zoom/Meet, storage audio, multi-tenant DB
