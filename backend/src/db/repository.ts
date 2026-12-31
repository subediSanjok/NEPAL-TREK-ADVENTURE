import type {
  ClaimMissionInput,
  CompleteTripInput,
  Profile,
  RewardOutcome,
  TripRecord,
} from '../types/domain';

/**
 * Storage contract for the authoritative reward server.
 * Production uses SupabasePlayerRepository (service role, SQL functions).
 * Tests use InMemoryPlayerRepository.
 */
export interface PlayerRepository {
  getOrCreateProfile(userId: string): Promise<Profile>;
  countTripsStartedSince(userId: string, sinceMs: number): Promise<number>;
  createTrip(userId: string, fromPlace: string, startedAtMs: number): Promise<TripRecord>;
  getTrip(userId: string, tripId: string): Promise<TripRecord | null>;
  completeTrip(userId: string, tripId: string, input: CompleteTripInput, completedAtMs: number): Promise<RewardOutcome>;
  claimMission(userId: string, missionId: string, input: ClaimMissionInput): Promise<RewardOutcome>;
}
