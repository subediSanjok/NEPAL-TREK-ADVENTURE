export type Vehicle = 'bike' | 'bus' | 'trek' | 'car';

export interface Profile {
  level: number;
  xp: number;
  npr_balance: number;
  last_location: string;
}

export interface TripRecord {
  id: string;
  userId: string;
  fromPlace: string;
  toPlace: string | null;
  vehicle: Vehicle | null;
  startedAt: number;
  completedAt: number | null;
  status: 'active' | 'completed';
}

export interface RewardGrant {
  profile: Profile;
  rewardXp: number;
  rewardNpr: number;
}

export type FailureCode = 'not_found' | 'not_active' | 'already_claimed';

export type RewardOutcome =
  | ({ ok: true } & RewardGrant)
  | { ok: false; code: FailureCode };

export interface MissionEvidence {
  x: number;
  z: number;
  mounted: boolean;
}

export interface ClaimMissionInput {
  rewardXp: number;
  rewardNpr: number;
}

export interface CompleteTripInput {
  toPlace: string;
  vehicle: Vehicle;
  rewardXp: number;
  rewardNpr: number;
}

// ----- Dynamic game catalog (loaded from the database) -----

export interface PlaceDef {
  name: string;
  lat: number;
  lon: number;
  elevationMeters: number;
  /** True when the road does not reach this place: vehicles must park and the last leg is on foot. */
  trekOnly?: boolean;
}

export interface MissionDef {
  id: string;
  title: string;
  rewardXp: number;
  rewardNpr: number;
  target: { x: number; z: number } | null;
  radius: number;
  requiresMounted: boolean;
  /** Which game shows this mission: 'web' (default) or 'unity'. */
  client?: string;
  /** Journey phase that unlocks this mission: 'vehicle', 'trek', 'arrival' or 'any'. */
  phase?: string;
}

export interface TripConfig {
  rewardXp: number;
  rewardNpr: number;
  maxTripsPerHour: number;
}

export interface VehicleDef {
  id: string;
  label: string;
  maxSpeedKmh: number;
}

/** UI theme + text tokens. Any key becomes --<key> in the game CSS. */
export type UiConfig = Record<string, string>;

export interface GameCatalog {
  places: Record<string, PlaceDef>;
  missions: Record<string, MissionDef>;
  trip: TripConfig;
  vehicles: VehicleDef[];
  ui: UiConfig;
}

// ----- Auth -----

export interface AuthUser {
  id: string;
  email: string;
  username: string;
}

export interface AuthResult {
  token: string;
  user: AuthUser;
}

export interface AuthService {
  signUp(email: string, password: string, username?: string): Promise<AuthResult>;
  signIn(email: string, password: string): Promise<AuthResult>;
  signOut(token: string): Promise<void>;
  authenticate(token: string): Promise<AuthUser | null>;
}
