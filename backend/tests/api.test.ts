import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import type { AddressInfo } from 'node:net';
import type http from 'node:http';
import { createApp } from '../src/app';
import { InMemoryPlayerRepository } from '../src/db/inMemoryRepository';
import { applyXpLevel, minTripSeconds, PLACES } from '../src/game/rules';

let clock = Date.parse('2026-12-31T10:00:00Z');
const now = () => clock;
const repo = new InMemoryPlayerRepository();
const app = createApp({
  repository: repo,
  verifyToken: async (token) => (token === 'alice-token' ? { userId: 'alice' } : null),
  allowedOrigins: ['http://localhost:5173'],
  now,
});

let server: http.Server;
let base = '';

async function post(path: string, body: unknown, token: string | null = 'alice-token') {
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

async function get(path: string, token = 'alice-token') {
  const res = await fetch(base + path, { headers: { Authorization: `Bearer ${token}` } });
  return { status: res.status, body: (await res.json()) as any };
}

function advanceSeconds(s: number) {
  clock += s * 1000;
}

beforeAll(async () => {
  server = await new Promise<http.Server>((resolve) => {
    const s = app.listen(0, '127.0.0.1', () => resolve(s));
  });
  base = `http://127.0.0.1:${(server.address() as AddressInfo).port}`;
});

afterAll(async () => {
  await new Promise<void>((resolve) => server.close(() => resolve()));
});

describe('auth and profile', () => {
  it('rejects requests without a valid token', async () => {
    const noToken = await get('/api/v1/me', '');
    expect(noToken.status).toBe(401);
    const badToken = await get('/api/v1/me', 'bad-token');
    expect(badToken.status).toBe(401);
    const health = await fetch(base + '/health');
    expect(health.status).toBe(200);
  });

  it('returns a default server profile', async () => {
    const res = await get('/api/v1/me');
    expect(res.status).toBe(200);
    expect(res.body.profile).toEqual({
      level: 1,
      xp: 0,
      npr_balance: 2500,
      last_location: 'Kathmandu (Thamel)',
    });
  });
});

describe('trip rewards', () => {
  it('rejects unknown places and vehicle types', async () => {
    const badPlace = await post('/api/v1/trips/start', { fromPlace: 'Atlantis' });
    expect(badPlace.status).toBe(400);
    expect(badPlace.body.error.code).toBe('unknown_place');

    const started = await post('/api/v1/trips/start', { fromPlace: 'Kathmandu (Thamel)' });
    expect(started.status).toBe(201);
    const tripId = started.body.trip.id;

    const badVehicle = await post(`/api/v1/trips/${tripId}/complete`, {
      toPlace: 'Pokhara Lakeside',
      vehicle: 'rocket',
    });
    expect(badVehicle.status).toBe(400);

    const badDest = await post(`/api/v1/trips/${tripId}/complete`, {
      toPlace: 'Nowhere',
      vehicle: 'bus',
    });
    expect(badDest.status).toBe(400);
    expect(badDest.body.error.code).toBe('unknown_place');
  });

  it('blocks a reward until the minimum trip time has passed', async () => {
    const started = await post('/api/v1/trips/start', { fromPlace: 'Kathmandu (Thamel)' });
    const tripId = started.body.trip.id;
    advanceSeconds(5);

    const early = await post(`/api/v1/trips/${tripId}/complete`, {
      toPlace: 'Pokhara Lakeside',
      vehicle: 'bike',
    });
    expect(early.status).toBe(400);
    expect(early.body.error.code).toBe('trip_too_short');

    const me = await get('/api/v1/me');
    expect(me.body.profile.npr_balance).toBe(2500);

    const required = minTripSeconds(PLACES['Kathmandu (Thamel)'], PLACES['Pokhara Lakeside']);
    advanceSeconds(required + 1);
    const done = await post(`/api/v1/trips/${tripId}/complete`, {
      toPlace: 'Pokhara Lakeside',
      vehicle: 'bike',
    });
    expect(done.status).toBe(200);
    expect(done.body.rewardXp).toBe(350);
    expect(done.body.rewardNpr).toBe(1500);
    expect(done.body.profile.level).toBe(2);
    expect(done.body.profile.xp).toBe(50);
    expect(done.body.profile.npr_balance).toBe(4000);
    expect(done.body.profile.last_location).toBe('Pokhara Lakeside');

    const again = await post(`/api/v1/trips/${tripId}/complete`, {
      toPlace: 'Pokhara Lakeside',
      vehicle: 'bike',
    });
    expect(again.status).toBe(409);
    expect(again.body.error.code).toBe('not_active');
  });

  it('rejects the same start and destination', async () => {
    const started = await post('/api/v1/trips/start', { fromPlace: 'Pokhara Lakeside' });
    advanceSeconds(100);
    const res = await post(`/api/v1/trips/${started.body.trip.id}/complete`, {
      toPlace: 'Pokhara Lakeside',
      vehicle: 'bus',
    });
    expect(res.status).toBe(400);
    expect(res.body.error.code).toBe('same_place');
  });

  it('accepts the live destination picker names', async () => {
    const started = await post('/api/v1/trips/start', { fromPlace: 'Kathmandu' });
    advanceSeconds(300);
    const res = await post(`/api/v1/trips/${started.body.trip.id}/complete`, {
      toPlace: 'Jomsom Mustang',
      vehicle: 'bus',
    });
    expect(res.status).toBe(200);
    expect(res.body.rewardNpr).toBe(1500);
  });

  it('limits trip starts per hour', async () => {
    let lastStatus = 0;
    for (let i = 0; i < 13; i++) {
      const res = await post('/api/v1/trips/start', { fromPlace: 'Kathmandu' });
      lastStatus = res.status;
      if (lastStatus === 429) {
        expect(res.body.error.code).toBe('trip_limit');
        break;
      }
    }
    expect(lastStatus).toBe(429);
  });
});

describe('mission rewards', () => {
  it('requires the player to be at the mission target', async () => {
    const far = await post('/api/v1/missions/claim', {
      missionId: 'lakeside_pier',
      evidence: { x: 200, z: 200, mounted: false },
    });
    expect(far.status).toBe(400);
    expect(far.body.error.code).toBe('not_at_mission');

    const unknown = await post('/api/v1/missions/claim', {
      missionId: 'free_money',
      evidence: { x: -2, z: -28, mounted: false },
    });
    expect(unknown.status).toBe(400);
    expect(unknown.body.error.code).toBe('unknown_mission');

    const notMounted = await post('/api/v1/missions/claim', {
      missionId: 'mount_bike',
      evidence: { x: 0, z: 0, mounted: false },
    });
    expect(notMounted.status).toBe(400);
  });

  it('grants a mission reward once and ignores client reward values', async () => {
    const before = (await get('/api/v1/me')).body.profile;

    const res = await post('/api/v1/missions/claim', {
      missionId: 'lakeside_pier',
      evidence: { x: -2, z: -28, mounted: false },
      rewardXp: 999999,
      rewardNpr: 999999,
    });
    expect(res.status).toBe(200);
    expect(res.body.rewardXp).toBe(180);
    expect(res.body.rewardNpr).toBe(750);
    expect(res.body.profile.npr_balance).toBe(before.npr_balance + 750);

    const again = await post('/api/v1/missions/claim', {
      missionId: 'lakeside_pier',
      evidence: { x: -2, z: -28, mounted: false },
    });
    expect(again.status).toBe(409);
    expect(again.body.error.code).toBe('already_claimed');

    const mounted = await post('/api/v1/missions/claim', {
      missionId: 'mount_bike',
      evidence: { x: 0, z: 0, mounted: true },
    });
    expect(mounted.status).toBe(200);
    expect(mounted.body.rewardXp).toBe(150);
  });
});

describe('level curve', () => {
  it('matches the game curve', () => {
    expect(applyXpLevel(1, 0, 350)).toEqual({ level: 2, xp: 50 });
    expect(applyXpLevel(2, 50, 600)).toEqual({ level: 3, xp: 50 });
    expect(applyXpLevel(1, 0, 0)).toEqual({ level: 1, xp: 0 });
  });
});
