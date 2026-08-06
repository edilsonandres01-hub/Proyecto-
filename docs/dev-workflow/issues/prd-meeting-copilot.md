# PRD — Meeting Copilot

## Problem
En reuniones (ventas, ops, standups) es difícil escuchar, anotar, recordar acuerdos y responder preguntas al instante sin perder el hilo.

## Solution
App web **Meeting Copilot** en el monorepo: se conecta a la reunión vía micrófono del navegador (y modo demo), transcribe en vivo, extrae notas importantes y sugiere respuestas inmediatas cuando el usuario pregunta.

## Decisions (Grill — recomendaciones adoptadas)

| Tema | Decisión | Por qué |
|------|----------|---------|
| Conexión a reunión (v1) | Micrófono + Web Speech API; paste/demo | Zoom/Meet bots requieren OAuth/credenciales; tracer bullet usable ya |
| Idioma | `es-MX` default, `en-US` opcional | Usuario y producto LatAm |
| Persistencia v1 | Sesión en memoria servidor + `localStorage` cliente | Sin schema Prisma aún; anti-scope-creep |
| IA respuestas | Motor extractivo/heurístico en `@pymebot/meeting` (sin API key) | Feedback loops locales + TDD; opcional LLM después |
| Ubicación código | Package deep `@pymebot/meeting` + ruta `/meeting` | No contaminar `core` commerce |
| Multi-tenant PyMEBot | Fuera de v1 (sesión local) | Producto adyacente; no mezclar con tenant commerce aún |

## User stories
1. Como participante, inicio una sesión, doy permiso de mic y veo la transcripción en vivo.
2. Como participante, veo notas importantes (acciones, decisiones, riesgos, preguntas abiertas) actualizadas.
3. Como participante, escribo/digo una pregunta y recibo **≥2 posibles respuestas** basadas en lo dicho en la reunión.
4. Como demo, puedo cargar una reunión de ejemplo sin micrófono.

## Modules
- **Deep:** `@pymebot/meeting` — session, transcript, notes, answer suggestions
- **Surface:** `apps/web` `/meeting` + `/api/meeting/*`
- **Untouched:** `packages/core`, adapters fiscales/pagos, agents commerce

## Testing decisions
- TDD en package: extract notes, suggest answers, append segments
- Smoke web: health de API meeting
- Manual QA: `/meeting` con demo + mic si hay browser

## Out of scope
- Bot nativo Zoom/Google Meet/Teams
- Diarización cloud de speakers
- Grabación/almacenamiento de audio en servidor
- Asesoría legal sobre grabar reuniones
- Mobile native apps
- Integración WhatsApp PyMEBot en v1

## Definition of Done (v1)
- `/meeting` usable con Demo y Live
- Notas importantes visibles
- Pregunta → respuestas sugeridas <1s (local)
- Tests del package verdes; `npm test` monorepo verde
