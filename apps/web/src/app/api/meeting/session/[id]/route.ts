import { NextResponse } from 'next/server';
import { snapshotMeeting } from '@/lib/meeting-store';

export async function GET(_req: Request, ctx: { params: Promise<{ id: string }> }) {
  const { id } = await ctx.params;
  const snap = snapshotMeeting(id);
  if (!snap) {
    return NextResponse.json({ error: 'session not found' }, { status: 404 });
  }
  return NextResponse.json(snap);
}
