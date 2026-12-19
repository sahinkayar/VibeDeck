import { DiscoverResponse, QuotaStatus, RerollLimitError } from './types';

const CLIENT_ID_KEY = 'vibedeck_client_id';
const API_BASE = (import.meta.env.VITE_API_URL ?? '').replace(/\/+$/, '');

function getClientId(): string {
  let id = localStorage.getItem(CLIENT_ID_KEY);
  if (!id) {
    id = crypto.randomUUID();
    localStorage.setItem(CLIENT_ID_KEY, id);
  }
  return id;
}

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      'X-Client-Id': getClientId(),
      ...(options?.headers ?? {}),
    },
  });

  if (response.status === 402) {
    const body = await response.json();
    throw new RerollLimitError(
      body.message ?? 'Ücretsiz reroll hakkın doldu.',
      body.quota
    );
  }

  if (!response.ok) {
    const body = await response.json().catch(() => null);
    if (body?.message) {
      throw new Error(body.message);
    }
    if (response.status >= 500) {
      throw new Error('Backend sunucusuna (localhost:5080) ulaşılamıyor. ASP.NET Core API çalışıyor mu?');
    }
    throw new Error(`İstek başarısız oldu (${response.status}).`);
  }

  return response.json() as Promise<T>;
}

export function fetchQuota(): Promise<QuotaStatus> {
  return request<QuotaStatus>('/api/discover/quota');
}

export function discoverTracks(prompt: string): Promise<DiscoverResponse> {
  return request<DiscoverResponse>('/api/discover', {
    method: 'POST',
    body: JSON.stringify({ prompt }),
  });
}

export function rerollTracks(
  prompt: string,
  excludeTracks: string[]
): Promise<DiscoverResponse> {
  return request<DiscoverResponse>('/api/discover/reroll', {
    method: 'POST',
    body: JSON.stringify({ prompt, excludeTracks }),
  });
}

export function upgradeToPro(): Promise<QuotaStatus> {
  return request<QuotaStatus>('/api/discover/upgrade', {
    method: 'POST',
  });
}

export function resetQuota(): Promise<QuotaStatus> {
  return request<QuotaStatus>('/api/discover/reset-quota', {
    method: 'POST',
  });
}
