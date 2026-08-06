# ADR-001: Hybrid Next.js + .NET 9

## Status
Accepted

## Context
PyMEBot UI already exists in Next.js. Enterprise meeting capture, Kafka, and CQRS fit Clean Architecture on .NET 9.

## Decision
- Frontend: Next.js (+ Electron shell)
- Backend: `services/meeting-api` (.NET 9, MediatR/CQRS)
- Commerce PyMEBot remains TypeScript

## Consequences
Two runtimes in monorepo; OpenAPI/SignalR bridge the UI.
