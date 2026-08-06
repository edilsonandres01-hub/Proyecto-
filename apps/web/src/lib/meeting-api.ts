const API_BASE = process.env.NEXT_PUBLIC_MEETING_API_URL || 'http://localhost:5088';

export function meetingApiBase() {
  return API_BASE.replace(/\/$/, '');
}

/** Tenant id for Meeting Copilot — override via NEXT_PUBLIC_TENANT_ID in deploy. */
export function meetingTenantId() {
  return process.env.NEXT_PUBLIC_TENANT_ID || 'default';
}

export function meetingSelfDisplayName() {
  return process.env.NEXT_PUBLIC_MEETING_SELF_NAME || 'Host';
}

export async function meetingFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(init?.headers as Record<string, string> | undefined),
  };
  // Optional bearer from localStorage when OIDC SPA login is wired.
  if (typeof window !== 'undefined') {
    const token = window.localStorage.getItem('meeting_access_token');
    if (token && !headers.Authorization) {
      headers.Authorization = `Bearer ${token}`;
    }
  }

  const res = await fetch(`${meetingApiBase()}${path}`, {
    ...init,
    headers,
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({ error: res.statusText }));
    throw new Error(err.error || res.statusText);
  }
  return res.json() as Promise<T>;
}
