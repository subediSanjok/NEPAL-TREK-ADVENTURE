import type { GameCatalog, PlaceDef, MissionDef, UiConfig } from '../types/domain';
import { MISSIONS, PLACES, TRIP_REWARD, MAX_TRIPS_PER_HOUR } from './rules';

export interface CatalogProvider {
  load(): Promise<GameCatalog>;
}

/**
 * Default UI theme. Every key is sent to the game and becomes a CSS variable
 * (for example accent -> --accent). Edit the `game_config` row `ui` in
 * pgAdmin to change the game look without a new build.
 */
export const DEFAULT_UI: UiConfig = {
  title: 'NEPAL TREK ADVENTURE',
  tagline: 'Explore the vibrant magic of Nepal. Ride, trek and discover.',
  playLabel: 'PLAY — START YOUR JOURNEY',
  // Warm Nepali heritage palette (marigold, deep maroon, cream), like Gauley.
  accent: '#e0a526',
  accentText: '#1a0f08',
  panel: 'rgba(22, 12, 10, 0.80)',
  panelBorder: 'rgba(240, 200, 120, 0.24)',
  text: '#f8efe0',
  textMuted: '#cdbb9f',
  danger: '#cf4a3a',
  success: '#77b06a',
  fontFamily: "'Bahnschrift', 'Segoe UI', system-ui, sans-serif",
};

export const DEFAULT_VEHICLES = [
  { id: 'bike', label: 'Himalayan 450 Bike', maxSpeedKmh: 85 },
  { id: 'bus', label: 'Nepal Tourist Bus', maxSpeedKmh: 72 },
  { id: 'car', label: 'Himalayan Cab', maxSpeedKmh: 70 },
];

export function staticCatalog(): GameCatalog {
  return {
    places: PLACES as Record<string, PlaceDef>,
    missions: MISSIONS as Record<string, MissionDef>,
    trip: {
      rewardXp: TRIP_REWARD.xp,
      rewardNpr: TRIP_REWARD.npr,
      maxTripsPerHour: MAX_TRIPS_PER_HOUR,
    },
    vehicles: DEFAULT_VEHICLES,
    ui: DEFAULT_UI,
  };
}

/** Catalog from code. Used when no database is connected (tests, Supabase mode). */
export class StaticCatalog implements CatalogProvider {
  async load(): Promise<GameCatalog> {
    return staticCatalog();
  }
}
