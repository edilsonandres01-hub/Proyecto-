import { NextResponse } from 'next/server';
import { DEMO_TRANSCRIPT_ES } from '@pymebot/meeting';
import { addMeetingSegment, createMeetingSession, snapshotMeeting } from '@/lib/meeting-store';

export async function POST(req: Request) {
  const body = (await req.json().catch(() => ({}))) as {
    title?: string;
    locale?: 'es-MX' | 'en-US';
    demo?: boolean;
  };

  const session = createMeetingSession({
    title: body.title || (body.demo ? 'Demo — piloto ventas' : 'Reunión en vivo'),
    locale: body.locale ?? 'es-MX',
  });

  if (body.demo) {
    for (const line of DEMO_TRANSCRIPT_ES.split('\n')) {
      addMeetingSegment(session.id, { text: line, speaker: 'Demo' });
    }
  }

  const snap = snapshotMeeting(session.id);
  return NextResponse.json(snap, { status: 201 });
}
