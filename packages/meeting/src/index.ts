/**
 * @pymebot/meeting — deep module
 * Small interface: session lifecycle, notes, instant answer suggestions.
 */

export type MeetingLocale = 'es-MX' | 'en-US';

export type NoteKind = 'action' | 'decision' | 'risk' | 'open_question' | 'highlight';

export type TranscriptSegment = {
  id: string;
  speaker?: string;
  text: string;
  at: string;
};

export type ImportantNote = {
  id: string;
  kind: NoteKind;
  text: string;
  evidence: string;
  score: number;
};

export type AnswerOption = {
  id: string;
  text: string;
  confidence: number;
  evidence: string[];
  tone: 'direct' | 'cautious' | 'clarify';
};

export type MeetingSession = {
  id: string;
  title: string;
  locale: MeetingLocale;
  status: 'live' | 'ended';
  createdAt: string;
  segments: TranscriptSegment[];
  transcriptText: string;
};

export type CreateSessionInput = {
  title?: string;
  locale?: MeetingLocale;
};

export type AppendSegmentInput = {
  text: string;
  speaker?: string;
  at?: string;
};

function id(prefix: string): string {
  return `${prefix}_${Math.random().toString(36).slice(2, 10)}${Date.now().toString(36).slice(-4)}`;
}

export function createSession(input: CreateSessionInput = {}): MeetingSession {
  return {
    id: id('meet'),
    title: input.title?.trim() || 'Reunión',
    locale: input.locale ?? 'es-MX',
    status: 'live',
    createdAt: new Date().toISOString(),
    segments: [],
    transcriptText: '',
  };
}

export function appendSegment(session: MeetingSession, input: AppendSegmentInput): MeetingSession {
  const text = input.text.trim().replace(/\s+/g, ' ');
  if (!text) return session;

  const segment: TranscriptSegment = {
    id: id('seg'),
    speaker: input.speaker?.trim() || undefined,
    text,
    at: input.at ?? new Date().toISOString(),
  };

  const segments = [...session.segments, segment];
  const transcriptText = segments
    .map((s) => (s.speaker ? `${s.speaker}: ${s.text}` : s.text))
    .join('\n');

  return { ...session, segments, transcriptText };
}

export function endSession(session: MeetingSession): MeetingSession {
  return { ...session, status: 'ended' };
}

type Pattern = { kind: NoteKind; re: RegExp; weight: number };

const ES_PATTERNS: Pattern[] = [
  {
    kind: 'decision',
    re: /\b(decidimos|se acord[oó]|acordamos|qued[oó] acordado|vamos a lanzar|aprobado)\b/i,
    weight: 0.9,
  },
  {
    kind: 'action',
    re: /\b(se compromete|me encargo|encargad[oa]|hay que|debemos|acción|todo[: ]|antes del)\b/i,
    weight: 0.85,
  },
  {
    kind: 'risk',
    re: /\b(riesgo|si .+ retras|blocker|bloqueante|problema|preocupa)\b/i,
    weight: 0.88,
  },
  {
    kind: 'open_question',
    re: /\b(¿[^?]+\?|alguien puede|podemos confirmar|queda pendiente)\b/i,
    weight: 0.8,
  },
  {
    kind: 'highlight',
    re: /\b(presupuesto|go-?live|deadline|fecha|piloto|métrica|kpi)\b/i,
    weight: 0.55,
  },
];

const EN_PATTERNS: Pattern[] = [
  { kind: 'decision', re: /\b(we decided|agreed|we will launch|approved)\b/i, weight: 0.9 },
  { kind: 'action', re: /\b(will own|action item|need to|by friday|assigned to)\b/i, weight: 0.85 },
  { kind: 'risk', re: /\b(risk|blocker|if .+ delay|concern)\b/i, weight: 0.88 },
  { kind: 'open_question', re: /\b(\?|can someone|please confirm|open question)\b/i, weight: 0.8 },
  { kind: 'highlight', re: /\b(budget|go-?live|deadline|pilot|kpi)\b/i, weight: 0.55 },
];

function sentencesOf(text: string): string[] {
  return text
    .split(/(?<=[.!?\n])\s+/)
    .map((s) => s.trim())
    .filter((s) => s.length > 12);
}

export function extractImportantNotes(session: MeetingSession): ImportantNote[] {
  const patterns = session.locale === 'en-US' ? EN_PATTERNS : ES_PATTERNS;
  const sentences = sentencesOf(session.transcriptText);
  const notes: ImportantNote[] = [];

  for (const sentence of sentences) {
    for (const p of patterns) {
      if (!p.re.test(sentence)) continue;
      notes.push({
        id: id('note'),
        kind: p.kind,
        text: sentence.replace(/^[-•\s]+/, ''),
        evidence: sentence,
        score: p.weight,
      });
      break;
    }
  }

  // Deduplicate near-identical text, keep highest score
  const byKey = new Map<string, ImportantNote>();
  for (const n of notes) {
    const key = `${n.kind}:${n.text.toLowerCase().slice(0, 80)}`;
    const prev = byKey.get(key);
    if (!prev || n.score > prev.score) byKey.set(key, n);
  }

  return [...byKey.values()].sort((a, b) => b.score - a.score).slice(0, 12);
}

function tokenize(q: string): string[] {
  return q
    .toLowerCase()
    .normalize('NFD')
    .replace(/\p{M}/gu, '')
    .split(/[^a-z0-9áéíóúñü]+/i)
    .map((t) => t.trim())
    .filter((t) => t.length > 2 && !STOP.has(t));
}

const STOP = new Set([
  'que',
  'qué',
  'cual',
  'cuál',
  'como',
  'cómo',
  'cuando',
  'dónde',
  'donde',
  'para',
  'por',
  'una',
  'unos',
  'unas',
  'los',
  'las',
  'del',
  'con',
  'sin',
  'the',
  'and',
  'for',
  'what',
  'when',
  'where',
  'how',
  'who',
  'are',
  'is',
  'this',
  'that',
]);

function scoreSentence(tokens: string[], sentence: string): number {
  const hay = sentence
    .toLowerCase()
    .normalize('NFD')
    .replace(/\p{M}/gu, '');
  if (!tokens.length) return 0;
  let hits = 0;
  for (const t of tokens) {
    if (hay.includes(t)) hits += 1;
  }
  let score = hits / tokens.length;
  // Prefer factual answers over open questions when ranking evidence
  if (/[¿?]/.test(sentence) || /\balguien puede\b/i.test(sentence)) score *= 0.55;
  if (/\b(\d+|mil|aprobado|acordamos|decidimos|es de)\b/i.test(sentence)) score *= 1.25;
  return Math.min(score, 1);
}

export type SuggestAnswersResult = {
  question: string;
  answers: AnswerOption[];
  notesUsed: ImportantNote[];
};

export function suggestAnswers(session: MeetingSession, question: string): SuggestAnswersResult {
  const q = question.trim();
  const tokens = tokenize(q);
  const notes = extractImportantNotes(session);
  const sentences = sentencesOf(session.transcriptText);

  const ranked = sentences
    .map((s) => ({ s, score: scoreSentence(tokens, s) }))
    .filter((x) => x.score > 0)
    .sort((a, b) => b.score - a.score);

  const answers: AnswerOption[] = [];

  if (ranked[0] && ranked[0].score >= 0.34) {
    const top = ranked[0];
    answers.push({
      id: id('ans'),
      text: `Según lo dicho en la reunión: ${top.s}`,
      confidence: Math.min(0.95, 0.55 + top.score * 0.4),
      evidence: [top.s],
      tone: 'direct',
    });

    if (ranked[1]) {
      answers.push({
        id: id('ans'),
        text: `También se mencionó: ${ranked[1].s}`,
        confidence: Math.min(0.85, 0.4 + ranked[1].score * 0.4),
        evidence: [ranked[1].s],
        tone: 'cautious',
      });
    }

    const relatedNote = notes.find((n) => scoreSentence(tokens, n.text) > 0.2);
    if (relatedNote) {
      answers.push({
        id: id('ans'),
        text: `Nota clave (${relatedNote.kind}): ${relatedNote.text}`,
        confidence: Math.min(0.8, relatedNote.score),
        evidence: [relatedNote.evidence],
        tone: 'cautious',
      });
    }
  }

  // Always offer a clarify / honest path so the UI never stalls
  answers.push({
    id: id('ans'),
    text:
      session.locale === 'en-US'
        ? 'That was not clearly stated yet — I can ask the room to confirm.'
        : 'Eso aún no quedó explícito en la transcripción; conviene confirmarlo en voz alta con el equipo.',
    confidence: ranked[0]?.score && ranked[0].score >= 0.34 ? 0.35 : 0.7,
    evidence: [],
    tone: 'clarify',
  });

  if (answers.length < 2) {
    answers.push({
      id: id('ans'),
      text:
        session.locale === 'en-US'
          ? 'No matching detail yet. Want me to flag it as an open question?'
          : 'No encontré el detalle en lo transcrito. ¿Lo marco como pregunta abierta?',
      confidence: 0.55,
      evidence: [],
      tone: 'clarify',
    });
  }

  // Unique by text, sort by confidence
  const uniq = new Map<string, AnswerOption>();
  for (const a of answers) {
    if (!uniq.has(a.text)) uniq.set(a.text, a);
  }

  return {
    question: q,
    answers: [...uniq.values()].sort((a, b) => b.confidence - a.confidence).slice(0, 4),
    notesUsed: notes.filter((n) => scoreSentence(tokens, n.text) > 0.15).slice(0, 5),
  };
}

/** Demo transcript for UI without a live mic */
export const DEMO_TRANSCRIPT_ES = `Buenos días. Decidimos lanzar el piloto de Meeting Copilot con el equipo de ventas en México.
María se compromete a enviar la lista de cuentas antes del miércoles.
Riesgo: si el micrófono del navegador falla en Safari, usamos el modo demo.
¿Alguien puede confirmar el presupuesto de ads?
Luis: el presupuesto aprobado es de 15 mil pesos para abril.
Acordamos la siguiente revisión el jueves a las 10.
También destacamos la métrica principal: tiempo de respuesta a preguntas en reunión menor a un segundo.`;
