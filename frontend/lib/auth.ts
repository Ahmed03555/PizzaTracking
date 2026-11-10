import type { AuthResponse } from './types';

// Minimal client-side session storage (access token is short-lived: 15 min).
const KEY = 'pizzatracking.session';

export function saveSession(session: AuthResponse): void {
  try {
    localStorage.setItem(KEY, JSON.stringify(session));
  } catch {
    /* storage disabled (private mode) → session lives only in memory */
  }
}

export function getSession(): AuthResponse | null {
  if (typeof window === 'undefined') return null;
  try {
    const raw = localStorage.getItem(KEY);
    return raw ? (JSON.parse(raw) as AuthResponse) : null;
  } catch {
    return null;
  }
}

export function getAccessToken(): string | null {
  return getSession()?.accessToken ?? null;
}

export function clearSession(): void {
  try {
    localStorage.removeItem(KEY);
  } catch {
    /* ignore */
  }
}
