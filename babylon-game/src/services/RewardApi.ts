import { getAccessToken } from './Session';

const RAW_URL = import.meta.env.VITE_BACKEND_URL as string | undefined;
export const REWARD_API_URL = (RAW_URL && RAW_URL.trim() ? RAW_URL.trim() : 'http://localhost:4000').replace(/\/$/, '');

export interface ServerProfile {
  level: number;
  xp: number;
  npr_balance: number;
  last_location: string;
}

export interface MissionEvidence {
  x: number;
  z: number;
  mounted: boolean;
}

export type TripVehicle = 'bike' | 'bus' | 'trek';

export interface RewardResponse {
  profile: ServerProfile;
  rewardXp: number;
  rewardNpr: number;
}

export interface AuthUser {
  id: string;
  email: string;
  username: string;
}

export interface AuthSessionResponse {
  token?: string;
  user: AuthUser;
  profile: ServerProfile;
}

export class RewardApiError extends Error {
  constructor(public code: string, message: string, public status: number) {
    super(message);
    this.name = 'RewardApiError';
  }
}

async function request<T>(path: string, method: 'GET' | 'POST', body?: unknown, tokenOverride?: string): Promise<T> {
  const token = tokenOverride ?? (await getAccessToken());
  if (!token) {
    throw new RewardApiError('not_signed_in', 'Sign in to Cloud Save to earn XP and NPR.', 401);
  }
  let res: Response;
  try {
    res = await fetch(`${REWARD_API_URL}${path}`, {
      method,
      headers: {
        Authorization: `Bearer ${token}`,
        ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new RewardApiError('network', 'Cannot reach the reward server. Is backend/ running?', 0);
  }
  const data = (await res.json().catch(() => ({}))) as { error?: { code?: string; message?: string } };
  if (!res.ok) {
    throw new RewardApiError(
      data.error?.code ?? 'server_error',
      data.error?.message ?? 'The reward server refused this request.',
      res.status,
    );
  }
  return data as T;
}

/** Auth call that does not need an existing token. */
async function authRequest<T>(path: string, body?: unknown): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${REWARD_API_URL}${path}`, {
      method: body === undefined ? 'GET' : 'POST',
      headers: body === undefined ? {} : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    throw new RewardApiError('network', 'Cannot reach the server. Is backend/ running on ' + REWARD_API_URL + '?', 0);
  }
  const data = (await res.json().catch(() => ({}))) as { error?: { code?: string; message?: string } };
  if (!res.ok) {
    throw new RewardApiError(
      data.error?.code ?? 'server_error',
      data.error?.message ?? 'The server refused this request.',
      res.status,
    );
  }
  return data as T;
}

/**
 * Calls the backend server. XP, NPR, level and all trip rewards are
 * decided and saved on the server. The browser only sends place names,
 * mission ids and evidence.
 */
export class RewardApi {
  // ----- Auth (backend email + password mode) -----
  public async signUp(email: string, password: string, username?: string): Promise<AuthSessionResponse> {
    return authRequest<AuthSessionResponse>('/api/v1/auth/signup', { email, password, username });
  }

  public async signIn(email: string, password: string): Promise<AuthSessionResponse> {
    return authRequest<AuthSessionResponse>('/api/v1/auth/login', { email, password });
  }

  public async restoreSession(token: string): Promise<AuthSessionResponse> {
    return request<AuthSessionResponse>('/api/v1/auth/session', 'GET', undefined, token);
  }

  public async logout(token: string): Promise<void> {
    await request('/api/v1/auth/logout', 'POST', {}, token);
  }

  // ----- Game data -----
  public async getMe(): Promise<{ profile: ServerProfile }> {
    return request<{ profile: ServerProfile }>('/api/v1/me', 'GET');
  }

  public async startTrip(fromPlace: string): Promise<{ trip: { id: string; fromPlace: string; startedAt: string } }> {
    return request('/api/v1/trips/start', 'POST', { fromPlace });
  }

  public async completeTrip(tripId: string, toPlace: string, vehicle: TripVehicle): Promise<RewardResponse> {
    return request<RewardResponse>(`/api/v1/trips/${encodeURIComponent(tripId)}/complete`, 'POST', { toPlace, vehicle });
  }

  public async claimMission(missionId: string, evidence: MissionEvidence): Promise<RewardResponse> {
    return request<RewardResponse>('/api/v1/missions/claim', 'POST', { missionId, evidence });
  }
}
