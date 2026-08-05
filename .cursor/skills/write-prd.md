# Skill: Write PRD (documento destino)

Úsala **después** de Grill Me (o con un brief ya alineado). El PRD es el **destino**, no el viaje.

## Prompt

```
Write a PRD that captures our shared design concept.

Inputs:
- Grill transcript / decisions: {{GRILL_SUMMARY_OR_CHAT}}
- Brief original: {{BRIEF}}

Requirements for the PRD:
1) Problem statement (user + business)
2) Solution summary (1–2 paragraphs)
3) User stories (Given/When/Then or bullet acceptance criteria)
4) Implementation decisions already made
5) Testing decisions (what feedback loops prove done)
6) Out of scope / negative decisions (critical)
7) Proposed modules to create/modify (deep modules + thin interfaces)
8) Definition of Done

Rules:
- Summarize alignment; do NOT invent new product scope
- Keep code in mind: name concrete packages/files when known
  (e.g. packages/core, packages/agents, apps/web API routes, prisma models)
- Prefer vertical-slice language in stories
- Mark assumptions explicitly

Output path suggestion: docs/dev-workflow/issues/prd-{{slug}}.md
```

## Revisión humana
Tras Grill Me, **no hace falta re-leer el PRD línea a línea** solo para validar resumen.
Sí revisa: out-of-scope, DoD, módulos tocados, y cualquier decisión fiscal/pagos/tenant.

## Tipo
Human-in-the-loop (aprobación corta).
