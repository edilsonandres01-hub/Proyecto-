# Skill: PRD → Issues (Kanban / vertical slices)

Convierte el destino (PRD) en un **tablero de issues independientes** con bloqueos, no en un plan fase 1→N rígido.

## Prompt

```
Break this PRD into independently grabbable issues using vertical slices (tracer bullets).
Write each issue as a local markdown file under docs/dev-workflow/issues/.

PRD: {{PRD_PATH_OR_PASTE}}

For each issue include:
- Title
- Type: AFK | HITL
- Goal (user-visible or testable outcome)
- Acceptance criteria
- Modules/files likely touched
- Blocked by: [issue ids]
- Blocks: [issue ids]
- Test plan (TDD / commands: npm test, typecheck, audit)
- Out of scope for THIS issue

Vertical slice rules:
- Prefer thin end-to-end slices (data + domain + minimal API/UI) over horizontal layers
  (all schema first, then all API, then all UI)
- First shippable slice should leave something reviewable/QAable
- Keep each issue inside the smart zone (small enough for one fresh agent session)
- Label pure research/UX choices as HITL; label well-specified coding as AFK
- Make parallelization obvious via Blocked by / Blocks (DAG)

Also output a short BOARD.md summarizing columns and dependency graph.
```

## Checklist de review humano (barato, obligatorio)
- ¿El primer issue es vertical o horizontal disfrazado?
- ¿Hay issues AFK demasiado grandes?
- ¿Pagos/fiscal/tenant tienen gates HITL?
- ¿Se puede paralelizar algo sin pelear archivos?

## Tipo
HITL corto → luego AFK en implementación.
