# Skill: Grill Me (alineación / design concept)

Úsala al inicio de **cualquier feature o cambio no trivial**, antes de escribir un PRD o código.

## Cuándo
- Llegó un brief, ticket, mensaje de Slack, idea de producto o bug ambiguo.
- Hay riesgo de malentendidos (fiscal, pagos, multi-tenant, WhatsApp).

## Prompt (copiar tal cual)

```
Interview me relentlessly about every aspect of this plan until we reach a shared understanding.
Walk down each branch of the decision tree, resolving dependencies one by one.
For each question:
1) Ask ONE question at a time
2) Give your recommended answer with a short rationale
3) Wait for my decision before continuing

Goals:
- Build a shared design concept (not a premature implementation plan)
- Surface out-of-scope items and negative decisions (what we will NOT do)
- Keep the codebase shape in mind: which deep modules change, which stay untouched
- Prefer vertical slices over horizontal layering

Context pack:
- Brief / idea: {{BRIEF_OR_ATTACH_FILE}}
- Repo constraints: PyMEBot monorepo (apps/web, packages/core|agents|adapters|db)
- Non-negotiables: multi-tenant isolation, no tax/legal advice in product copy, confirm before mutating orders/payments

Start by exploring only what you need (prefer a sub-agent / isolated explore if available), then ask question 1.
```

## Cómo usarlo en Cursor
1. **Chat nuevo** (contexto limpio = smart zone).
2. Adjunta `client brief` / issue / nota.
3. Pega el prompt o escribe: `Usa .cursor/skills/grill-me.md con este brief: …`
4. Responde en voz o texto; no saltes a “haz el plan” hasta terminar.
5. Al final pide: “Lista decisiones, out-of-scope y módulos tocados” → eso alimenta el PRD.

## Tipo de tarea
**Human-in-the-loop** (no AFK). No lo metas en un Ralph loop.
