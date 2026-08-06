# Meeting Copilot Enterprise — Architecture

See plan hybrid stack. Runtime entrypoints:

| Component | Path / URL |
|-----------|------------|
| API | `services/meeting-api` → `http://localhost:5088` |
| Swagger | `/swagger` |
| SignalR | `/hubs/meeting` |
| Web UI | `apps/web` → `/meeting` |
| Electron | `apps/meeting-desktop` |
| Compose | `infra/docker/docker-compose.yml` |
| K8s | `infra/k8s/` |

## Modules
1. Capture — `IMeetingBotAdapter` (Zoom live/sim, Meet/Teams stubs, WebRTC)
2. Transcription — FFmpeg + Deepgram/Whisper → Kafka/SignalR
3. Contextual engine — `InsightHeuristics` + optional LLM
4. Answer copiloto — `ExtractiveAnswerCopilot` + floating panel
5. Smart notes — `MinutesBuilder`
6. Enterprise memory — PG + embeddings + search API
