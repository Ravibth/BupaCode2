import type { DashboardResponse } from '../types/dashboard';

const apiBase = import.meta.env.VITE_API_URL ?? 'http://localhost:5085';

export async function fetchDashboard(
  learnerId: string,
  correlationId?: string
): Promise<DashboardResponse> {
  const url = new URL(`${apiBase}/api/v1/dashboard`);
  url.searchParams.set('learnerId', learnerId);
  const headers: HeadersInit = {};
  if (correlationId) headers['X-Correlation-Id'] = correlationId;
  const res = await fetch(url.toString(), { headers });
  if (!res.ok) {
    const text = await res.text();
    throw new Error(res.status === 429 ? 'Too many requests. Please wait a moment.' : `API error: ${res.status} ${text}`);
  }
  return res.json();
}
