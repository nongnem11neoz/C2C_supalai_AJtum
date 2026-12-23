import { z } from 'zod';

const errorResponseSchema = z.object({ error: z.object({ code: z.string(), message: z.string() }) });

const baseUrl = (import.meta.env.VITE_API_BASE_URL || '/api').replace(/\/$/, '');

export class ApiError extends Error {
  constructor(public status: number, public code: string, message: string) { super(message); }
}

export async function apiRequest(path: string, options: RequestInit = {}): Promise<unknown> {
  const headers = new Headers(options.headers);
  headers.set('Accept', 'application/json');
  if (options.body && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json');
  const response = await fetch(`${baseUrl}${path}`, { ...options, headers });
  if (response.status === 204) return undefined;
  const payload: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    const parsed = errorResponseSchema.safeParse(payload);
    const error = parsed.success ? parsed.data.error : { code: 'REQUEST_FAILED', message: `Request failed (${response.status}).` };
    throw new ApiError(response.status, error.code, error.message);
  }
  return payload;
}
