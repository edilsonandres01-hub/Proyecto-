# 01 — Meeting domain deep module

- **Type:** AFK
- **Status:** done
- **Blocked by:** []
- **Blocks:** [02]

## Goal
Package `@pymebot/meeting` con interfaz pequeña: crear sesión, append transcript, extract notes, suggest answers. Tests TDD verdes.

## Acceptance criteria
- [ ] `createSession`, `appendSegment`, `extractImportantNotes`, `suggestAnswers`
- [ ] Notas tipadas: action | decision | risk | open_question | highlight
- [ ] `suggestAnswers` devuelve ≥2 opciones rankeadas con evidencia del transcript
- [ ] Tests node:test cubren casos ES

## Modules / files
- `packages/meeting/**`

## Test plan
- TDD en `packages/meeting/tests/meeting.test.ts`
- `npm test -w @pymebot/meeting`

## Out of scope
- UI, APIs HTTP, Web Speech, Prisma
