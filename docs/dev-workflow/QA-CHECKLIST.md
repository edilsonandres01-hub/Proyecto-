# QA Checklist (humano — impone gusto)

Usar después de cada issue AFK “listo” y antes de merge.

## Funcional

- [ ] Acceptance criteria del issue se cumplen (UI, API o ambos)
- [ ] Happy path + 1 error path
- [ ] Multi-tenant: otro tenant no ve datos (si aplica)
- [ ] Mutaciones piden confirmación explícita (pedidos/cobros)
- [ ] Meetings: consentimiento marcado antes de unir bot / capturar

## Calidad producto

- [ ] Copy sin asesoría fiscal/legal
- [ ] Mensajes cortos, accionables
- [ ] No hay “slop” obvio (nombres raros, UI rota, estados imposibles)

## Ingeniería

- [ ] `npm test` verde (si tocaste JS/TS)
- [ ] `dotnet test services/meeting-api/Meeting.sln` verde (si tocaste .NET)
- [ ] Types/lint del área tocada
- [ ] Tests prueban comportamiento, no hacen cheat
- [ ] Diff acotado al issue (sin refactors turísticos)

## Cierre

- [ ] Hallazgos → nuevos issues en `docs/dev-workflow/issues/`
- [ ] Issue marcado done; asset obsoleto archivado (anti doc-rot)
