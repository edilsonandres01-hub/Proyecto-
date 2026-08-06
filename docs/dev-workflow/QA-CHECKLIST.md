# QA Checklist (humano — impone gusto)

Usar después de cada issue AFK “listo” y antes de merge.

## Funcional

- [ ] Acceptance criteria del issue se cumplen en UI o API real (`/portal`, `/sim`, o curl)
- [ ] Happy path + 1 error path
- [ ] Multi-tenant: otro tenant no ve datos (si aplica)
- [ ] Mutaciones piden confirmación explícita (pedidos/cobros)

## Calidad agente / producto

- [ ] Copy sin asesoría fiscal/legal
- [ ] Mensajes cortos, accionables (estilo WhatsApp)
- [ ] No hay “slop” obvio (nombres raros, UI rota, estados imposibles)

## Ingeniería

- [ ] `npm test` verde
- [ ] Types/lint del área tocada
- [ ] Tests prueban comportamiento, no implementan el cheat
- [ ] Diff acotado al issue (sin refactors turísticos)

## Cierre

- [ ] Hallazgos → nuevos issues en `docs/dev-workflow/issues/`
- [ ] Issue marcado done; asset obsoleto archivado (anti doc-rot)
