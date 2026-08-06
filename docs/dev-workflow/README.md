# Flujo de desarrollo con IA (Cursor / PyMEBot + Meeting Copilot)

Playbook operativo para este equipo.  
**No reemplaza** [`AI-PROMPTS-LIBRARY.md`](../AI-PROMPTS-LIBRARY.md) (prompts del *bot* conversacional) ni [`meeting-enterprise/`](../meeting-enterprise/) (arquitectura Meeting).

Esto es para **cómo tú y Cursor construyen el producto**.

---

## Dónde quedó en Cursor

| Pieza | Path |
|-------|------|
| Regla siempre activa (corta) | [`.cursor/rules/ai-dev-fundamentals.mdc`](../../.cursor/rules/ai-dev-fundamentals.mdc) |
| Skills (prompts) | [`.cursor/skills/*.md`](../../.cursor/skills/) |
| Guía + master prompt | este README · [`MASTER-PROMPT.md`](./MASTER-PROMPT.md) |
| Claude / otras IAs | [`CLAUDE.md`](../../CLAUDE.md) |
| QA humano | [`QA-CHECKLIST.md`](./QA-CHECKLIST.md) |
| Issues / PRDs | [`issues/`](./issues/) |

Otras rules del repo: `architecture.mdc`, `clean-code.mdc`, `testing.mdc`, `security.mdc`.

---

## Tesis en 6 reglas

1. **Smart zone ≈ ≤100k** — tareas chicas; *clear* + asset > compactar.
2. **Alineación HITL** — Grill Me hasta design concept compartido.
3. **Código en mente** — no specs→código ciego; deep modules.
4. **Destino + viaje** — PRD → Kanban de vertical slices.
5. **Night shift AFK** — issues AFK con TDD + feedback loops; QA humano = gusto.
6. **Review limpio** — push de estándares al reviewer; pull de skills al implementer.

---

## Cómo usarlo en cada desarrollo

1. **Chat nuevo** en Cursor.
2. Pega el contenido de [`MASTER-PROMPT.md`](./MASTER-PROMPT.md) + tu brief.
3. Deja que haga solo **Grill Me** (responde pregunta a pregunta).
4. Luego: `Usa .cursor/skills/write-prd.md` → `prd-to-issues.md`.
5. Por cada issue AFK: **otro chat** + `implement-afk.md`.
6. Review: **otro chat** + `review-smart.md`.
7. Tú cierras con [`QA-CHECKLIST.md`](./QA-CHECKLIST.md).

### Flujo visual

```text
Idea / brief
   │
   ▼
[1] Grill Me          ← chat NUEVO  (.cursor/skills/grill-me.md)
   │
   ▼
[2] Write PRD         ← write-prd.md
   │
   ▼
[3] PRD → Issues      ← prd-to-issues.md
   │
   ▼
[4] Implement AFK     ← 1 issue / chat limpio  (implement-afk.md)
   │
   ▼
[5] Review Smart      ← OTRO chat  (review-smart.md)
   │
   ▼
[6] QA humano         ← QA-CHECKLIST.md
   │
   └─ hallazgos → nuevos issues → vuelve a [4]
```

Opcional: `deepen-modules.md` cuando el repo “pelea”.

---

## Integración

### Cursor (este repo)
- Project Rules se cargan solos (`.cursor/rules/*.mdc`).
- Skills: `@.cursor/skills/grill-me.md` o “usa la skill…”.

### User Rules globales (opcional)
Settings → Rules → copia solo el cuerpo de `ai-dev-fundamentals.mdc` (sin frontmatter). Manténlo corto.

### Cloud / Background Agents
- Planning (1–3): interactivo contigo.
- Implement AFK (4): Background Agent con un solo issue.
- Review (5): otro Agent con `review-smart.md` + diff.

### Claude Code / ChatGPT / otras IAs
Misma secuencia. Always-on = `CLAUDE.md` + fundamentals; skills se pegan por fase.  
No metas Grill + implementación + review en un solo hilo de 200k+.

---

## Qué NO hacer

- Compactar en loop hasta el dumb zone.
- Specs→código ignorando el código.
- Planes fase 1–N no paralelizables cuando un Kanban DAG alcanza.
- Pedir al mismo contexto cansado que revise su propio diff.
- Dejar PRDs viejos en el repo (doc rot).
- Automatizar QA/gusto de punta a punta.

---

## Relación con docs del producto

| Doc | Uso |
|-----|-----|
| `AI-PROMPTS-LIBRARY.md` | Prompts del **runtime** del bot WhatsApp |
| Este folder + `.cursor/skills` | Cómo **desarrollamos** con agentes |
| `meeting-enterprise/` | Arquitectura Meeting híbrida |
| `TEAM-AND-PARALLEL-AGENTS.md` | Roles humanos + RACI |
