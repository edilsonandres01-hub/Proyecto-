import { NextResponse } from 'next/server';

/** Legacy in-process meeting API — retired. Use services/meeting-api (.NET). */
export async function POST() {
  return NextResponse.json(
    {
      error: 'Legacy /api/meeting routes are retired. Use NEXT_PUBLIC_MEETING_API_URL (meeting-api .NET) instead.',
    },
    { status: 410 },
  );
}

export async function GET() {
  return POST();
}
