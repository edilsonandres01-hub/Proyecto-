# Security & compliance hooks

- `ConsentCaptured` must be true before `/api/meetings/join-bot` (UI consent checkbox defaults to off).
- Secrets only via env / K8s Secret (`ZOOM_*`, `DEEPGRAM_API_KEY`, `OPENAI_API_KEY`, OIDC client secrets).
- Auth: set `REQUIRE_AUTH=true` + `OIDC_AUTHORITY` (+ optional `OIDC_AUDIENCE`) to enable JWT Bearer validation on API + hubs. Development may run open when `REQUIRE_AUTH` is unset.
- CORS: set `CORS_ORIGINS` to the public web origin(s). Development without `CORS_ORIGINS` allows any origin for local DX.
- Swagger UI is Development-only.
- Demo mode (`CreateMeetingRequest.Demo` / `ALLOW_DEMO_MODE`) is forbidden in Production and never auto-sets consent.
- Zoom / Meet / Teams: Production fails closed when adapters are missing credentials or unimplemented (no fake “joined”).
- Audit: join/leave published on Kafka topics `meeting.joined` / `meeting.left` when Kafka is configured.
- PII: avoid logging transcript bodies at Information level in production.
- Retention/deletion: expose meeting end + future purge job (hook documented, not full legal pack).
- Postgres is mandatory in Production (`MEETING_DATABASE_URL`).
