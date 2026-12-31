import type { SupabaseClient } from '@supabase/supabase-js';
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

function toOutcome(data: unknown): RewardOutcome {
  const raw = (data ?? {}) as Record<string, unknown>;
  if (raw.ok !== true) {
    const code = raw.code as FailureCode | undefined;
    return { ok: false, code: code ?? 'not_found' };
  }
  return {
    ok: true,
    profile: toProfile(raw.profile as Record<string, unknown>),
    rewardXp: Number(raw.reward_xp ?? 0),
    rewardNpr: Number(raw.reward_npr ?? 0),
  };
}

/**
 * Production repository. It uses the Supabase service role key and calls
 * SECURITY DEFINER SQL functions, so the browser can never write rewards directly.
 */
export class SupabasePlayerRepository implements PlayerRepository {
  constructor(private client: SupabaseClient) {}

  async getOrCreateProfile(userId: string): Promise<Profile> {
    const { data, error } = await this.client.rpc('server_get_or_create_profile', { p_user_id: userId });
    if (error) throw new Error(`get profile failed: ${error.message}`);
    return toProfile((data ?? {}) as Record<string, unknown>);
  }

  async countTripsStartedSince(userId: string, sinceMs: number): Promise<number> {
    const { count, error } = await this.client
      .from('player_trips')
      .select('id', { count: 'exact', head: true })
      .eq('user_id', userId)
      .gte('started_at', new Date(sinceMs).toISOString());
    if (error) throw new Error(`count trips failed: ${error.message}`);
    return count ?? 0;
  }

  async createTrip(userId: string, fromPlace: string, startedAtMs: number): Promise<TripRecord> {
    const { data, error } = await this.client
      .from('player_trips')
      .insert({
        user_id: userId,
        from_place: fromPlace,
        started_at: new Date(startedAtMs).toISOString(),
      })
      .select('id, user_id, from_place, to_place, vehicle, started_at, completed_at, status')
      .single();
    if (error || !data) throw new Error(`create trip failed: ${error?.message ?? 'no data'}`);
    return toTrip(data as Record<string, unknown>);
  }

  async getTrip(userId: string, tripId: string): Promise<TripRecord | null> {
    const { data, error } = await this.client
      .from('player_trips')
      .select('id, user_id, from_place, to_place, vehicle, started_at, completed_at, status')
      .eq('id', tripId)
      .eq('user_id', userId)
      .maybeSingle();
    if (error) throw new Error(`get trip failed: ${error.message}`);
    return data ? toTrip(data as Record<string, unknown>) : null;
  }

  async completeTrip(
    userId: string,
    tripId: string,
    input: CompleteTripInput,
    _completedAtMs: number,
  ): Promise<RewardOutcome> {
    const { data, error } = await this.client.rpc('server_complete_trip', {
      p_user_id: userId,
      p_trip_id: tripId,
      p_to_place: input.toPlace,
      p_vehicle: input.vehicle,
      p_reward_xp: input.rewardXp,
      p_reward_npr: input.rewardNpr,
    });
    if (error) throw new Error(`complete trip failed: ${error.message}`);
    return toOutcome(data);
  }

  async claimMission(userId: string, missionId: string, input: ClaimMissionInput): Promise<RewardOutcome> {
    const { data, error } = await this.client.rpc('server_claim_mission', {
      p_user_id: userId,
      p_mission_id: missionId,
      p_reward_xp: input.rewardXp,
      p_reward_npr: input.rewardNpr,
    });
    if (error) throw new Error(`claim mission failed: ${error.message}`);
    return toOutcome(data);
  }
}
