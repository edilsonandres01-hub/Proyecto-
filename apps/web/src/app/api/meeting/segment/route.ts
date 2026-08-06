import { NextResponse } from 'next/server';
import { addMeetingSegment } from '@/lib/meeting-store';

export async function POST(req: Request) {
  const body = (await req.json().catch(() => ({}))) as {
    sessionId?: string;
    text?: string;
    speaker?: string;
  };

  if (!body.sessionId || !body.text?.trim()) {
    return NextResponse.json({ error: 'sessionId and text required' }, { status: 400 });
  }

  const result = addMeetingSegment(body.sessionId, {
    text: body.text,
    speaker: body.speaker,
  });

  if (!result) {
    return NextResponse.json({ error: 'session not found' }, { status: 404 });
  }

  return NextResponse.json(result);
}
