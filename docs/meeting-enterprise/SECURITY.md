# Security & compliance hooks

- `ConsentCaptured` must be true before `/api/meetings/join-bot`.
- Secrets only via env / K8s Secret (`ZOOM_*`, `DEEPGRAM_API_KEY`, `OPENAI_API_KEY`).
- Optional OIDC: set `OIDC_AUTHORITY` + `OIDC_AUDIENCE` to enable JWT bearer on API (local/dev skips).
- Audit: join/leave published on Kafka topics `meeting.joined` / `meeting.left`.
- PII: avoid logging transcript bodies at Information level in production.
- Retention/deletion: expose meeting end + future purge job (hook documented, not full legal pack).
