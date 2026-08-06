# Skill: Improve / deepen codebase architecture

Úsala cuando el agente “no rinde” en una zona del repo o el grafo de archivos es frágil.

## Prompt

```
Scan the codebase (or the area I specify) for shallow modules and propose deepenings.

Focus area: {{PATH_OR_DOMAIN}}

Using John Ousterhout's deep vs shallow modules:
- Find clusters that should become one deep module with a small interface
- Propose test boundaries around those modules
- Prefer making flows testable from the outside (esp. agents + adapters + core)
- Do NOT rewrite everything; propose the smallest high-leverage deepenings

Output:
1) Top candidates (ranked)
2) For each: current coupling, proposed interface, test boundary, migration steps as vertical issues
3) Risks (file conflicts, behavior changes)

If I approve, create HITL/AFK issues under docs/dev-workflow/issues/ for the first candidate only.
```

## Relación con PyMEBot
Candidatos típicos: intent routing en `packages/agents`, stock/orders en `packages/core`, adapters de pago/fiscal, capa Prisma en `packages/db`.
