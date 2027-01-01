import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import type { AddressInfo } from 'node:net';
import type http from 'node:http';
import { createApp } from '../src/app';
import { PostgresAuthService } from '../src/auth/authService';
import { InMemoryPlayerRepository } from '../src/db/inMemoryRepository';
import { staticCatalog, type CatalogProvider } from '../src/game/catalog';
import type { AuthService, GameCatalog } from '../src/types/domain';

let server: http.Server;
let base = '';

const repo = new InMemoryPlayerRepository();

// Fake auth service: same contract as the PostgreSQL one.
const users = new Map<string, { id: string; email: string; password: string }>();
const tokens = new Map<string, string>();
let seq = 0;
const fakeAuth: AuthService = {
  async signUp(email, password, username) {
    if (users.has(email)) throw Object.assign(new Error('taken'), { __taken: true });
    const id = `user-${++seq}`;
    users.set(email, { id, email, password });
    const token = `tok-${id}`;
    tokens.set(token, id);
    return { token, user: { id, email, username: username ?? email } };
  },
  async signIn(email, password) {
    const u = users.get(email);
    if (!u || u.password !== password) {
      const { AuthError } = await import('../src/auth/authService');
      throw new AuthError('invalid_credentials', 401, 'Email or password is not correct.');
    }
    const token = `tok-${u.id}`;
    tokens.set(token, u.id);
    return { token, user: { id: u.id, email: u.email, username: u.email } };
  },
  async signOut(token) {
    tokens.delete(token);
  },
  async authenticate(token) {
    const id = tokens.get(token);
    const u = [...users.values()].find((x) => x.id === id);
    return u ? { id: u.id, email: u.email, username: u.email } : null;
  },
};

// Dynamic catalog: DB values differ from code defaults.
const dynamicCatalog = (): GameCatalog => {
  const base = staticCatalog();
  return {
    ...base,
    trip: { rewardXp: 500, rewardNpr: 2222, maxTripsPerHour: 12 },
    ui: { ...base.ui, accent: '#00ff00', title: 'CUSTOM TITLE' },
    places: {
      ...base.places,
      'Test Place A': { name: 'Test Place A', lat: 27.7, lon: 85.3, elevationMeters: 1400 },
      'Test Place B': { name: 'Test Place B', lat: 28.2, lon: 84.0, elevationMeters: 800 },
    },
    missions: {
      ...base.missions,
      test_mission: {
        id: 'test_mission',
        title: 'DB Mission',
        rewardXp: 77,
        rewardNpr: 88,
        target: { x: 5, z: 5 },
        radius: 10,
        requiresMounted: false,
      },
      unity_mission: {
        id: 'unity_mission',
        title: 'Unity Mission',
        rewardXp: 55,
        rewardNpr: 66,
        target: { x: 300, z: 300 },
        radius: 100,
        requiresMounted: false,
        client: 'unity',
      },
    },
  };
};

const catalog: CatalogProvider = { load: async () => dynamicCatalog() };

const app = createApp({
  repository: repo,
  catalog,
  auth: fakeAuth,
  verifyToken: async (token) => {
    const u = await fakeAuth.authenticate(token);
    return u ? { userId: u.id } : null;
  },
  allowedOrigins: ['http://localhost:5173'],
});

beforeAll(async () => {
  server = await new Promise<http.Server>((resolve) => {
    const s = app.listen(0, '127.0.0.1', () => resolve(s));
  });
  base = `http://127.0.0.1:${(server.address() as AddressInfo).port}`;
});

afterAll(async () => {
  await new Promise<void>((resolve) => server.close(() => resolve()));
});

async function post(path: string, body: unknown, token?: string) {
  const res = await fetch(base + path, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: JSON.stringify(body),
  });
  return { status: res.status, body: (await res.json()) as any };
}

describe('dynamic game config', () => {
  it('serves the UI theme, places, missions and rewards without login', async () => {
    const res = await fetch(base + '/api/v1/game-config');
    expect(res.status).toBe(200);
    const { catalog: c } = (await res.json()) as any;
    expect(c.ui.accent).toBe('#00ff00');
    expect(c.ui.title).toBe('CUSTOM TITLE');
    expect(c.trip).toEqual({ rewardXp: 500, rewardNpr: 2222, maxTripsPerHour: 12 });
    expect(c.places.some((p: any) => p.name === 'Test Place A')).toBe(true);
    expect(c.missions.some((m: any) => m.id === 'test_mission' && m.rewardXp === 77)).toBe(true);
  });

  it('filters missions by client and keeps other clients hidden', async () => {
    const web = (await (await fetch(base + '/api/v1/game-config')).json()) as any;
    expect(web.catalog.missions.some((m: any) => m.id === 'unity_mission')).toBe(false);

    const unity = (await (await fetch(base + '/api/v1/game-config?client=unity')).json()) as any;
    expect(unity.catalog.missions.some((m: any) => m.id === 'unity_mission')).toBe(true);
    expect(unity.catalog.missions.some((m: any) => m.id === 'test_mission')).toBe(false);
  });

  it('accepts a claim for a unity mission and rejects a far-away position', async () => {
    const started = await post('/api/v1/auth/signup', { email: 'unity@example.com', password: 'secret1' });
    expect(started.status).toBe(201);
    const token = started.body.token as string;

    const far = await post('/api/v1/missions/claim', { missionId: 'unity_mission', evidence: { x: 0, z: 0, mounted: false } }, token);
    expect(far.status).toBe(400);
    expect(far.body.error.code).toBe('not_at_mission');

    const ok = await post('/api/v1/missions/claim', { missionId: 'unity_mission', evidence: { x: 310, z: 320, mounted: false } }, token);
    expect(ok.status).toBe(200);
    expect(ok.body.rewardXp).toBe(55);
    expect(ok.body.rewardNpr).toBe(66);
  });

  it('uses places, missions and reward values from the catalog', async () => {
    const started = await post('/api/v1/auth/signup', { email: 'db@example.com', password: 'secret1' });
    expect(started.status).toBe(201);
    const token = started.body.token as string;

    const trip = await post('/api/v1/trips/start', { fromPlace: 'Test Place A' }, token);
    expect(trip.status).toBe(201);

    const mission = await post('/api/v1/missions/claim', { missionId: 'test_mission', evidence: { x: 5, z: 5, mounted: false } }, token);
    expect(mission.status).toBe(200);
    expect(mission.body.rewardXp).toBe(77);
    expect(mission.body.rewardNpr).toBe(88);
  });

  it('stops a vehicle at the trailhead for the unity client and allows the trek leg', async () => {
    const started = await post('/api/v1/auth/signup', { email: 'road@example.com', password: 'secret1' });
    expect(started.status).toBe(201);
    const token = started.body.token as string;

    const trip = await post('/api/v1/trips/start', { fromPlace: 'Kathmandu (Thamel)' }, token);
    expect(trip.status).toBe(201);
    const tripId = trip.body.trip.id as string;

    // A vehicle cannot ride into Ghandruk (trek-only place) in the unity journey.
    const byBike = await post(
      `/api/v1/trips/${tripId}/complete`,
      { toPlace: 'Ghandruk Village', vehicle: 'bike', client: 'unity' },
      token,
    );
    expect(byBike.status).toBe(400);
    expect(byBike.body.error.code).toBe('vehicle_not_allowed');

    // The web client keeps the old rule: no vehicle limit, only the time check.
    const web = await post(`/api/v1/trips/${tripId}/complete`, { toPlace: 'Ghandruk Village', vehicle: 'bike' }, token);
    expect(web.status).toBe(400);
    expect(web.body.error.code).toBe('trip_too_short');

    // A car to the trailhead and a trek leg to Ghandruk both pass the vehicle rule.
    const carToRoadEnd = await post(
      `/api/v1/trips/${tripId}/complete`,
      { toPlace: 'Nayapul Trailhead', vehicle: 'car', client: 'unity' },
      token,
    );
    expect(carToRoadEnd.status).toBe(400);
    expect(carToRoadEnd.body.error.code).toBe('trip_too_short');

    const trekToGhandruk = await post(
      `/api/v1/trips/${tripId}/complete`,
      { toPlace: 'Ghandruk Village', vehicle: 'trek', client: 'unity' },
      token,
    );
    expect(trekToGhandruk.status).toBe(400);
    expect(trekToGhandruk.body.error.code).toBe('trip_too_short');
  });
});

describe('postgres-style auth routes', () => {
  it('signs up, returns a token, serves /me, and logs in again', async () => {
    const signup = await post('/api/v1/auth/signup', { email: 'trek@example.com', password: 'secret1', username: 'Trek' });
    expect(signup.status).toBe(201);
    expect(signup.body.token).toBeTruthy();
    expect(signup.body.profile.npr_balance).toBe(2500);

    const me = await fetch(base + '/api/v1/me', { headers: { Authorization: `Bearer ${signup.body.token}` } });
    expect(me.status).toBe(200);

    const bad = await post('/api/v1/auth/login', { email: 'trek@example.com', password: 'wrong-password' });
    expect(bad.status).toBe(401);
    expect(bad.body.error.code).toBe('invalid_credentials');

    const ok = await post('/api/v1/auth/login', { email: 'trek@example.com', password: 'secret1' });
    expect(ok.status).toBe(200);
    expect(ok.body.token).toBeTruthy();

    const logout = await post('/api/v1/auth/logout', {}, ok.body.token);
    expect(logout.status).toBe(200);
    const session = await fetch(base + '/api/v1/auth/session', { headers: { Authorization: `Bearer ${ok.body.token}` } });
    expect(session.status).toBe(401);
  });

  it('rejects a token that is not valid on protected routes', async () => {
    const res = await fetch(base + '/api/v1/me', { headers: { Authorization: 'Bearer nope' } });
    expect(res.status).toBe(401);
  });
});

describe('PostgresAuthService validation', () => {
  it('rejects short passwords and bad emails before touching the database', async () => {
    const auth = new PostgresAuthService(null as never);
    await expect(auth.signUp('a@b.co', '123')).rejects.toMatchObject({ code: 'weak_password', status: 400 });
    await expect(auth.signUp('not-an-email', 'secret1')).rejects.toMatchObject({ code: 'invalid_email', status: 400 });
  });
});
