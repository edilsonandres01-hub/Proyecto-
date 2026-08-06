# ADR-003: Deepgram primary, Whisper fallback

## Status
Accepted

## Decision
Streaming/batch STT via Deepgram when `DEEPGRAM_API_KEY` present; Whisper/OpenAI batch as fallback; FFmpeg normalizes to 16k mono WAV.

## Consequences
No key → empty/sim path; Zoom bot can still join in simulator mode.
