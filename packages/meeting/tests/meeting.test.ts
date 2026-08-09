import assert from 'node:assert/strict';
import { describe, it } from 'node:test';

import {
  appendSegment,
  createSession,
  extractImportantNotes,
  suggestAnswers,
  type MeetingSession,
} from '../src/index.js';

const SAMPLE = `
Hola equipo. Decidimos lanzar el piloto en México la próxima semana.
Ana se compromete a preparar el onboarding antes del viernes.
Riesgo: si Meta rechaza el template HSM, retrasamos el go-live.
¿Alguien puede confirmar el presupuesto de ads?
Carlos: el presupuesto aprobado es de 15 mil pesos.
Acordamos reunirnos el jueves a las 10.
`.trim();

function sessionWithTranscript(text: string): MeetingSession {
  let s = createSession({ title: 'Standup', locale: 'es-MX' });
  s = appendSegment(s, { speaker: 'Host', text, at: new Date().toISOString() });
  return s;
}

describe('createSession', () => {
  it('creates an empty session with id and locale', () => {
    const s = createSession({ title: 'Demo', locale: 'es-MX' });
    assert.ok(s.id.length > 8);
    assert.equal(s.title, 'Demo');
    assert.equal(s.locale, 'es-MX');
    assert.equal(s.segments.length, 0);
    assert.equal(s.status, 'live');
  });
});

describe('appendSegment', () => {
  it('appends transcript and ignores empty text', () => {
    let s = createSession({ title: 'X', locale: 'es-MX' });
    s = appendSegment(s, { text: '  Hola mundo  ', at: '2026-01-01T00:00:00.000Z' });
    s = appendSegment(s, { text: '   ', at: '2026-01-01T00:00:01.000Z' });
    assert.equal(s.segments.length, 1);
    assert.equal(s.segments[0]?.text, 'Hola mundo');
    assert.match(s.transcriptText, /Hola mundo/);
  });
});

describe('extractImportantNotes', () => {
  it('detects decisions, actions, risks and open questions', () => {
    const s = sessionWithTranscript(SAMPLE);
    const notes = extractImportantNotes(s);
    const kinds = new Set(notes.map((n) => n.kind));
    assert.ok(kinds.has('decision'));
    assert.ok(kinds.has('action'));
    assert.ok(kinds.has('risk'));
    assert.ok(kinds.has('open_question'));
    assert.ok(notes.every((n) => n.text.length > 0 && n.evidence.length > 0));
  });

  it('returns empty for trivial chatter', () => {
    const s = sessionWithTranscript('ja ja qué tal el clima hoy');
    const notes = extractImportantNotes(s);
    assert.equal(notes.length, 0);
  });
});

describe('suggestAnswers', () => {
  it('returns ranked answer options with evidence for a question', () => {
    const s = sessionWithTranscript(SAMPLE);
    const result = suggestAnswers(s, '¿Cuál es el presupuesto de ads?');
    assert.ok(result.answers.length >= 2);
    assert.ok(result.answers[0]!.confidence >= result.answers[1]!.confidence);
    assert.ok(result.answers.some((a) => /15\s*mil|15000|presupuesto/i.test(a.text)));
    assert.ok(result.answers[0]!.evidence.length > 0);
  });

  it('still suggests honest fallbacks when nothing matches', () => {
    const s = sessionWithTranscript('Hablamos del clima y del café.');
    const result = suggestAnswers(s, '¿Fecha de go-live en Brasil?');
    assert.ok(result.answers.length >= 2);
    assert.ok(result.answers.some((a) => /no (se )?(mencion|dijo)|aún no|no quedó/i.test(a.text)));
  });
});
