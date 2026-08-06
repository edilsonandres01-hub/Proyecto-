import {
  appendSegment,
  createSession,
  endSession,
  extractImportantNotes,
  suggestAnswers,
  type MeetingSession,
  type ImportantNote,
  type SuggestAnswersResult,
} from '@pymebot/meeting';

const g = globalThis as unknown as { __meetingSessions?: Map<string, MeetingSession> };

function store(): Map<string, MeetingSession> {
  if (!g.__meetingSessions) g.__meetingSessions = new Map();
  return g.__meetingSessions;
}

export function createMeetingSession(input: { title?: string; locale?: 'es-MX' | 'en-US' }) {
  const session = createSession(input);
  store().set(session.id, session);
  return session;
}

export function getMeetingSession(id: string): MeetingSession | undefined {
  return store().get(id);
}

export function addMeetingSegment(
  id: string,
  input: { text: string; speaker?: string },
): { session: MeetingSession; notes: ImportantNote[] } | undefined {
  const current = store().get(id);
  if (!current) return undefined;
  const session = appendSegment(current, input);
  store().set(id, session);
  return { session, notes: extractImportantNotes(session) };
}

export function askMeeting(id: string, question: string): SuggestAnswersResult | undefined {
  const session = store().get(id);
  if (!session) return undefined;
  return suggestAnswers(session, question);
}

export function finishMeeting(id: string): MeetingSession | undefined {
  const current = store().get(id);
  if (!current) return undefined;
  const session = endSession(current);
  store().set(id, session);
  return session;
}

export function snapshotMeeting(id: string) {
  const session = store().get(id);
  if (!session) return undefined;
  return {
    session,
    notes: extractImportantNotes(session),
  };
}
