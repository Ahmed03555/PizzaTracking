import { getAccessToken } from './auth';
import type { ProblemDetails } from './types';

/**
 * One API client for the whole app (no copy-pasted fetch code):
 * - every request has a TIMEOUT (AbortSignal.timeout) → a slow backend never freezes the UI,
 * - identical GETs that are already in flight are DEDUPLICATED (one network call, shared promise),
 * - errors are normalised to ProblemDetails.
 */

export const PUBLIC_API_URL = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5229';

/** Server-side rendering talks to the API over the internal docker network. */
export const apiBaseUrl = (): string =>
  typeof window === 'undefined' ? process.env.API_INTERNAL_URL ?? PUBLIC_API_URL : PUBLIC_API_URL;

export class ApiError extends Error {
  constructor(public readonly problem: ProblemDetails) {
    super(problem.title);
  }
}

interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE';
  body?: unknown;
  timeoutMs?: number;
  signal?: AbortSignal;
  auth?: boolean;
  /** Next.js data cache for server components (seconds). */
  revalidate?: number;
  tags?: string[];
}

const inFlight = new Map<string, Promise<unknown>>();

export async function api<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = 'GET', body, timeoutMs = 8000, signal, auth = true, revalidate, tags } = options;
  const url = `${apiBaseUrl()}${path}`;

  const run = async (): Promise<T> => {
    const headers: Record<string, string> = { Accept: 'application/json' };
    if (body !== undefined) headers['Content-Type'] = 'application/json';

    const token = auth ? getAccessToken() : null;
    if (token) headers.Authorization = `Bearer ${token}`;

    const timeout = AbortSignal.timeout(timeoutMs);
    const response = await fetch(url, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal: signal ? AbortSignal.any([signal, timeout]) : timeout,
      ...(revalidate !== undefined ? { next: { revalidate, tags } } : {}),
    });

    if (!response.ok) {
      const problem = (await response.json().catch(() => null)) as ProblemDetails | null;
      throw new ApiError(problem ?? { status: response.status, title: response.statusText });
    }

    if (response.status === 204) return undefined as T;
    return (await response.json()) as T;
  };

  // Only GETs without a caller-specific abort signal are shared.
  if (method !== 'GET' || signal) return run();

  const key = `${url}|${auth ? getAccessToken() ?? '' : ''}`;
  const existing = inFlight.get(key) as Promise<T> | undefined;
  if (existing) return existing;

  const promise = run().finally(() => inFlight.delete(key));
  inFlight.set(key, promise);
  return promise;
}

/** SWR fetcher (SWR also dedupes identical keys within 2 s). */
export const swrFetcher = <T,>(path: string) => api<T>(path);

export const formatPrice = (value: number): string =>
  new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' }).format(value);
