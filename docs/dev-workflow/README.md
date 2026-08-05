# Flujo de desarrollo con IA (Matt Pocock → Cursor / PyMEBot)

Playbook operativo extraído del workshop de Matt Pocock y adaptado a este monorepo.

**No reemplaza** [`AI-PROMPTS-LIBRARY.md`](../AI-PROMPTS-LIBRARY.md) (prompts del *bot* conversacional).  
Esto es para **cómo tú y Cursor construyen el producto**.

---

## Tesis en 6 reglas

1. **Smart zone ≈ ≤100k** — tareas chicas; preferir *clear* + asset a compactar historia infinita.
2. **Alineación HITL** — Grill Me hasta design concept compartido; no AFK en planning.
3. **Código en mente** — no “specs→código” ciego; deep modules + contratos.
4. **Destino + viaje** — PRD (destino) → Kanban de vertical slices (viaje).
5. **Night shift AFK** — implementar issues AFK con TDD + feedback loops; QA humano = gusto.
6. **Review en contexto limpio** — push de estándares al reviewer; pull de skills al implementer.

---

## Flujo (día a día)

```text
Idea / brief
   │
   ▼
[1] Grill Me          ← chat NUEVO  (.cursor/skills/grill-me.md)
   │
   ▼
[2] Write PRD         ← mismo hilo corto o chat nuevo  (write-prd.md)
   │
   ▼
[3] PRD → Issues      ← Kanban vertical  (prd-to-issues.md)
   │
   ▼
[4] Implement AFK     ← 1 issue / chat limpio  (implement-afk.md)
   │
   ▼
[5] Review Smart      ← OTRO chat  (review-smart.md)
   │
   ▼
[6] QA humano         ← portal /sim / tests manuales
   │
   └─ hallazgos → nuevos issues → vuelve a [4]
```

Opcional cuando el repo “pelea”: `deepen-modules.md`.

---

## Cómo integrarlo en Cursor

### A) Ya integrado en este repo

| Pieza | Path | Rol |
|-------|------|-----|
| Rule siempre activa (corta) | `.cursor/rules/ai-dev-fundamentals.mdc` | Principios (push mínimo) |
| Skills on-demand (pull) | `.cursor/skills/*.md` | Prompts por fase |
| Issues / PRDs locales | `docs/dev-workflow/issues/` | Assets del viaje |
| Prompt maestro | `docs/dev-workflow/MASTER-PROMPT.md` | Copiar al empezar un feature |

Cursor carga Project Rules automáticamente. Las skills se invocan así:

```text
Usa la skill .cursor/skills/grill-me.md con este brief: …
```

o pega el bloque `Prompt` de cada skill en un **Agent / Chat nuevo**.

### B) User Rules (cuenta Cursor — opcional)

Settings → Rules → User Rules. Copia solo el contenido de  
`.cursor/rules/ai-dev-fundamentals.mdc` (sin frontmatter) si quieres los mismos principios en **todos** tus repos.  
Manténlo corto (smart zone del *system*).

### C) Cloud Agents / Background Agents

- Planning (1–3): Agent interactivo contigo.
- Implement AFK (4): Background Agent con un solo issue + `implement-afk.md`.
- Review (5): otro Agent con `review-smart.md` + diff.
- Paralelo: solo issues sin `Blocked by` compartido / sin pelear los mismos archivos.

### D) Otras IAs (Claude Code, ChatGPT, etc.)

Misma secuencia de skills. Diferencias:

| Herramienta | Always-on | Skills |
|-------------|-----------|--------|
| **Cursor** | `.cursor/rules/*.mdc` | `.cursor/skills/*.md` + @file |
| **Claude Code** | `CLAUDE.md` mínimo | Skills en `.claude/skills/` o pegar prompts |
| **ChatGPT / genérico** | Custom Instructions cortas | Pegar skill + adjuntar archivos |

No metas Grill Me + implementación + review en un solo hilo de 200k+.

---

## Plantillas rápidas

- Prompt único de arranque de feature: [`MASTER-PROMPT.md`](./MASTER-PROMPT.md)
- Plantilla de issue: [`issues/_TEMPLATE.md`](./issues/_TEMPLATE.md)
- Checklist QA: [`QA-CHECKLIST.md`](./QA-CHECKLIST.md)

---

## Qué NO hacer (del workshop)

- Compactar en loop hasta el dumb zone y “seguir”.
- Specs→código ignorando el código.
- Planes fase 1–N no paralelizables cuando un Kanban DAG alcanza.
- Pedir al mismo contexto cansado que revise su propio diff.
- Dejar PRDs viejos en el repo (doc rot).
- Automatizar QA/gusto de punta a punta y esperar producto con taste.

---

## Relación con docs PyMEBot

| Doc | Uso |
|-----|-----|
| `AI-PROMPTS-LIBRARY.md` | Prompts del **runtime** del bot |
| Este folder + `.cursor/skills` | Cómo **desarrollamos** con agentes |
| `TEAM-AND-PARALLEL-AGENTS.md` | Roles humanos + RACI |
| `ARCHITECTURE.md` | Forma del sistema (deep modules objetivo) |
