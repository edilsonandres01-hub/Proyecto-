# Claude / agentes externos — PyMEBot + Meeting Copilot

System prompt mínimo. Detalle on-demand:

1. Lee `.cursor/rules/ai-dev-fundamentals.mdc`
2. Para features: sigue `docs/dev-workflow/MASTER-PROMPT.md`
3. Skills: `.cursor/skills/*.md`  
   (grill-me → write-prd → prd-to-issues → implement-afk → review-smart)

No implementes código hasta terminar Grill Me en cambios no triviales.  
1 issue AFK por sesión limpia. Review siempre en chat nuevo.  
QA humano: `docs/dev-workflow/QA-CHECKLIST.md`.

Stack: `apps/web`, `packages/*`, `services/meeting-api` (.NET 9). No reescribas commerce a .NET.
