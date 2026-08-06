import { NextResponse } from 'next/server';
import { askMeeting } from '@/lib/meeting-store';

export async function POST(req: Request) {
  const body = (await req.json().catch(() => ({}))) as {
    sessionId?: string;
    question?: string;
  };

  if (!body.sessionId || !body.question?.trim()) {
    return NextResponse.json({ error: 'sessionId and question required' }, { status: 400 });
  }

  const result = askMeeting(body.sessionId, body.question);
  if (!result) {
    return NextResponse.json({ error: 'session not found' }, { status: 404 });
  }

  return NextResponse.json(result);
}
