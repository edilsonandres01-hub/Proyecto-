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
- Test plan (TDD / commands: npm test, dotnet test, typecheck)
- Out of scope for THIS issue

Vertical slice rules:
- Prefer thin end-to-end slices over horizontal layers
- First shippable slice should leave something reviewable/QAable
- Keep each issue inside the smart zone (one fresh agent session)
- Label research/UX choices as HITL; well-specified coding as AFK
- Make parallelization obvious via Blocked by / Blocks (DAG)

Also update docs/dev-workflow/issues/BOARD.md with the dependency graph.
```

## Checklist de review humano
- ¿El primer issue es vertical o horizontal disfrazado?
- ¿Hay issues AFK demasiado grandes?
- ¿Pagos/fiscal/tenant/consentimiento tienen gates HITL?
- ¿Se puede paralelizar sin pelear archivos?

## Tipo
HITL corto → luego AFK en implementación.
