const API_BASE = process.env.NEXT_PUBLIC_MEETING_API_URL || 'http://localhost:5088';

export function meetingApiBase() {
  return API_BASE.replace(/\/$/, '');
}

export async function meetingFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${meetingApiBase()}${path}`, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...(init?.headers || {}),
    },
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new Error(err.error || res.statusText);
  }
  return res.json() as Promise<T>;
}
