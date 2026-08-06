'use client';

import Link from 'next/link';
import { FormEvent, useCallback, useEffect, useRef, useState } from 'react';
import { AnimatePresence, motion } from 'framer-motion';
import * as signalR from '@microsoft/signalr';
import { meetingApiBase, meetingFetch } from '@/lib/meeting-api';

type Insight = {
  id: string;
  type: string;
  priority: string;
  topic: string;
  summary: string;
  evidence: string;
  assignee?: string | null;
  dueDateHint?: string | null;
  responseTimeHint?: string | null;
};

type Utterance = { id: string; text: string; speakerLabel?: string | null; isFinal: boolean; timestamp: string };
type Answer = { id: string; text: string; confidence: number; tone: string; evidence: string[] };
type NoteDoc = { id: string; version: number; markdown: string; jsonPayload: string };
type MemoryHit = { id: string; kind: string; title: string; content: string };

type MeetingDto = {
  id: string;
  title: string;
  platform: string;
  status: string;
  consentCaptured: boolean;
  utterances: Utterance[];
  insights: Insight[];
  latestNotes?: NoteDoc | null;
};

type CopilotAlert = {
  question: string;
  answers: Answer[];
  insightId?: string;
};

const KIND_LABEL: Record<string, string> = {
  Decision: 'Decisión',
  Task: 'Tarea',
  Risk: 'Riesgo',
  Agreement: 'Acuerdo',
  DirectedQuestion: 'Pregunta',
  Date: 'Fecha',
  Highlight: 'Dato',
};

export default function MeetingEnterprisePage() {
  const [meeting, setMeeting] = useState<MeetingDto | null>(null);
  const [interim, setInterim] = useState('');
  const [listening, setListening] = useState(false);
  const [question, setQuestion] = useState('');
  const [answers, setAnswers] = useState<Answer[]>([]);
  const [copilot, setCopilot] = useState<CopilotAlert | null>(null);
  const [notesMd, setNotesMd] = useState('');
  const [memoryQ, setMemoryQ] = useState('');
  const [memoryHits, setMemoryHits] = useState<MemoryHit[]>([]);
  const [botUrl, setBotUrl] = useState('https://zoom.us/j/demo');
  const [platform, setPlatform] = useState('Zoom');
  const [consent, setConsent] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const recognitionRef = useRef<{ stop: () => void } | null>(null);
  const meetingIdRef = useRef<string | null>(null);
  const hubRef = useRef<signalR.HubConnection | null>(null);
  const bottomRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    meetingIdRef.current = meeting?.id ?? null;
  }, [meeting?.id]);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [meeting?.utterances, interim]);

  const connectHub = useCallback(async (meetingId: string) => {
    await hubRef.current?.stop().catch(() => undefined);
    const conn = new signalR.HubConnectionBuilder()
      .withUrl(`${meetingApiBase()}/hubs/meeting`)
      .withAutomaticReconnect()
      .build();

    conn.on('transcript', (ev: { text: string; speakerLabel?: string; isFinal: boolean; utteranceId: string; at: string }) => {
      if (!ev.isFinal) {
        setInterim(ev.text);
        return;
      }
      setInterim('');
      setMeeting((m) => {
        if (!m) return m;
        if (m.utterances.some((u) => u.id === ev.utteranceId)) return m;
        return {
          ...m,
          utterances: [
            ...m.utterances,
            {
              id: ev.utteranceId,
              text: ev.text,
              speakerLabel: ev.speakerLabel,
              isFinal: true,
              timestamp: ev.at,
            },
          ],
        };
      });
    });

    conn.on('insight', (ev: Insight & { insightId?: string; summary: string; type: string }) => {
      setMeeting((m) => {
        if (!m) return m;
        const id = (ev as { insightId?: string }).insightId || ev.id;
        if (m.insights.some((i) => i.id === id)) return m;
        return {
          ...m,
          insights: [
            {
              id,
              type: ev.type,
              priority: (ev as { priority?: string }).priority || 'Medium',
              topic: (ev as { tema?: string; topic?: string }).tema || ev.topic || 'General',
              summary: ev.summary,
              evidence: (ev as { evidence?: string }).evidence || ev.summary,
              assignee: (ev as { destinatario?: string; assignee?: string }).destinatario || ev.assignee,
              responseTimeHint: (ev as { tiempoRespuesta?: string }).tiempoRespuesta,
            },
            ...m.insights,
          ],
        };
      });
    });

    conn.on(
      'copilot',
      (ev: { question: string; answers: Answer[]; insightId: string }) => {
        setCopilot({ question: ev.question, answers: ev.answers, insightId: ev.insightId });
        setAnswers(ev.answers);
      },
    );

    conn.on('notes', (ev: { markdown: string; version: number }) => {
      setNotesMd(ev.markdown);
    });

    await conn.start();
    await conn.invoke('JoinMeeting', meetingId);
    hubRef.current = conn;
  }, []);

  async function startMeeting(demo: boolean) {
    setBusy(true);
    setError(null);
    setCopilot(null);
    try {
      const dto = await meetingFetch<MeetingDto>('/api/meetings', {
        method: 'POST',
        body: JSON.stringify({
          title: demo ? 'Demo — Meeting Copilot Enterprise' : 'Reunión en vivo',
          platform: demo ? 'WebRtcFallback' : platform,
          locale: 'es-MX',
          tenantId: 'default',
          selfDisplayName: 'Andrés',
          selfAliases: ['Andres', 'Andi'],
          consentCaptured: consent,
          demo,
        }),
      });
      setMeeting(dto);
      setNotesMd(dto.latestNotes?.markdown || '');
      setAnswers([]);
      await connectHub(dto.id);

      // If demo includes directed question to Andrés, surface copiloto from ask
      const directed = dto.insights.find((i) => i.type === 'DirectedQuestion');
      if (directed) {
        const ask = await meetingFetch<{ question: string; answers: Answer[] }>('/api/meetings/ask', {
          method: 'POST',
          body: JSON.stringify({ meetingId: dto.id, question: directed.summary }),
        });
        setCopilot({ question: ask.question, answers: ask.answers, insightId: directed.id });
        setAnswers(ask.answers);
      }
    } catch (e) {
      setError(e instanceof Error ? e.message : 'No pude crear la reunión (¿meeting-api en :5088?)');
    } finally {
      setBusy(false);
    }
  }

  async function joinBot() {
    if (!meeting) return;
    setBusy(true);
    setError(null);
    try {
      await meetingFetch('/api/meetings/join-bot', {
        method: 'POST',
        body: JSON.stringify({ meetingId: meeting.id, platform, meetingUrl: botUrl }),
      });
      const refreshed = await meetingFetch<MeetingDto>(`/api/meetings/${meeting.id}`);
      setMeeting(refreshed);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Bot join failed');
    } finally {
      setBusy(false);
    }
  }

  async function pushSegment(text: string, speaker = 'Tú') {
    const id = meetingIdRef.current;
    if (!id || !text.trim()) return;
    const dto = await meetingFetch<MeetingDto>('/api/meetings/transcript', {
      method: 'POST',
      body: JSON.stringify({ meetingId: id, text, speakerLabel: speaker, isFinal: true }),
    });
    setMeeting(dto);
    setNotesMd(dto.latestNotes?.markdown || notesMd);
  }

  function stopListening() {
    recognitionRef.current?.stop();
    recognitionRef.current = null;
    setListening(false);
    setInterim('');
  }

  function startListening() {
    const w = window as unknown as {
      SpeechRecognition?: new () => SpeechRec;
      webkitSpeechRecognition?: new () => SpeechRec;
    };
    type SpeechRec = {
      lang: string;
      continuous: boolean;
      interimResults: boolean;
      onresult: ((ev: { resultIndex: number; results: ArrayLike<{ isFinal: boolean; 0: { transcript: string } }> }) => void) | null;
      onerror: (() => void) | null;
      onend: (() => void) | null;
      start: () => void;
      stop: () => void;
    };
    const Ctor = w.SpeechRecognition || w.webkitSpeechRecognition;
    if (!Ctor || !meetingIdRef.current) {
      setError('Mic no disponible — usa Demo o Chrome/Edge.');
      return;
    }
    const rec = new Ctor();
    rec.lang = 'es-MX';
    rec.continuous = true;
    rec.interimResults = true;
    rec.onresult = (ev) => {
      let buf = '';
      for (let i = ev.resultIndex; i < ev.results.length; i += 1) {
        const piece = ev.results[i]![0].transcript;
        if (ev.results[i]!.isFinal) void pushSegment(piece);
        else buf += piece;
      }
      setInterim(buf);
    };
    rec.onerror = () => setListening(false);
    rec.onend = () => setListening(false);
    recognitionRef.current = rec;
    rec.start();
    setListening(true);
  }

  async function ask(q: string) {
    if (!meeting || !q.trim()) return;
    setBusy(true);
    try {
      const res = await meetingFetch<{ question: string; answers: Answer[] }>('/api/meetings/ask', {
        method: 'POST',
        body: JSON.stringify({ meetingId: meeting.id, question: q }),
      });
      setQuestion(res.question);
      setAnswers(res.answers);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Ask failed');
    } finally {
      setBusy(false);
    }
  }

  async function generateMinutes() {
    if (!meeting) return;
    const notes = await meetingFetch<NoteDoc>(`/api/meetings/${meeting.id}/minutes`, { method: 'POST' });
    setNotesMd(notes.markdown);
  }

  async function searchMemory(e?: FormEvent) {
    e?.preventDefault();
    const hits = await meetingFetch<MemoryHit[]>('/api/memory/search', {
      method: 'POST',
      body: JSON.stringify({ query: memoryQ, tenantId: 'default', limit: 8 }),
    });
    setMemoryHits(hits);
  }

  async function seedMemory() {
    await meetingFetch('/api/memory', {
      method: 'POST',
      body: JSON.stringify({
        kind: 'Project',
        title: 'QA Guardian',
        content: 'Módulo de QA con meta de cierre el viernes, sujeto a validación de producción.',
        projectKey: 'qa-guardian',
        tenantId: 'default',
      }),
    });
    setMemoryQ('QA Guardian');
    await searchMemory();
  }

  return (
    <main className="atmosphere min-h-screen">
      <div className="grid-noise pointer-events-none absolute inset-0 opacity-60" />

      <header className="relative z-10 mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-3 px-5 py-5 md:px-8">
        <div className="flex items-center gap-4">
          <Link href="/" className="text-sm font-semibold text-[var(--moss)]">
            PyMEBot
          </Link>
          <span className="display text-2xl font-semibold text-[var(--ink)]">Meeting Copilot</span>
          <span className="hidden text-xs font-semibold uppercase tracking-wider text-[var(--moss)] sm:inline">
            Enterprise
          </span>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <label className="flex items-center gap-2 text-xs text-[var(--moss)]">
            <input type="checkbox" checked={consent} onChange={(e) => setConsent(e.target.checked)} />
            Consentimiento grabación
          </label>
          <button type="button" className="btn-ghost text-sm !py-2 !px-4" disabled={busy} onClick={() => void startMeeting(true)}>
            Demo
          </button>
          <button type="button" className="btn-primary text-sm !py-2 !px-4" disabled={busy} onClick={() => void startMeeting(false)}>
            Nueva reunión
          </button>
        </div>
      </header>

      <section className="relative z-10 mx-auto grid max-w-7xl gap-6 px-5 pb-24 md:grid-cols-[1.15fr_0.85fr] md:px-8">
        <motion.div
          initial={{ opacity: 0, y: 16 }}
          animate={{ opacity: 1, y: 0 }}
          className="flex min-h-[70vh] flex-col rounded-3xl border border-[var(--line)] bg-white/50 p-5 backdrop-blur-md md:p-6"
        >
          <div className="mb-4 flex flex-wrap items-end justify-between gap-3">
            <div>
              <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--moss)]">
                Captura · Zoom / Meet / Teams / WebRTC
              </p>
              <h1 className="display mt-1 text-3xl text-[var(--ink)]">{meeting?.title || 'Sin sesión'}</h1>
              {meeting && (
                <p className="text-sm text-[var(--moss)]">
                  {meeting.platform} · {meeting.status} · {meeting.id.slice(0, 8)}
                </p>
              )}
            </div>
            {meeting && (
              <button
                type="button"
                className={listening ? 'btn-primary !bg-[var(--coral)] !text-white' : 'btn-primary'}
                onClick={() => (listening ? stopListening() : startListening())}
              >
                {listening ? 'Detener mic' : 'WebRTC mic'}
              </button>
            )}
          </div>

          {meeting && (
            <div className="mb-4 flex flex-wrap gap-2 rounded-2xl border border-[var(--line)] bg-white/40 p-3">
              <select
                value={platform}
                onChange={(e) => setPlatform(e.target.value)}
                className="rounded-xl border border-[var(--line)] bg-white/80 px-3 py-2 text-sm"
              >
                <option>Zoom</option>
                <option>GoogleMeet</option>
                <option>MicrosoftTeams</option>
                <option>WebRtcFallback</option>
              </select>
              <input
                value={botUrl}
                onChange={(e) => setBotUrl(e.target.value)}
                className="min-w-[220px] flex-1 rounded-xl border border-[var(--line)] bg-white/80 px-3 py-2 text-sm"
                placeholder="URL de la reunión"
              />
              <button type="button" className="btn-ghost !py-2 !px-4 text-sm" disabled={busy} onClick={() => void joinBot()}>
                Unir bot
              </button>
            </div>
          )}

          {!meeting && (
            <p className="my-auto max-w-lg text-lg text-[var(--moss)]">
              Arranca el API .NET (`dotnet run --project services/meeting-api/src/Meeting.Api`) y pulsa{' '}
              <strong>Demo</strong> para ver captura, insights, acta y copiloto de respuestas.
            </p>
          )}

          {meeting && (
            <div className="flex-1 space-y-3 overflow-y-auto text-[15px] leading-relaxed">
              {meeting.utterances.map((u) => (
                <p key={u.id}>
                  {u.speakerLabel && <span className="mr-2 font-semibold text-[var(--moss)]">{u.speakerLabel}</span>}
                  {u.text}
                </p>
              ))}
              {interim && <p className="italic text-[var(--moss)]/70">{interim}</p>}
              <div ref={bottomRef} />
            </div>
          )}
          {error && <p className="mt-3 text-sm text-[var(--coral)]">{error}</p>}
        </motion.div>

        <div className="flex flex-col gap-6">
          <motion.div
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            className="rounded-3xl border border-[var(--line)] bg-white/50 p-5 backdrop-blur-md"
          >
            <div className="flex items-center justify-between gap-2">
              <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--moss)]">Motor contextual</p>
              <button type="button" className="text-xs font-semibold text-[var(--moss)]" onClick={() => void generateMinutes()}>
                Generar acta
              </button>
            </div>
            <ul className="mt-3 max-h-48 space-y-2 overflow-y-auto">
              {(meeting?.insights || []).map((n) => (
                <li key={n.id} className="border-l-2 border-[var(--lime)] pl-3">
                  <span className="text-[11px] font-bold uppercase tracking-wider text-[var(--moss)]">
                    {KIND_LABEL[n.type] || n.type}
                    {n.assignee ? ` · ${n.assignee}` : ''}
                  </span>
                  <p className="text-sm text-[var(--ink)]">{n.summary}</p>
                </li>
              ))}
            </ul>
          </motion.div>

          <motion.div
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ delay: 0.08 }}
            className="rounded-3xl border border-[var(--line)] bg-white/50 p-5 backdrop-blur-md"
          >
            <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--moss)]">Acta inteligente</p>
            <pre className="mt-3 max-h-52 overflow-auto whitespace-pre-wrap font-sans text-xs leading-relaxed text-[var(--ink)]">
              {notesMd || 'Sin acta todavía.'}
            </pre>
          </motion.div>

          <motion.div
            initial={{ opacity: 0, y: 20 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ delay: 0.12 }}
            className="rounded-3xl border border-[var(--line)] bg-[var(--ink)] p-5 text-[var(--sand)]"
          >
            <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--lime)]">Memoria enterprise</p>
            <form onSubmit={(e) => void searchMemory(e)} className="mt-3 flex gap-2">
              <input
                value={memoryQ}
                onChange={(e) => setMemoryQ(e.target.value)}
                placeholder="Buscar contratos, proyectos…"
                className="min-w-0 flex-1 rounded-2xl border border-white/15 bg-white/10 px-3 py-2 text-sm text-white outline-none"
              />
              <button type="submit" className="rounded-2xl bg-[var(--lime)] px-3 py-2 text-sm font-semibold text-[var(--ink)]">
                Buscar
              </button>
            </form>
            <button type="button" className="mt-2 text-xs text-[var(--lime)]" onClick={() => void seedMemory()}>
              Sembrar memoria QA Guardian
            </button>
            <ul className="mt-3 space-y-2 text-sm">
              {memoryHits.map((h) => (
                <li key={h.id} className="rounded-xl bg-white/8 px-3 py-2">
                  <span className="text-[11px] uppercase text-[var(--lime)]">{h.kind}</span>
                  <p className="font-semibold">{h.title}</p>
                  <p className="text-white/70">{h.content}</p>
                </li>
              ))}
            </ul>

            <form
              className="mt-4 flex gap-2"
              onSubmit={(e) => {
                e.preventDefault();
                void ask(question);
              }}
            >
              <input
                value={question}
                onChange={(e) => setQuestion(e.target.value)}
                placeholder="Pregunta manual…"
                className="min-w-0 flex-1 rounded-2xl border border-white/15 bg-white/10 px-3 py-2 text-sm text-white outline-none"
              />
              <button type="submit" className="rounded-2xl bg-[var(--lime)] px-3 py-2 text-sm font-semibold text-[var(--ink)]">
                Sugerir
              </button>
            </form>
            <ul className="mt-3 space-y-2">
              {answers.map((a, idx) => (
                <li key={a.id} className="rounded-xl bg-white/8 px-3 py-2 text-sm">
                  <div className="text-[11px] uppercase text-[var(--lime)]">
                    Opción {idx + 1} · {a.tone} · {Math.round(a.confidence * 100)}%
                  </div>
                  {a.text}
                </li>
              ))}
            </ul>
          </motion.div>
        </div>
      </section>

      <AnimatePresence>
        {copilot && (
          <motion.aside
            initial={{ opacity: 0, y: 24, scale: 0.98 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: 24 }}
            className="fixed bottom-6 right-6 z-50 w-[min(420px,calc(100vw-2rem))] rounded-3xl border border-[var(--lime)] bg-[var(--ink)] p-5 text-[var(--sand)] shadow-[var(--shadow)]"
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="text-xs font-bold uppercase tracking-[0.18em] text-[var(--amber)]">
                  Pregunta detectada
                </p>
                <p className="mt-2 text-sm font-semibold text-white">&ldquo;{copilot.question}&rdquo;</p>
              </div>
              <button type="button" className="text-white/60" onClick={() => setCopilot(null)} aria-label="Cerrar">
                ×
              </button>
            </div>
            <p className="mt-3 text-xs uppercase tracking-wider text-[var(--lime)]">Respuesta sugerida</p>
            <p className="mt-1 text-sm leading-relaxed text-white">
              {copilot.answers[0]?.text || 'Sin sugerencia'}
            </p>
            {copilot.answers[1] && (
              <p className="mt-2 text-xs text-white/65">Alt: {copilot.answers[1].text}</p>
            )}
          </motion.aside>
        )}
      </AnimatePresence>
    </main>
  );
}
