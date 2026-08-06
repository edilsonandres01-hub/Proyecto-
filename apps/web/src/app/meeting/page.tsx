'use client';

import Link from 'next/link';
import { FormEvent, useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { AnimatePresence, motion } from 'framer-motion';

type Note = {
  id: string;
  kind: 'action' | 'decision' | 'risk' | 'open_question' | 'highlight';
  text: string;
  score: number;
};

type Segment = { id: string; speaker?: string; text: string; at: string };

type Answer = {
  id: string;
  text: string;
  confidence: number;
  evidence: string[];
  tone: 'direct' | 'cautious' | 'clarify';
};

type SpeechRec = {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onresult: ((ev: SpeechRecognitionEventLike) => void) | null;
  onerror: ((ev: { error: string }) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
};

type SpeechRecognitionEventLike = {
  resultIndex: number;
  results: ArrayLike<{ isFinal: boolean; 0: { transcript: string } }>;
};

declare global {
  interface Window {
    webkitSpeechRecognition?: new () => SpeechRec;
    SpeechRecognition?: new () => SpeechRec;
  }
}

const KIND_LABEL: Record<Note['kind'], string> = {
  decision: 'Decisión',
  action: 'Acción',
  risk: 'Riesgo',
  open_question: 'Pregunta',
  highlight: 'Dato',
};

const QUICK_ASK = [
  '¿Cuál es el presupuesto?',
  '¿Qué quedó decidido?',
  '¿Cuáles son los riesgos?',
  '¿Quién tiene acciones?',
];

export default function MeetingPage() {
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [title, setTitle] = useState('Reunión');
  const [segments, setSegments] = useState<Segment[]>([]);
  const [notes, setNotes] = useState<Note[]>([]);
  const [listening, setListening] = useState(false);
  const [interim, setInterim] = useState('');
  const [question, setQuestion] = useState('');
  const [answers, setAnswers] = useState<Answer[]>([]);
  const [busyAsk, setBusyAsk] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [speechSupported, setSpeechSupported] = useState(false);

  const recognitionRef = useRef<SpeechRec | null>(null);
  const sessionIdRef = useRef<string | null>(null);
  const bottomRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    sessionIdRef.current = sessionId;
  }, [sessionId]);

  useEffect(() => {
    setSpeechSupported(Boolean(window.SpeechRecognition || window.webkitSpeechRecognition));
  }, []);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [segments, interim]);

  const applySnapshot = useCallback(
    (data: { session: { id: string; title: string; segments: Segment[] }; notes: Note[] }) => {
      setSessionId(data.session.id);
      setTitle(data.session.title);
      setSegments(data.session.segments);
      setNotes(data.notes);
      setAnswers([]);
      setError(null);
    },
    [],
  );

  async function startSession(demo: boolean) {
    setError(null);
    stopListening();
    const res = await fetch('/api/meeting/session', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ demo, title: demo ? 'Demo — piloto ventas' : 'Reunión en vivo' }),
    });
    if (!res.ok) {
      setError('No pude crear la sesión.');
      return;
    }
    const data = await res.json();
    applySnapshot(data);
  }

  async function pushSegment(text: string, speaker = 'Tú') {
    const id = sessionIdRef.current;
    if (!id || !text.trim()) return;
    const res = await fetch('/api/meeting/segment', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ sessionId: id, text, speaker }),
    });
    if (!res.ok) return;
    const data = await res.json();
    setSegments(data.session.segments);
    setNotes(data.notes);
  }

  function stopListening() {
    recognitionRef.current?.stop();
    recognitionRef.current = null;
    setListening(false);
    setInterim('');
  }

  function startListening() {
    const Ctor = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!Ctor) {
      setError('Tu navegador no soporta transcripción en vivo. Usa Demo o Chrome/Edge.');
      return;
    }
    if (!sessionIdRef.current) {
      setError('Inicia una sesión primero.');
      return;
    }

    const rec = new Ctor();
    rec.lang = 'es-MX';
    rec.continuous = true;
    rec.interimResults = true;
    rec.onresult = (ev) => {
      let interimBuf = '';
      for (let i = ev.resultIndex; i < ev.results.length; i += 1) {
        const piece = ev.results[i]![0].transcript;
        if (ev.results[i]!.isFinal) {
          void pushSegment(piece, 'Tú');
        } else {
          interimBuf += piece;
        }
      }
      setInterim(interimBuf);
    };
    rec.onerror = (ev) => {
      if (ev.error !== 'no-speech') {
        setError(`Micrófono: ${ev.error}`);
      }
      setListening(false);
    };
    rec.onend = () => {
      setListening(false);
      setInterim('');
    };
    recognitionRef.current = rec;
    rec.start();
    setListening(true);
    setError(null);
  }

  async function ask(q: string) {
    const trimmed = q.trim();
    if (!trimmed || !sessionId || busyAsk) return;
    setBusyAsk(true);
    setQuestion(trimmed);
    try {
      const res = await fetch('/api/meeting/ask', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ sessionId, question: trimmed }),
      });
      const data = await res.json();
      if (!res.ok) {
        setError(data.error || 'No pude sugerir respuestas.');
        return;
      }
      setAnswers(data.answers);
    } finally {
      setBusyAsk(false);
    }
  }

  function onAskSubmit(e: FormEvent) {
    e.preventDefault();
    void ask(question);
  }

  const noteCounts = useMemo(() => {
    return notes.reduce(
      (acc, n) => {
        acc[n.kind] = (acc[n.kind] || 0) + 1;
        return acc;
      },
      {} as Partial<Record<Note['kind'], number>>,
    );
  }, [notes]);

  return (
    <main className="atmosphere min-h-screen">
      <div className="grid-noise pointer-events-none absolute inset-0 opacity-60" />

      <header className="relative z-10 mx-auto flex max-w-7xl items-center justify-between px-5 py-5 md:px-8">
        <div className="flex items-center gap-4">
          <Link href="/" className="text-sm font-semibold text-[var(--moss)]">
            PyMEBot
          </Link>
          <span className="display text-2xl font-semibold tracking-tight text-[var(--ink)]">
            Meeting Copilot
          </span>
        </div>
        <div className="flex items-center gap-2">
          <button type="button" className="btn-ghost text-sm !py-2 !px-4" onClick={() => void startSession(true)}>
            Demo
          </button>
          <button type="button" className="btn-primary text-sm !py-2 !px-4" onClick={() => void startSession(false)}>
            Nueva reunión
          </button>
        </div>
      </header>

      <section className="relative z-10 mx-auto grid max-w-7xl gap-6 px-5 pb-16 md:grid-cols-[1.2fr_0.9fr] md:px-8">
        <motion.div
          initial={{ opacity: 0, y: 16 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.5 }}
          className="flex min-h-[70vh] flex-col rounded-3xl border border-[var(--line)] bg-white/50 p-5 backdrop-blur-md md:p-6"
        >
          <div className="mb-4 flex flex-wrap items-end justify-between gap-3">
            <div>
              <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--moss)]">
                Transcripción en vivo
              </p>
              <h1 className="display mt-1 text-3xl text-[var(--ink)]">{title}</h1>
            </div>
            <div className="flex items-center gap-2">
              {sessionId && (
                <button
                  type="button"
                  className={listening ? 'btn-primary !bg-[var(--coral)] !text-white' : 'btn-primary'}
                  onClick={() => (listening ? stopListening() : startListening())}
                  disabled={!speechSupported && !listening}
                >
                  {listening ? 'Detener mic' : 'Conectar mic'}
                </button>
              )}
            </div>
          </div>

          {!sessionId && (
            <div className="flex flex-1 flex-col items-start justify-center gap-4">
              <p className="max-w-md text-lg text-[var(--moss)]">
                Conéctate a la reunión con el micrófono, transcribe, captura notas importantes y obtén
                respuestas al instante cuando te pregunten.
              </p>
              <p className="text-sm text-[var(--moss)]/80">
                Empieza con <strong>Demo</strong> (sin mic) o <strong>Nueva reunión</strong> + micrófono.
              </p>
            </div>
          )}

          {sessionId && (
            <div className="flex-1 space-y-3 overflow-y-auto pr-1 text-[15px] leading-relaxed">
              {segments.map((s) => (
                <p key={s.id} className="text-[var(--ink)]">
                  {s.speaker && (
                    <span className="mr-2 font-semibold text-[var(--moss)]">{s.speaker}</span>
                  )}
                  {s.text}
                </p>
              ))}
              {interim && (
                <p className="italic text-[var(--moss)]/70">{interim}</p>
              )}
              <div ref={bottomRef} />
            </div>
          )}

          {error && <p className="mt-3 text-sm text-[var(--coral)]">{error}</p>}
        </motion.div>

        <div className="flex flex-col gap-6">
          <motion.div
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.55, delay: 0.08 }}
            className="rounded-3xl border border-[var(--line)] bg-white/50 p-5 backdrop-blur-md md:p-6"
          >
            <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--moss)]">
              Notas importantes
            </p>
            <p className="mt-1 text-sm text-[var(--moss)]/80">
              {notes.length
                ? `${notes.length} capturadas · ${noteCounts.decision || 0} decisiones · ${noteCounts.action || 0} acciones`
                : 'Aparecerán decisiones, acciones, riesgos y preguntas abiertas.'}
            </p>
            <ul className="mt-4 max-h-56 space-y-3 overflow-y-auto">
              <AnimatePresence initial={false}>
                {notes.map((n) => (
                  <motion.li
                    key={n.id}
                    initial={{ opacity: 0, x: 8 }}
                    animate={{ opacity: 1, x: 0 }}
                    className="border-l-2 border-[var(--lime)] pl-3"
                  >
                    <span className="text-[11px] font-bold uppercase tracking-wider text-[var(--moss)]">
                      {KIND_LABEL[n.kind]}
                    </span>
                    <p className="text-sm text-[var(--ink)]">{n.text}</p>
                  </motion.li>
                ))}
              </AnimatePresence>
            </ul>
          </motion.div>

          <motion.div
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.55, delay: 0.16 }}
            className="flex flex-1 flex-col rounded-3xl border border-[var(--line)] bg-[var(--ink)] p-5 text-[var(--sand)] md:p-6"
          >
            <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--lime)]">
              Respuestas al instante
            </p>
            <p className="mt-1 text-sm text-white/70">
              Cuando te pregunten en la reunión, escribe aquí y obtén opciones con evidencia.
            </p>

            <div className="mt-3 flex flex-wrap gap-2">
              {QUICK_ASK.map((q) => (
                <button
                  key={q}
                  type="button"
                  disabled={!sessionId || busyAsk}
                  onClick={() => void ask(q)}
                  className="rounded-full border border-white/20 px-3 py-1 text-xs text-white/90 hover:bg-white/10 disabled:opacity-40"
                >
                  {q}
                </button>
              ))}
            </div>

            <form onSubmit={onAskSubmit} className="mt-4 flex gap-2">
              <input
                value={question}
                onChange={(e) => setQuestion(e.target.value)}
                placeholder={sessionId ? 'Te preguntaron…' : 'Inicia una sesión primero'}
                disabled={!sessionId || busyAsk}
                className="min-w-0 flex-1 rounded-2xl border border-white/15 bg-white/10 px-4 py-3 text-sm text-white placeholder:text-white/40 outline-none focus:border-[var(--lime)]"
              />
              <button
                type="submit"
                disabled={!sessionId || busyAsk}
                className="rounded-2xl bg-[var(--lime)] px-4 py-3 text-sm font-semibold text-[var(--ink)] disabled:opacity-40"
              >
                {busyAsk ? '…' : 'Sugerir'}
              </button>
            </form>

            <ul className="mt-4 space-y-3">
              {answers.map((a, idx) => (
                <li key={a.id} className="rounded-2xl bg-white/8 px-4 py-3">
                  <div className="mb-1 flex items-center justify-between gap-2 text-[11px] uppercase tracking-wider text-[var(--lime)]">
                    <span>
                      Opción {idx + 1} · {a.tone}
                    </span>
                    <span>{Math.round(a.confidence * 100)}%</span>
                  </div>
                  <p className="text-sm leading-relaxed text-white">{a.text}</p>
                </li>
              ))}
            </ul>
          </motion.div>
        </div>
      </section>
    </main>
  );
}
