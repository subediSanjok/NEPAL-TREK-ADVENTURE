import { isSupabaseConfigured, supabase } from './supabaseClient';

const TOKEN_KEY = 'nta_backend_token';
const rawMode = (import.meta.env.VITE_AUTH_MODE as string | undefined)?.trim().toLowerCase();

/**
 * 'backend'  = email + password accounts on our own server (PostgreSQL via pgAdmin). Default.
 * 'supabase' = old Supabase Auth mode. Set VITE_AUTH_MODE=supabase to use it.
 */
export const AUTH_MODE: 'backend' | 'supabase' = rawMode === 'supabase' ? 'supabase' : 'backend';

export function getStoredToken(): string | null {
  try {
    return window.localStorage.getItem(TOKEN_KEY);
  } catch {
    return null;
  }
}

export function setStoredToken(token: string | null): void {
  try {
    if (token) window.localStorage.setItem(TOKEN_KEY, token);
    else window.localStorage.removeItem(TOKEN_KEY);
  } catch {
    // Storage blocked: session lasts for this page only.
  }
}

/** Token sent to the backend as "Authorization: Bearer <token>". */
export async function getAccessToken(): Promise<string | null> {
  if (AUTH_MODE === 'backend') return getStoredToken();
  if (!isSupabaseConfigured || !supabase) return null;
  const { data } = await supabase.auth.getSession();
  return data.session?.access_token ?? null;
}
