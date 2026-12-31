import type { Pool, PoolClient } from 'pg';
import { applyXpLevel } from '../game/rules';
import type {
  ClaimMissionInput,
  CompleteTripInput,
  FailureCode,
  Profile,
  RewardOutcome,
  TripRecord,
  Vehicle,
} from '../types/domain';
import type { PlayerRepository } from './repository';

function toProfile(raw: Record<string, unknown>): Profile {
  return {
    level: Number(raw.level ?? 1),
    xp: Number(raw.xp ?? 0),
    npr_balance: Number(raw.npr_balance ?? 0),
    last_location: String(raw.last_location ?? 'Kathmandu (Thamel)'),
  };
}

function toTrip(raw: Record<string, unknown>): TripRecord {
  return {
    id: String(raw.id),
    userId: String(raw.user_id),
    fromPlace: String(raw.from_place),
    toPlace: raw.to_place == null ? null : String(raw.to_place),
    vehicle: (raw.vehicle as Vehicle | null) ?? null,
    startedAt: Date.parse(String(raw.started_at)),
    completedAt: raw.completed_at ? Date.parse(String(raw.completed_at)) : null,
    status: raw.status === 'completed' ? 'completed' : 'active',
  };
}

/**
 * Plain PostgreSQL repository. Works with any PostgreSQL database you manage
 * in pgAdmin. Rewards are granted inside a transaction, so a double click or
 * two parallel requests cannot pay twice.
 */
export class PostgresPlayerRepository implements PlayerRepository {
  constructor(private pool: Pool) {}

  async getOrCreateProfile(userId: string): Promise<Profile> {
    await this.pool.query('insert into players (id) values ($1) on conflict (id) do nothing', [userId]);
    const res = await this.pool.query(
      'select level, xp, npr_balance, last_location from players where id = $1',
      [userId],
    );
    return toProfile(res.rows[0] as Record<string, unknown>);
  }

  async countTripsStartedSince(userId: string, sinceMs: number): Promise<number> {
    const res = await this.pool.query(
      'select count(*)::int as n from player_trips where user_id = $1 and started_at >= $2',
      [userId, new Date(sinceMs).toISOString()],
    );
    return Number((res.rows[0] as { n: number }).n);
  }

  async createTrip(userId: string, fromPlace: string, startedAtMs: number): Promise<TripRecord> {
    const res = await this.pool.query(
      `insert into player_trips (user_id, from_place, started_at)
       values ($1, $2, $3)
       returning id, user_id, from_place, to_place, vehicle, started_at, completed_at, status`,
      [userId, fromPlace, new Date(startedAtMs).toISOString()],
    );
    return toTrip(res.rows[0] as Record<string, unknown>);
  }

  async getTrip(userId: string, tripId: string): Promise<TripRecord | null> {
    const res = await this.pool.query(
      `select id, user_id, from_place, to_place, vehicle, started_at, completed_at, status
         from player_trips where id = $1 and user_id = $2`,
      [tripId, userId],
    );
    return res.rows[0] ? toTrip(res.rows[0] as Record<string, unknown>) : null;
  }

  private async grantInTx(
    client: PoolClient,
    userId: string,
    xp: number,
    npr: number,
    lastLocation: string | null,
  ): Promise<Profile> {
    await client.query('insert into players (id) values ($1) on conflict (id) do nothing', [userId]);
    const cur = await client.query(
      'select level, xp, npr_balance, last_location from players where id = $1 for update',
      [userId],
    );
    const current = toProfile(cur.rows[0] as Record<string, unknown>);
    const next = applyXpLevel(current.level, current.xp, Math.max(0, xp));
    const profile: Profile = {
      level: next.level,
      xp: next.xp,
      npr_balance: current.npr_balance + Math.max(0, npr),
      last_location: lastLocation ?? current.last_location,
    };
    await client.query(
      `update players
          set level = $2, xp = $3, npr_balance = $4, last_location = $5, updated_at = now()
        where id = $1`,
      [userId, profile.level, profile.xp, profile.npr_balance, profile.last_location],
    );
    return profile;
  }

  async completeTrip(
    userId: string,
    tripId: string,
    input: CompleteTripInput,
    completedAtMs: number,
  ): Promise<RewardOutcome> {
    const client = await this.pool.connect();
    const fail = async (code: FailureCode): Promise<RewardOutcome> => {
      await client.query('rollback');
      return { ok: false, code };
    };
    try {
      await client.query('begin');
      const tripRes = await client.query(
        `select id, user_id, from_place, to_place, vehicle, started_at, completed_at, status
           from player_trips
          where id = $1 and user_id = $2
          for update`,
        [tripId, userId],
      );
      const trip = tripRes.rows[0] as Record<string, unknown> | undefined;
      if (!trip) return await fail('not_found');
      if (trip.status !== 'active') return await fail('not_active');

      const claim = await client.query(
        `insert into reward_claims (user_id, ref_type, ref_id, reward_xp, reward_npr)
         values ($1, 'trip', $2, $3, $4)
         on conflict (user_id, ref_type, ref_id) do nothing
         returning id`,
        [userId, tripId, input.rewardXp, input.rewardNpr],
      );
      if (claim.rowCount === 0) return await fail('already_claimed');

      await client.query(
        `insert into trip_logs (user_id, from_place, to_place, vehicle, reward_xp, reward_npr, completed_at)
         values ($1, $2, $3, $4, $5, $6, $7)`,
        [
          userId,
          String(trip.from_place),
          input.toPlace,
          input.vehicle,
          input.rewardXp,
          input.rewardNpr,
          new Date(completedAtMs).toISOString(),
        ],
      );
      await client.query(
        `update player_trips
            set status = 'completed', to_place = $3, vehicle = $4, completed_at = $5
          where id = $1 and user_id = $2`,
        [tripId, userId, input.toPlace, input.vehicle, new Date(completedAtMs).toISOString()],
      );

      const profile = await this.grantInTx(client, userId, input.rewardXp, input.rewardNpr, input.toPlace);
      await client.query('commit');
      return { ok: true, profile, rewardXp: input.rewardXp, rewardNpr: input.rewardNpr };
    } catch (err) {
      await client.query('rollback').catch(() => undefined);
      throw err;
    } finally {
      client.release();
    }
  }

  async claimMission(userId: string, missionId: string, input: ClaimMissionInput): Promise<RewardOutcome> {
    const client = await this.pool.connect();
    try {
      await client.query('begin');
      const claim = await client.query(
        `insert into reward_claims (user_id, ref_type, ref_id, reward_xp, reward_npr)
         values ($1, 'mission', $2, $3, $4)
         on conflict (user_id, ref_type, ref_id) do nothing
         returning id`,
        [userId, missionId, input.rewardXp, input.rewardNpr],
      );
      if (claim.rowCount === 0) {
        await client.query('rollback');
        return { ok: false, code: 'already_claimed' };
      }
      const profile = await this.grantInTx(client, userId, input.rewardXp, input.rewardNpr, null);
      await client.query('commit');
      return { ok: true, profile, rewardXp: input.rewardXp, rewardNpr: input.rewardNpr };
    } catch (err) {
      await client.query('rollback').catch(() => undefined);
      throw err;
    } finally {
      client.release();
    }
  }
}
