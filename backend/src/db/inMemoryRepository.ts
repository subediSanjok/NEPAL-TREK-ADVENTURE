import { randomUUID } from 'node:crypto';
import { applyXpLevel } from '../game/rules';
import type {
  ClaimMissionInput,
  CompleteTripInput,
  Profile,
  RewardOutcome,
  TripRecord,
} from '../types/domain';
import type { PlayerRepository } from './repository';

/** In-memory repository for tests. It applies the same rules as the SQL functions. */
export class InMemoryPlayerRepository implements PlayerRepository {
  private profiles = new Map<string, Profile>();
  private trips = new Map<string, TripRecord>();
  private claims = new Set<string>();

  async getOrCreateProfile(userId: string): Promise<Profile> {
    let profile = this.profiles.get(userId);
    if (!profile) {
      profile = { level: 1, xp: 0, npr_balance: 2500, last_location: 'Kathmandu (Thamel)' };
      this.profiles.set(userId, profile);
    }
    return { ...profile };
  }

  async countTripsStartedSince(userId: string, sinceMs: number): Promise<number> {
    let count = 0;
    for (const trip of this.trips.values()) {
      if (trip.userId === userId && trip.startedAt >= sinceMs) count++;
    }
    return count;
  }

  async createTrip(userId: string, fromPlace: string, startedAtMs: number): Promise<TripRecord> {
    const trip: TripRecord = {
      id: randomUUID(),
      userId,
      fromPlace,
      toPlace: null,
      vehicle: null,
      startedAt: startedAtMs,
      completedAt: null,
      status: 'active',
    };
    this.trips.set(trip.id, trip);
    return { ...trip };
  }

  async getTrip(userId: string, tripId: string): Promise<TripRecord | null> {
    const trip = this.trips.get(tripId);
    if (!trip || trip.userId !== userId) return null;
    return { ...trip };
  }

  private grant(userId: string, xp: number, npr: number, lastLocation: string | null): Profile {
    const current = this.profiles.get(userId) ?? {
      level: 1,
      xp: 0,
      npr_balance: 2500,
      last_location: 'Kathmandu (Thamel)',
    };
    const next = applyXpLevel(current.level, current.xp, xp);
    const profile: Profile = {
      level: next.level,
      xp: next.xp,
      npr_balance: current.npr_balance + npr,
      last_location: lastLocation ?? current.last_location,
    };
    this.profiles.set(userId, profile);
    return { ...profile };
  }

  async completeTrip(
    userId: string,
    tripId: string,
    input: CompleteTripInput,
    completedAtMs: number,
  ): Promise<RewardOutcome> {
    const trip = this.trips.get(tripId);
    if (!trip || trip.userId !== userId) return { ok: false, code: 'not_found' };
    if (trip.status !== 'active') return { ok: false, code: 'not_active' };

    const claimKey = `trip:${userId}:${tripId}`;
    if (this.claims.has(claimKey)) return { ok: false, code: 'already_claimed' };
    this.claims.add(claimKey);

    trip.status = 'completed';
    trip.toPlace = input.toPlace;
    trip.vehicle = input.vehicle;
    trip.completedAt = completedAtMs;

    const profile = this.grant(userId, input.rewardXp, input.rewardNpr, input.toPlace);
    return { ok: true, profile, rewardXp: input.rewardXp, rewardNpr: input.rewardNpr };
  }

  async claimMission(userId: string, missionId: string, input: ClaimMissionInput): Promise<RewardOutcome> {
    const claimKey = `mission:${userId}:${missionId}`;
    if (this.claims.has(claimKey)) return { ok: false, code: 'already_claimed' };
    this.claims.add(claimKey);

    const profile = this.grant(userId, input.rewardXp, input.rewardNpr, null);
    return { ok: true, profile, rewardXp: input.rewardXp, rewardNpr: input.rewardNpr };
  }
}
