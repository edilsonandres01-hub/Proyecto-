# Recomendaciones extraídas del workshop (fuente → acción)

Fuente: Matt Pocock workshop — https://www.youtube.com/watch?v=-QFHIoCo-Ko  
Mapeo a este repo.

| # | Recomendación | Acción en PyMEBot / Cursor |
|---|---------------|----------------------------|
| 1 | Smart zone / dumb zone (~100k) | Rules cortas; 1 issue por sesión; clear > compact |
| 2 | System prompt mínimo | Solo `.cursor/rules/ai-dev-fundamentals.mdc` always-on |
| 3 | Skills on-demand (pull) | `.cursor/skills/*` |
| 4 | Grill Me antes de planear | `grill-me.md` HITL |
| 5 | Design concept > plan prematuro | No saltar a código en Grill |
| 6 | Anti specs→código | PRD nombra módulos; review mira código |
| 7 | PRD = destino | `write-prd.md` + out-of-scope |
| 8 | No obsesionarse releyendo PRD post-alineación | Review humano solo gates críticos |
| 9 | Kanban / DAG > fases 1..N | `prd-to-issues.md` |
| 10 | Vertical slices / tracer bullets | Criterio en skill + template issue |
| 11 | AFK vs HITL | Campo `Type` en issues |
| 12 | Ralph / night shift | `implement-afk.md` |
| 13 | TDD red-green-refactor | Obligatorio en implement-afk |
| 14 | Feedback loops = techo | `npm test`, audit supervisor |
| 15 | Self-review en contexto limpio | `review-smart.md` otro chat |
| 16 | Push standards al reviewer | Lista en review-smart |
| 17 | Deep modules (Ousterhout) | `deepen-modules.md` + rule |
| 18 | Interfaces humanas, impl delegable | Diseñar módulos en PRD |
| 19 | QA humano = taste | `QA-CHECKLIST.md` |
| 20 | Doc rot | Archivar PRDs/issues done |
| 21 | Own your stack | Skills en repo, no framework mágico opaco |
| 22 | Paralelo solo con bloqueos claros | BOARD + Blocked-by |
| 23 | Frontend: prototipos throwaway | Issues HITL de prototipo antes de pulir |
| 24 | 1M context ≠ smart zone infinito | Seguir partiendo trabajo |

## Frase operativa

> Día: Grill → PRD → Kanban. Noche: AFK + TDD. Mañana: Review limpio + QA con gusto.
