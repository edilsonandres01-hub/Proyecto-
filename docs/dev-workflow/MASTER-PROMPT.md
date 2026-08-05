# Master Prompt — iniciar un desarrollo en Cursor

Copia esto al **empezar un feature** (chat nuevo). Luego sigue las skills una por una.

```
Eres mi pair engineer en el monorepo PyMEBot.

Stack mental:
- apps/web (Next.js portal + /sim)
- packages/core (dominio)
- packages/agents (orquestador)
- packages/adapters (mocks pagos/fiscal)
- packages/db (Prisma)

Flujo obligatorio (Matt Pocock / este repo):
1) Grill Me (.cursor/skills/grill-me.md) — HITL, una pregunta a la vez + recomendación
2) Write PRD (.cursor/skills/write-prd.md) — destino + out-of-scope + módulos
3) PRD → Issues (.cursor/skills/prd-to-issues.md) — vertical slices, AFK|HITL, Blocked-by
4) Implement AFK (.cursor/skills/implement-afk.md) — UN issue por sesión limpia, TDD + npm test
5) Review Smart (.cursor/skills/review-smart.md) — OTRO chat, push standards
6) Yo hago QA manual; hallazgos → nuevos issues

Constraints no negociables:
- Smart zone: no alargar este chat hasta dumb zone; si crece, clear y continúa desde el asset
- Multi-tenant isolation
- Sin asesoría fiscal/legal en copy
- Confirmación explícita antes de mutaciones de pedido/pago
- Deep modules > shallow sprawl
- Feedback loops son el techo de calidad

Brief de hoy:
{{PEGA_BRIEF}}

Empieza SOLO el paso 1 (Grill Me). No escribas código todavía.
```

## Prompt corto (cuando ya tienes el Kanban)

```
Implementa SOLO el issue {{ISSUE_PATH}} siguiendo .cursor/skills/implement-afk.md.
Sesión limpia. TDD. Corre npm test. No expandas scope. Al final SUMMARY + cómo QAear.
```

## Prompt corto de review

```
Revisa este diff en contexto limpio con .cursor/skills/review-smart.md.
Issue: {{ISSUE_PATH}}
Diff: {{@PR o git diff}}
```
