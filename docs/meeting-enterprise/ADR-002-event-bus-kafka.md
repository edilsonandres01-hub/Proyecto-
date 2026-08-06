# ADR-002: Kafka (Redpanda) event bus

## Status
Accepted

## Decision
Canonical topics: `meeting.*`, `transcript.*`, `insight.detected`, `copilot.suggestion.ready`, `notes.snapshot.updated`, `memory.indexed`.
Local dev uses in-memory bus + optional Kafka publish when `KAFKA_BOOTSTRAP_SERVERS` is set.

## Consequences
Consumers can scale independently; UI also gets SignalR push for low latency.
