import express, { type NextFunction, type Request, type Response } from 'express';
import { z } from 'zod';
import { AuthError } from './auth/authService';
import { StaticCatalog, type CatalogProvider } from './game/catalog';
import type { PlayerRepository } from './db/repository';
import { minTripSeconds } from './game/rules';
import type { AuthService, AuthUser, MissionEvidence, Vehicle } from './types/domain';

export interface VerifiedUser {
  userId: string;
}

export interface AppDeps {
  repository: PlayerRepository;
  verifyToken: (token: string) => Promise<VerifiedUser | null>;
  allowedOrigins: string[];
  now?: () => number;
  /** Dynamic game data (places, missions, rewards, UI theme). Defaults to code values. */
  catalog?: CatalogProvider;
  /** When set, email + password auth routes are enabled (PostgreSQL mode). */
  auth?: AuthService;
}

const UUID_RE = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const startTripSchema = z.object({
  fromPlace: z.string().min(1).max(120),
});

const completeTripSchema = z.object({
  toPlace: z.string().min(1).max(120),
  vehicle: z.enum(['bike', 'bus', 'trek', 'car']),
  // 'unity' checks the road end: vehicles cannot reach a trek-only place.
  client: z.enum(['web', 'unity']).optional(),
});

const claimMissionSchema = z.object({
  missionId: z.string().min(1).max(80),
  evidence: z.object({
    x: z.number().finite(),
    z: z.number().finite(),
    mounted: z.boolean(),
  }),
});

const signUpSchema = z.object({
  email: z.string().min(3).max(200),
  password: z.string().min(6).max(200),
  username: z.string().max(60).optional(),
});

const signInSchema = z.object({
  email: z.string().min(3).max(200),
  password: z.string().min(1).max(200),
});

function fail(res: Response, status: number, code: string, message: string): void {
  res.status(status).json({ error: { code, message } });
}

type AuthedRequest = Request & { userId?: string; token?: string };

function bearerToken(header: string | undefined): string | null {
  if (!header || !header.startsWith('Bearer ')) return null;
  const token = header.slice('Bearer '.length).trim();
  return token || null;
}

export function createApp(deps: AppDeps): express.Express {
  const now = deps.now ?? Date.now;
  const catalogProvider = deps.catalog ?? new StaticCatalog();
  const app = express();
  app.disable('x-powered-by');
  app.use(express.json({ limit: '16kb' }));

  app.use((req, res, next) => {
    const origin = req.headers.origin;
    if (origin && deps.allowedOrigins.includes(origin)) {
      res.setHeader('Access-Control-Allow-Origin', origin);
      res.setHeader('Vary', 'Origin');
      res.setHeader('Access-Control-Allow-Headers', 'Authorization, Content-Type');
      res.setHeader('Access-Control-Allow-Methods', 'GET, POST, OPTIONS');
    }
    if (req.method === 'OPTIONS') {
      res.status(204).end();
      return;
    }
    next();
  });

  app.get('/health', (_req, res) => {
    res.json({ ok: true, authMode: deps.auth ? 'postgres' : 'supabase' });
  });

  // Public: the game reads its own UI theme, places, missions and rewards from here.
  app.get('/api/v1/game-config', async (req, res, next) => {
    try {
      const catalog = await catalogProvider.load();
      // ?client=unity returns the missions for the Unity game. The default is the web game.
      const client = typeof req.query.client === 'string' && req.query.client.trim() ? req.query.client.trim() : 'web';
      res.json({
        catalog: {
          ui: catalog.ui,
          places: Object.values(catalog.places),
          missions: Object.values(catalog.missions).filter((m) => (m.client ?? 'web') === client),
          trip: catalog.trip,
          vehicles: catalog.vehicles,
        },
      });
    } catch (err) {
      next(err);
    }
  });

  // ----- Optional email + password auth (PostgreSQL mode) -----
  if (deps.auth) {
    const auth = deps.auth;

    const sendAuthResult = async (
      res: Response,
      next: NextFunction,
      action: () => Promise<{ token: string; user: AuthUser }>,
      status = 200,
    ) => {
      try {
        const result = await action();
        const profile = await deps.repository.getOrCreateProfile(result.user.id);
        res.status(status).json({ token: result.token, user: result.user, profile });
      } catch (err) {
        if (err instanceof AuthError) {
          fail(res, err.status, err.code, err.message);
          return;
        }
        next(err);
      }
    };

    app.post('/api/v1/auth/signup', (req, res, next) => {
      const parsed = signUpSchema.safeParse(req.body);
      if (!parsed.success) {
        fail(res, 400, 'invalid_request', 'email and password (min 6 chars) are required.');
        return;
      }
      void sendAuthResult(
        res,
        next,
        () => auth.signUp(parsed.data.email, parsed.data.password, parsed.data.username),
        201,
      );
    });

    app.post('/api/v1/auth/login', (req, res, next) => {
      const parsed = signInSchema.safeParse(req.body);
      if (!parsed.success) {
        fail(res, 400, 'invalid_request', 'email and password are required.');
        return;
      }
      void sendAuthResult(res, next, () => auth.signIn(parsed.data.email, parsed.data.password));
    });

    app.get('/api/v1/auth/session', async (req, res, next) => {
      try {
        const token = bearerToken(req.headers.authorization);
        const user = token ? await auth.authenticate(token) : null;
        if (!user) {
          fail(res, 401, 'unauthorized', 'Login token is not valid.');
          return;
        }
        const profile = await deps.repository.getOrCreateProfile(user.id);
        res.json({ token, user, profile });
      } catch (err) {
        next(err);
      }
    });

    app.post('/api/v1/auth/logout', async (req, res, next) => {
      try {
        const token = bearerToken(req.headers.authorization);
        if (token) await auth.signOut(token);
        res.json({ ok: true });
      } catch (err) {
        next(err);
      }
    });
  }

  const authenticate = async (req: AuthedRequest, res: Response, next: NextFunction): Promise<void> => {
    const token = bearerToken(req.headers.authorization);
    if (!token) {
      fail(res, 401, 'unauthorized', 'Missing login token.');
      return;
    }
    try {
      const user = await deps.verifyToken(token);
      if (!user) {
        fail(res, 401, 'unauthorized', 'Login token is not valid.');
        return;
      }
      req.userId = user.userId;
      req.token = token;
      next();
    } catch {
      fail(res, 503, 'auth_unavailable', 'Cannot check the login token right now.');
    }
  };

  app.use('/api/v1', authenticate);

  app.get('/api/v1/me', async (req: AuthedRequest, res, next) => {
    try {
      const profile = await deps.repository.getOrCreateProfile(req.userId!);
      res.json({ profile });
    } catch (err) {
      next(err);
    }
  });

  app.post('/api/v1/trips/start', async (req: AuthedRequest, res, next) => {
    try {
      const parsed = startTripSchema.safeParse(req.body);
      if (!parsed.success) {
        fail(res, 400, 'invalid_request', 'fromPlace is required.');
        return;
      }
      const catalog = await catalogProvider.load();
      const fromPlace = parsed.data.fromPlace;
      if (!catalog.places[fromPlace]) {
        fail(res, 400, 'unknown_place', `Unknown start place: ${fromPlace}`);
        return;
      }
      const nowMs = now();
      const recent = await deps.repository.countTripsStartedSince(req.userId!, nowMs - 60 * 60 * 1000);
      if (recent >= catalog.trip.maxTripsPerHour) {
        fail(res, 429, 'trip_limit', 'Too many trips in the last hour. Try again later.');
        return;
      }
      const trip = await deps.repository.createTrip(req.userId!, fromPlace, nowMs);
      res.status(201).json({
        trip: { id: trip.id, fromPlace: trip.fromPlace, startedAt: new Date(trip.startedAt).toISOString() },
      });
    } catch (err) {
      next(err);
    }
  });

  app.post('/api/v1/trips/:tripId/complete', async (req: AuthedRequest, res, next) => {
    try {
      const tripId = req.params.tripId;
      if (!UUID_RE.test(tripId)) {
        fail(res, 404, 'not_found', 'Trip not found.');
        return;
      }
      const parsed = completeTripSchema.safeParse(req.body);
      if (!parsed.success) {
        fail(res, 400, 'invalid_request', 'toPlace and vehicle (bike, car, bus or trek) are required.');
        return;
      }
      const { toPlace, vehicle, client } = parsed.data;
      const catalog = await catalogProvider.load();
      if (!catalog.places[toPlace]) {
        fail(res, 400, 'unknown_place', `Unknown destination place: ${toPlace}`);
        return;
      }

      const trip = await deps.repository.getTrip(req.userId!, tripId);
      if (!trip) {
        fail(res, 404, 'not_found', 'Trip not found.');
        return;
      }
      if (trip.status !== 'active') {
        fail(res, 409, 'not_active', 'This trip is already complete.');
        return;
      }
      if (trip.fromPlace === toPlace) {
        fail(res, 400, 'same_place', 'Start and destination must be different.');
        return;
      }

      const from = catalog.places[trip.fromPlace];
      if (!from) {
        fail(res, 400, 'unknown_place', 'Trip start place is not valid.');
        return;
      }
      const to = catalog.places[toPlace];
      // Unity journeys: the road ends at Nayapul Trailhead. A vehicle cannot enter a trek-only place.
      if (client === 'unity' && vehicle !== 'trek' && to.trekOnly) {
        fail(
          res,
          400,
          'vehicle_not_allowed',
          `Vehicles cannot go past Nayapul Trailhead. Park the vehicle and trek to ${toPlace}.`,
        );
        return;
      }
      const elapsedSeconds = (now() - trip.startedAt) / 1000;
      const requiredSeconds = minTripSeconds(from, to);
      if (elapsedSeconds < requiredSeconds) {
        fail(
          res,
          400,
          'trip_too_short',
          `Trip is too short. At least ${Math.ceil(requiredSeconds)} seconds are needed.`,
        );
        return;
      }

      const outcome = await deps.repository.completeTrip(
        req.userId!,
        tripId,
        {
          toPlace,
          vehicle: vehicle as Vehicle,
          rewardXp: catalog.trip.rewardXp,
          rewardNpr: catalog.trip.rewardNpr,
        },
        now(),
      );
      if (!outcome.ok) {
        const status = outcome.code === 'not_found' ? 404 : 409;
        fail(res, status, outcome.code, 'This trip reward cannot be granted.');
        return;
      }
      res.json({
        profile: outcome.profile,
        rewardXp: outcome.rewardXp,
        rewardNpr: outcome.rewardNpr,
      });
    } catch (err) {
      next(err);
    }
  });

  app.post('/api/v1/missions/claim', async (req: AuthedRequest, res, next) => {
    try {
      const parsed = claimMissionSchema.safeParse(req.body);
      if (!parsed.success) {
        fail(res, 400, 'invalid_request', 'missionId and evidence (x, z, mounted) are required.');
        return;
      }
      const { missionId, evidence } = parsed.data;
      const catalog = await catalogProvider.load();
      const mission = catalog.missions[missionId];
      if (!mission) {
        fail(res, 400, 'unknown_mission', `Unknown mission: ${missionId}`);
        return;
      }
      const ev = evidence as MissionEvidence;
      if (mission.requiresMounted) {
        if (!ev.mounted) {
          fail(res, 400, 'not_at_mission', 'You must be on the motorcycle to complete this mission.');
          return;
        }
      } else if (!mission.target) {
        fail(res, 400, 'not_at_mission', 'Mission has no target.');
        return;
      } else if (Math.hypot(ev.x - mission.target.x, ev.z - mission.target.z) > mission.radius) {
        fail(res, 400, 'not_at_mission', 'You are not at the mission location.');
        return;
      }

      const outcome = await deps.repository.claimMission(req.userId!, missionId, {
        rewardXp: mission.rewardXp,
        rewardNpr: mission.rewardNpr,
      });
      if (!outcome.ok) {
        const status = outcome.code === 'not_found' ? 404 : 409;
        fail(res, status, outcome.code, 'This mission reward is already claimed.');
        return;
      }
      res.json({
        profile: outcome.profile,
        rewardXp: outcome.rewardXp,
        rewardNpr: outcome.rewardNpr,
      });
    } catch (err) {
      next(err);
    }
  });

  app.use('/api', (_req, res) => {
    fail(res, 404, 'not_found', 'Unknown API route.');
  });

  app.use((err: unknown, _req: Request, res: Response, _next: NextFunction) => {
    console.error('Unhandled API error:', err);
    if (res.headersSent) return;
    fail(res, 500, 'server_error', 'The server could not complete this request.');
  });

  return app;
}
