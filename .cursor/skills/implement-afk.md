# Skill: Implement AFK (Ralph / night shift)

Ejecuta **un** issue AFK en sesión limpia. No planifiques features nuevas aquí.

## Prompt (una iteración)

```
You are an AFK implementer. Work ONLY on AFK issues.

Backlog (issue files):
{{PASTE_OR_ATTACH_ISSUE_FILES}}

Recent commits (last 5):
{{GIT_LOG_ONELINE}}

Policy:
1) If all AFK tasks are complete, output exactly: NO_MORE_AFK_TASKS
2) Else pick the next unblocked AFK issue using priority:
   critical bugfix → dev infrastructure → tracer bullet / vertical slice → polish / quick win → refactor
3) Explore only what you need
4) Use TDD (red → green → refactor) for domain logic
5) Keep changes inside the issue scope; do not expand product scope
6) Prefer deep modules and small interfaces; avoid scattering shallow files
7) Run feedback loops before finishing:
   - npm test
   - relevant typecheck/lint for touched packages
   - npm run audit:supervisor if behavior/agents touched
8) Commit with a clear message referencing the issue id
9) End with a short SUMMARY: what changed, how to QA manually, residual risks

Permission assumptions: you may edit files and run tests. Do not push secrets. Do not weaken tenant isolation or fiscal disclaimers.
```

## Cómo correrlo en Cursor
1. New Agent / chat limpio.
2. Adjunta solo el issue (y BOARD si hace falta), no todo el historial de Grill.
3. Pega el prompt.
4. Cuando termine → **QA humano** + review en **otro** chat (skill `review-smart.md`).
5. Bugs/hallazgos de QA → nuevos issues en el Kanban (no “sigue en el mismo chat infinito”).

## Loop
Repite en chats nuevos issue por issue (o usa background agents en paralelo solo si no hay file conflicts / Blocked-by lo permite).
